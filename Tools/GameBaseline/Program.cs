// Writes GameBaseline.txt, the list of what the hotbar expects of the game, from the built DLL, its sources and a game copy, or
// checks the DLL against another game copy the way the hotbar does at its start.
//   GameBaseline write <game folder> <output file> <pack.dll> <its source folder>...
//                      sources: folders and files, see EnumUse
//   GameBaseline same  <game folder> <file> <pack.dll> <its source folder>...      exit 1 when the file is not what write would produce
//   GameBaseline check <game folder> <file> <pack.dll>...      exit 1 when the hotbar would stay off there
using System.Diagnostics;
using System.Text;
using DungeonSettlersDelvers.Core;
using Mono.Cecil;
using Mono.Cecil.Cil;

var mode = args[0];
var root = args[1];
var file = args[2];
var packs = args.Skip(3).ToArray();
var interop = Path.Combine(root, "BepInEx", "interop");
var loader = Path.Combine(root, "BepInEx", "core");
if (mode == "check")
{
    var watch = Stopwatch.StartNew();
    var result = GameSelfCheck.Run(packs, interop, loader, GameBaselineFile.Parse(File.ReadAllText(file)));
    Console.WriteLine($"{(result.Problems.Count == 0 ? "LOADS" : "STAYS OFF")} differences={result.Problems.Count} checked={result.Checked} otherMods={result.Foreign.Count} insideChanged={result.Inside.Count} ms={watch.ElapsedMilliseconds}");
    foreach (var problem in result.Problems.Take(12)) Console.WriteLine("  " + problem);
    foreach (var problem in result.Foreign.Take(5)) Console.WriteLine("  other mod: " + problem);
    foreach (var method in result.Inside.Take(12)) Console.WriteLine("  inside: " + method);
    return result.Problems.Count == 0 ? 0 : 1;
}
using var game = new GameSelfCheck.Game(interop, loader);
var unity = FileVersionInfo.GetVersionInfo(Path.Combine(root, "UnityPlayer.dll")).ProductVersion!.Split(' ')[0];
var text = new StringBuilder("build " + Hash(Path.Combine(root, "GameAssembly.dll")) + "\nunity " + unity + "\n");
var enums = new EnumUse(packs.Chunk(2).Select(pair => (Path.GetFileNameWithoutExtension(pair[0]), pair[1])), interop, loader);
var typesByName = game.Module("Assembly-CSharp").GetTypes().Where(type => type.IsPublic || type.IsNestedPublic).ToLookup(type => type.Name);
foreach (var (pack, folder) in packs.Chunk(2).Select(pair => (pair[0], pair[1])))
{
    using var module = ModuleDefinition.ReadModule(pack, new ReaderParameters { AssemblyResolver = game.Resolver });
    text.Append('[' + Path.GetFileNameWithoutExtension(pack) + "]\n");
    foreach (var line in Members(module).Concat(Routines(module)).Concat(Names(module)).Concat(Enums(folder)).Distinct().OrderBy(line => line, StringComparer.Ordinal))
        text.Append(line + "\n");
}
if (mode == "write") foreach (var reason in enums.Reasons()) Console.WriteLine("whole " + reason);
if (mode == "write") { File.WriteAllText(file, text.ToString()); Console.WriteLine("written " + file); return 0; }
var same = File.ReadAllText(file).Replace("\r\n", "\n") == text.ToString();
Console.WriteLine(same ? "PASS: the game baseline is current" : "FAIL: the game baseline is out of date, write it again");
return same && Notices(GameBaselineFile.Parse(text.ToString())) ? 0 : 1;

// Every enum of the list with one value moved, and every number of ours taken: the check must see each.
bool Notices(GameBaselineFile list)
{
    var seen = 0;
    foreach (var expected in list.Sections.Values.SelectMany(section => section.Enums))
    {
        var values = GameSelfCheck.Values(game.Type(expected.Assembly, expected.Type)!);
        if (GameBaselineFile.Moved(expected, values).Any()) return Missed(expected, "unchanged");
        if (expected.Free is { } free) values["TakenByTheGame"] = free.To.ToString();
        else
        {
            var name = expected.Checksum == null ? expected.Values.Keys.First() : values.First(pair => pair.Key != "Max" && long.Parse(pair.Value) <= expected.Highest).Key;
            values[name] = (long.Parse(values[name]) + 1).ToString();
        }
        if (!GameBaselineFile.Moved(expected, values).Any()) return Missed(expected, "moved");
        seen++;
    }
    Console.WriteLine("PASS: a moved number is seen in each of the " + seen + " enums of the list");
    return true;
}

bool Missed(GameBaselineFile.EnumValues expected, string kind)
{
    Console.WriteLine("FAIL: " + expected.Type + ", " + kind);
    return false;
}

string Hash(string path) { using var s = File.OpenRead(path); using var h = System.Security.Cryptography.SHA256.Create(); return Convert.ToHexString(h.ComputeHash(s)); }

IEnumerable<TypeDefinition> All(TypeDefinition type) => new[] { type }.Concat(type.NestedTypes.SelectMany(All));

string At(TypeDefinition type) => type.Module.Assembly.Name.Name + "|" + type.FullName;

IEnumerable<string> Members(ModuleDefinition module)
{
    foreach (var target in GameSelfCheck.Targets(module, game, problem => throw new InvalidOperationException(problem)))
    {
        // The hotbar asks the running game for the name behind this field (GameRuntimeCheck).
        if (target.Pointer == null)
            throw new InvalidOperationException("No native pointer for " + target.Type + "." + target.Name);
        yield return $"{(target.Replaced ? 'R' : 'P')} {target.Assembly}|{target.Type}|{target.Name}|{target.Signature}|{target.Calls}";
    }
    foreach (var copied in module.GetTypes().Select(GameSelfCheck.Copied).Where(types => types != null).SelectMany(types => types!))
        yield return "D " + At(copied.Resolve()) + "|" + GameBaselineFile.ChecksumOf(GameSelfCheck.Fields(copied.Resolve()));
    foreach (var top in module.Types)
        foreach (var line in ByName(All(top).ToList())) yield return line;
}

// Lookups by name (AccessTools, reflection, IL2CPP field pointers): every text of a class that is a member of a game type the same
// class names with typeof or by its class pointer.
IEnumerable<string> ByName(List<TypeDefinition> types)
{
    var code = types.SelectMany(t => t.Methods).Where(m => m.HasBody).SelectMany(m => m.Body.Instructions).ToList();
    var texts = Texts(code);
    var tokens = code.Where(i => i.OpCode == OpCodes.Ldtoken && i.Operand is TypeReference).Select(i => (TypeReference)i.Operand)
        .Concat(code.Select(i => (i.Operand as MemberReference)?.DeclaringType).OfType<GenericInstanceType>()
            .Where(t => t.ElementType.Name == "Il2CppClassPointerStore`1").Select(t => t.GenericArguments[0])).ToList();
    var tokenNames = tokens.Select(t => t.FullName).ToHashSet();
    foreach (var type in tokens.Where(t => game.Owns(t)).Select(t => t.Resolve()).Where(t => t != null).Distinct().SelectMany(All).ToList())
        foreach (var name in texts)
        {
            // The type itself or the base class that has the member, as reflection finds it.
            var owner = type;
            while (owner != null && game.Has(owner.Module.Assembly.Name.Name) && GameSelfCheck.Signatures(owner, name).Count == 0) owner = owner.BaseType?.Resolve();
            if (owner == null || !game.Has(owner.Module.Assembly.Name.Name)) continue;
            var all = GameSelfCheck.Signatures(owner, name);
            var methods = owner.Methods.Where(m => m.Name == name).ToList();
            // Of several overloads only those whose argument types the class names as well.
            var chosen = methods.Count < 2 ? all : Enumerable.Range(0, methods.Count).Where(i => methods[i].Parameters.All(p =>
                tokenNames.Contains(p.ParameterType.FullName) || texts.Contains(p.ParameterType.Name))).Select(i => all[i]).ToList();
            foreach (var signature in chosen.Count > 0 ? chosen : all) yield return "N " + At(owner) + "|" + name + "|" + GameBaselineFile.Short(signature);
        }
}

// The interop DLLs spell a compiler name like <Data>k__BackingField with underscores.
HashSet<string> Texts(IEnumerable<Instruction> code) => code.Where(i => i.OpCode == OpCodes.Ldstr).Select(i => (string)i.Operand)
    .Select(text => text.StartsWith('<') ? GameBaselineFile.Plain(text) : text).ToHashSet();

IEnumerable<string> Routines(ModuleDefinition module) => module.GetTypeReferences().Where(t => game.Owns(t)).Select(t => t.Resolve())
    .Where(t => t != null && t.Methods.Any(m => m.Name == "get___1__state"))
    .Select(t => "S " + At(t) + "|" + GameBaselineFile.ChecksumOf(GameSelfCheck.Fields(t)) + "|" + GameSelfCheck.Steps(t));

// Types the pack knows by their name only (GetIl2CppType().Name): a text that is the full name of a type of the game, or the short
// name of exactly one of its own. Keys of skills and effects are data, not types; Unity's types belong to the Unity version.
IEnumerable<string> Names(ModuleDefinition module)
{
    foreach (var name in Texts(module.GetTypes().SelectMany(t => t.Methods).Where(m => m.HasBody).SelectMany(m => m.Body.Instructions)))
    {
        if (name.StartsWith("SKILL_", StringComparison.Ordinal) || name.StartsWith("AFFECTER_", StringComparison.Ordinal)) continue;
        var type = name.Contains('.') ? game.Type("Assembly-CSharp", name) : typesByName[name].Count() == 1 ? typesByName[name].First() : null;
        if (type is { IsNested: false } && type.Namespace.StartsWith("Refactor", StringComparison.Ordinal)) yield return "T " + At(type);
    }
}

// Unity's own enums are left out: they belong to the Unity version, which the list holds.
IEnumerable<string> Enums(string folder)
{
    foreach (var (assembly, name, from, to) in enums.Own(folder))
    {
        if (assembly.StartsWith("Unity", StringComparison.Ordinal) || game.Type(assembly, name) is not { } type) continue;
        if (GameSelfCheck.Values(type).Any(pair => pair.Key != "Max" && long.Parse(pair.Value) >= from && long.Parse(pair.Value) <= to))
            throw new InvalidOperationException(name + " already uses a number from " + from + " to " + to);
        yield return $"F {At(type)}|{from}|{to}";
    }
    foreach (var (assembly, name, used) in enums.Of(folder))
    {
        if (assembly.StartsWith("Unity", StringComparison.Ordinal) || game.Type(assembly, name) is not { } type) continue;
        var values = GameSelfCheck.Values(type);
        if (used == null)
        {
            var highest = values.Where(pair => pair.Key != "Max").Max(pair => long.Parse(pair.Value));
            yield return "H " + At(type) + "|" + highest + "|" + GameBaselineFile.ChecksumOf(values, highest);
        }
        else if (values.Where(pair => used.Contains(pair.Key)).ToList() is { Count: > 0 } named)
            yield return "E " + At(type) + "|" + string.Join(",", named.Select(pair => pair.Key + "=" + pair.Value));
    }
}
