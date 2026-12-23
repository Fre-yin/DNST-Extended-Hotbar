using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Which values of the game's enums the sources use. The compiler resolves every name, so an alias or a missing type in front does
// not matter.
//   named      Type.Value, or a number known beforehand turned into it: that value
//   own        a number known beforehand that the enum does not have: the pack added it, the game must leave it free
//   converted  a value turned into a number or back, not known beforehand: the whole enum
//   parsed     Enum.Parse of a text: the values that stand as a text in the sources
internal sealed class EnumUse
{
    // Only their named values count: the numbers are only handed on, or they are own ones far above the game's.
    private static readonly string[] NamedOnly = { "KeyInputType" };
    private const string Implicit = "global using System; global using System.Collections.Generic; global using System.IO; global using System.Linq;"
        + " global using System.Net.Http; global using System.Threading; global using System.Threading.Tasks;";
    private readonly Dictionary<string, Dictionary<INamedTypeSymbol, Use>> uses = new();

    private sealed class Use
    {
        internal bool Whole;
        internal readonly HashSet<string> Names = new();
        internal readonly HashSet<long> Own = new();
        internal readonly HashSet<string> Where = new();
    }

    internal EnumUse(IEnumerable<(string Name, string Folder)> packs, string interop, string loader)
    {
        var options = new CSharpParseOptions(LanguageVersion.Latest, preprocessorSymbols: new[] { "BEPINEX" });
        var references = ((string)AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES")!).Split(';')
            .Where(path => Path.GetFileName(path) is var name && (name.StartsWith("System.") || name is "netstandard.dll" or "mscorlib.dll" or "Microsoft.Win32.Registry.dll" or "Microsoft.Win32.Primitives.dll"))
            .Concat(Directory.EnumerateFiles(interop, "*.dll"))
            .Concat(new[] { "0Harmony.dll", "Il2CppInterop.Runtime.dll", "Il2CppInterop.Common.dll", "Mono.Cecil.dll", "BepInEx.Core.dll", "BepInEx.Unity.IL2CPP.dll" }.Select(name => Path.Combine(loader, name)))
            .Select(path => (MetadataReference)MetadataReference.CreateFromFile(path)
                .WithAliases(Path.GetFileName(path) == "UnityEngine.CoreModule.dll" ? new[] { "global", "UnityCore" } : new[] { "global" })).ToList();
        foreach (var (name, folder) in packs)
        {
            var trees = Sources(folder)
                .Select(file => CSharpSyntaxTree.ParseText(File.ReadAllText(file), options, file)).Append(CSharpSyntaxTree.ParseText(Implicit, options)).ToList();
            var compilation = CSharpCompilation.Create(name, trees, references, new CSharpCompilationOptions(OutputKind.DynamicallyLinkedLibrary, allowUnsafe: true));
            var broken = compilation.GetDiagnostics().Where(problem => problem.Severity == DiagnosticSeverity.Error).ToList();
            if (broken.Count > 0) throw new InvalidOperationException(broken.Count + " errors in the sources of " + name + ": " + string.Join("\n", broken.Take(8)));
            uses[folder] = Look(compilation);
            // The next pack may build on this one.
            references.Add(compilation.ToMetadataReference());
        }
    }

    // "Source;Shared;-MelonEntry.cs;+KeyInputType:12005-12110": folders and single files; with "-" in front the end of a path that is
    // left out, with "+" own numbers of an enum that the sources work out.
    private static IEnumerable<string> Sources(string list)
    {
        var parts = list.Split(';').Where(part => !part.StartsWith('+')).ToLookup(part => part.StartsWith('-'));
        var without = parts[true].Select(part => Path.DirectorySeparatorChar + part.Substring(1)).Concat(new[] { "\\obj", "\\bin" }).ToList();
        return parts[false].SelectMany(part => File.Exists(part) ? new[] { part } : Directory.EnumerateFiles(part, "*.cs", SearchOption.AllDirectories))
            .Where(file => !without.Any(end => Path.GetFullPath(file).Contains(end + Path.DirectorySeparatorChar) || file.EndsWith(end)));
    }

    // null for the values: the whole enum.
    internal IEnumerable<(string Assembly, string Name, HashSet<string> Values)> Of(string folder)
        => uses[folder].Select(pair => (pair.Key.ContainingAssembly.Name, NameOf(pair.Key), pair.Value.Whole ? null : pair.Value.Names));

    // The numbers a pack adds to an enum of the game, as ranges.
    internal IEnumerable<(string Assembly, string Name, long From, long To)> Own(string folder)
    {
        foreach (var (type, use) in uses[folder])
            foreach (var number in use.Own) yield return (type.ContainingAssembly.Name, NameOf(type), number, number);
        foreach (var part in folder.Split(';').Where(part => part.StartsWith('+')))
        {
            var cut = part.Split(':', '-');
            var type = uses[folder].Keys.Single(candidate => candidate.Name == cut[0].Substring(1));
            yield return (type.ContainingAssembly.Name, NameOf(type), long.Parse(cut[1]), long.Parse(cut[2]));
        }
    }

    // Where a whole enum comes from, for the reader of the list.
    internal IEnumerable<string> Reasons()
        => uses.SelectMany(pack => pack.Value).Where(pair => pair.Value.Whole).Select(pair => pair.Key.Name + ": " + string.Join(", ", pair.Value.Where.Take(6)));

    private static string NameOf(INamedTypeSymbol type)
        => type.ContainingType != null ? NameOf(type.ContainingType) + "/" + type.MetadataName
            : type.ContainingNamespace.IsGlobalNamespace ? type.MetadataName : type.ContainingNamespace.ToDisplayString() + "." + type.MetadataName;

    private static Dictionary<INamedTypeSymbol, Use> Look(CSharpCompilation compilation)
    {
        var found = new Dictionary<INamedTypeSymbol, Use>(SymbolEqualityComparer.Default);
        var texts = compilation.SyntaxTrees.SelectMany(tree => tree.GetRoot().DescendantNodes()).OfType<LiteralExpressionSyntax>()
            .Where(literal => literal.IsKind(SyntaxKind.StringLiteralExpression)).Select(literal => literal.Token.ValueText).ToHashSet();
        foreach (var tree in compilation.SyntaxTrees)
        {
            var model = compilation.GetSemanticModel(tree);
            foreach (var node in tree.GetRoot().DescendantNodes())
            {
                if (node is IdentifierNameSyntax identifier && model.GetSymbolInfo(identifier).Symbol is IFieldSymbol { HasConstantValue: true } field
                    && GameEnum(field.ContainingType) is { } owner) Of(owner).Names.Add(field.Name);
                else if (node is CastExpressionSyntax cast) Converted(model, cast);
                else if (node is InvocationExpressionSyntax call && model.GetSymbolInfo(call).Symbol is IMethodSymbol { ContainingType: { Name: "Enum", ContainingNamespace.Name: "System" } } method
                    && method.Name is "Parse" or "TryParse")
                    foreach (var parsed in method.TypeArguments.Select(GameEnum).Where(type => type != null))
                        Of(parsed!).Names.UnionWith(Values(parsed!).Select(value => value.Name).Where(texts.Contains));
            }
        }
        return found;

        Use Of(INamedTypeSymbol type) => found.TryGetValue(type, out var use) ? use : found[type] = new Use();

        INamedTypeSymbol GameEnum(ITypeSymbol type)
        {
            if (type is INamedTypeSymbol { OriginalDefinition.SpecialType: SpecialType.System_Nullable_T } nullable) type = nullable.TypeArguments[0];
            return type is INamedTypeSymbol { TypeKind: TypeKind.Enum } named && !SymbolEqualityComparer.Default.Equals(named.ContainingAssembly, compilation.Assembly)
                && !named.ContainingAssembly.Name.StartsWith("System") ? named : null;
        }

        void Converted(SemanticModel model, CastExpressionSyntax cast)
        {
            var from = model.GetTypeInfo(cast.Expression).Type;
            var to = model.GetTypeInfo(cast.Type).Type;
            var type = GameEnum(to) ?? GameEnum(from);
            if (type == null || GameEnum(to) != null && GameEnum(from) != null && SymbolEqualityComparer.Default.Equals(GameEnum(to), GameEnum(from))
                || from?.SpecialType == SpecialType.System_Object || to?.SpecialType == SpecialType.System_Object) return;
            var use = Of(type);
            var constant = model.GetConstantValue(cast.Expression);
            if (constant.HasValue && constant.Value != null)
            {
                var number = Convert.ToInt64(constant.Value);
                var names = Values(type).Where(value => Convert.ToInt64(value.ConstantValue) == number).Select(value => value.Name).ToList();
                use.Names.UnionWith(names);
                if (names.Count == 0) use.Own.Add(number);
            }
            else if (!NamedOnly.Contains(type.Name))
            {
                use.Whole = true;
                use.Where.Add(Path.GetFileName(cast.SyntaxTree.FilePath) + ":" + (cast.GetLocation().GetLineSpan().StartLinePosition.Line + 1));
            }
        }

        static IEnumerable<IFieldSymbol> Values(INamedTypeSymbol type) => type.GetMembers().OfType<IFieldSymbol>().Where(field => field.HasConstantValue);
    }
}
