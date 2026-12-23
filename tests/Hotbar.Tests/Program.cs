using System.Text.Json;
using DungeonSettlers10Slots;

var failed = 0;
var passed = 0;
var property = ItemSlotSaveCodec.Property;
var id = "b480d9fa-af1e-473f-b4ba-82017384857a";
void Check(bool value) { if (!value) throw new Exception("assertion failed"); }
void Reject(Action action)
{
    try { action(); }
    catch (FormatException) { return; }
    throw new Exception("unsafe write was accepted");
}
void Test(string name, Action action)
{
    try { action(); passed++; Console.WriteLine("PASS " + name); }
    catch (Exception ex) { failed++; Console.WriteLine("FAIL " + name + ": " + ex.Message); }
}
string Wrap(string payload) => "{\"" + property + "\":" + payload + "}";

Test("vanilla save", () => Check(ItemSlotSaveCodec.Decode("{}").Units.Count == 0));
Test("keys, escaping, numeric precision and native bytes", () =>
{
    var state = new ItemSlotState();
    state.Units.Add(id, new[] { "ITEM_\"quoted\\key", "Ä\nfood" });
    var native = "{\"Native\":9007199254740993,\"Nested\":{\"x\":1e-50}} \r\n";
    var json = ItemSlotSaveCodec.Encode(native, state);
    Check(json.StartsWith(native[..native.LastIndexOf('}')]) && json.EndsWith("} \r\n"));
    var restored = ItemSlotSaveCodec.Decode(json);
    Check(restored.Units[id].SequenceEqual(state.Units[id]));
});
Test("snapshot copies do not alias live keys", () =>
{
    var state = new ItemSlotState(); state.Units.Add(id, new[] { "a", "b" });
    var snapshot = state.Copy(); state.Units[id][0] = "changed";
    Check(snapshot.Units[id][0] == "a");
});
foreach (var payload in new[] { "null", "[]", "{\"Version\":2,\"Future\":true}",
    "{\"Version\":1,\"Units\":{},\"Future\":9007199254740993}",
    "{\"Version\":1,\"Units\":{\"bad-guid\":[\"a\",\"b\"]}}" })
    Test("opaque extension preserved: " + payload, () =>
    {
        var state = ItemSlotSaveCodec.Decode(Wrap(payload));
        Check(state.OpaqueExtension == payload);
        Check(ItemSlotSaveCodec.Encode("{}", state) == Wrap(payload));
    });
Test("reject invalid native JSON on write", () => Reject(() => ItemSlotSaveCodec.Encode("this is not JSON}", new ItemSlotState())));
Test("reject duplicate extension on write", () => Reject(() => ItemSlotSaveCodec.Encode(Wrap("{}"), new ItemSlotState())));
Test("native-compatible comments/trailing commas on load", () =>
    Check(ItemSlotSaveCodec.Decode("{/*comment*/\"Native\":1,}").SaveBlockReason == null));
foreach (var json in new[] { "", "[1,2]", "{bad", "{\"" + property + "\":{},\"" + property + "\":{}}" })
    Test("unreadable/ambiguous input blocks subsequent save: " + json, () =>
    {
        var state = ItemSlotSaveCodec.Decode(json);
        Check(state.SaveBlockReason != null && state.Copy().SaveBlockReason == state.SaveBlockReason);
        Reject(() => ItemSlotSaveCodec.Encode("{}", state));
    });
Test("FIFO stays bounded and retains the newest 64 through slot reuse", () =>
{
    var cache = new BoundedSnapshotCache<int, string>(64);
    for (var i = 0; i < 1000; i++) cache.Put(i, i.ToString());
    for (var i = 0; i < 1000; i++) Check(cache.TryGetValue(i, out var text) == (i >= 936) && (i < 936 || text == i.ToString()));
    cache.Put(936, "updated"); cache.Put(1000, "new");
    Check(!cache.TryGetValue(936, out _) && cache.TryGetValue(937, out _));
    cache.Clear(); Check(!cache.TryGetValue(1000, out _));
    cache.Put(1, "after-clear"); Check(cache.TryGetValue(1, out var value) && value == "after-clear");
});
Test("extra item lookup returns both keys and normalizes the GUID text", () =>
{
    var state = new ItemSlotState(); state.Units.Add(id, new[] { "ITEM_Bandage", "" });
    var keys = ItemSlotLookup.ExtraKeys(new[] { state }, "{" + id.ToUpperInvariant() + "}");
    Check(keys.Length == 2 && keys[0] == "ITEM_Bandage" && keys[1] == "");
    keys[0] = "changed"; Check(state.Units[id][0] == "ITEM_Bandage");
});
Test("extra item lookup is empty for unknown, invalid or missing input", () =>
{
    var state = new ItemSlotState(); state.Units.Add(id, new[] { "a", "b" });
    foreach (var keys in new[]
    {
        ItemSlotLookup.ExtraKeys(new[] { state }, "00000000-0000-0000-0000-000000000001"),
        ItemSlotLookup.ExtraKeys(new[] { state }, "not-a-guid"),
        ItemSlotLookup.ExtraKeys(new[] { state }, null),
        ItemSlotLookup.ExtraKeys(null, id),
        ItemSlotLookup.ExtraKeys(new ItemSlotState[] { null }, id)
    })
        Check(keys.Length == 2 && keys.All(key => key == ""));
});
Test("extra item lookup takes the first container that knows the unit", () =>
{
    var other = new ItemSlotState();
    var state = new ItemSlotState(); state.Units.Add(id, new[] { null, "ITEM_Ointment" });
    var keys = ItemSlotLookup.ExtraKeys(new[] { other, state }, id);
    Check(keys[0] == "" && keys[1] == "ITEM_Ointment");
});
Test("save path: an unchanged campaign path is recognized without a second lookup", () =>
{
    var path = Path.Combine(Path.GetTempPath(), "Saves", "Hero.json");
    var lookups = 0;
    Check(SavePathMatch.IsCampaignFile(path, path, () => { lookups++; return path; }));
    Check(SavePathMatch.IsCampaignFile(path.Replace('\\', '/'), path, () => { lookups++; return path; }));
    Check(lookups == 0);
});
Test("save path: a loader that routes the save between prefix and write is followed", () =>
{
    // The Dungeon Settlers Modded Loader: the prefix sees its own folder, the native SaveFile hook then routes
    // the new save name of a normal world to the game's folder before the file is written.
    var loader = Path.Combine(Path.GetTempPath(), "profiles", "modded", "Saves", "Hero.json");
    var game = Path.Combine(Path.GetTempPath(), "LocalLow", "Saves", "Hero.json");
    var routed = false;
    Func<string> current = () => routed ? game : loader;
    routed = true;
    Check(SavePathMatch.IsCampaignFile(game, loader, current));
    Check(!SavePathMatch.IsCampaignFile(Path.Combine(Path.GetTempPath(), "LocalLow", "Saves", "SaveHeaders.json"), loader, current));
    Check(!SavePathMatch.IsCampaignFile(Path.Combine(Path.GetTempPath(), "LocalLow", "Saves", "Other.json"), loader, current));
});
Test("save path: without a loader nothing else is accepted, and a failing lookup keeps the prepared path", () =>
{
    var path = Path.Combine(Path.GetTempPath(), "Saves", "Hero.json");
    var other = Path.Combine(Path.GetTempPath(), "Saves", "Hero2.json");
    Check(!SavePathMatch.IsCampaignFile(other, path, () => path));
    Check(!SavePathMatch.IsCampaignFile(other, path, () => throw new InvalidOperationException()));
    Check(SavePathMatch.IsCampaignFile(path, path, () => throw new InvalidOperationException()));
    Check(!SavePathMatch.IsCampaignFile(other, path, () => null));
    Check(!SavePathMatch.IsCampaignFile(other, path, null));
});
Test("a campaign file written without the extension loads with empty extra slots", () =>
    Check(ItemSlotSaveCodec.Decode("{\"PlayerUnitsSaveData\":{}}").Units.Count == 0));
Test("Harmony patches bind game arguments by name, never by position", () =>
{
    // __0, __1, … silently bind the wrong value under BepInEx when the game inserts a parameter.
    var positional = new System.Text.RegularExpressions.Regex(@"\b__[0-9]+\b");
    Check(positional.IsMatch("static void Prefix(int __1)") && !positional.IsMatch("static void Prefix(int __instance, int slotIndex)"));
    var source = AppContext.BaseDirectory;
    while (source != null && !Directory.Exists(Path.Combine(source, "DungeonSettlers10Slots"))) source = Path.GetDirectoryName(source);
    Check(source != null);
    var files = Directory.GetFiles(Path.Combine(source, "DungeonSettlers10Slots"), "*.cs")
        .Concat(Directory.GetFiles(Path.Combine(source, "DungeonSettlersHotbar.BepInEx"), "*.cs")).ToArray();
    Check(files.Length > 20);
    var found = files.SelectMany(file => File.ReadLines(file).Select((line, i) => (file, line, i)))
        .Where(entry => positional.IsMatch(entry.line))
        .Select(entry => Path.GetFileName(entry.file) + ":" + (entry.i + 1)).ToArray();
    if (found.Length > 0) throw new Exception("positional Harmony arguments: " + string.Join(", ", found));
});
Test("version is the same in both projects and both plugin entry points", () =>
{
    var source = AppContext.BaseDirectory;
    while (source != null && !Directory.Exists(Path.Combine(source, "DungeonSettlers10Slots"))) source = Path.GetDirectoryName(source);
    Check(source != null);
    string Find(string file, string pattern) =>
        System.Text.RegularExpressions.Regex.Match(File.ReadAllText(Path.Combine(source, file)), pattern).Groups[1].Value;
    var version = Find("DungeonSettlersHotbar.BepInEx/DungeonSettlersHotbar.BepInEx.csproj", @"<Version>([0-9.]+)</Version>");
    Check(version.Length > 0);
    Check(Find("DungeonSettlers10Slots/DungeonSettlers10Slots.csproj", @"<Version>([0-9.]+)</Version>") == version);
    Check(Find("DungeonSettlersHotbar.BepInEx/Plugin.cs", @"""Extended Hotbar \(BepInEx\)"", ""([0-9.]+)""") == version);
    Check(Find("DungeonSettlers10Slots/MelonEntry.cs", @"""Extended Hotbar"", ""([0-9.]+)""") == version);
});
if (args.Length == 1)
    Test("real autosave read-only roundtrip", () =>
    {
        var json = File.ReadAllText(args[0]);
        var state = ItemSlotSaveCodec.Decode(json);
        Check(state.Units.Count > 0 && state.OpaqueExtension == null);
        Check(ItemSlotSaveCodec.Decode(ItemSlotSaveCodec.Encode("{}", state)).Units[id].SequenceEqual(state.Units[id]));
    });
LocalizationChecks.Run(Test);
var root = AppContext.BaseDirectory;
while (!File.Exists(Path.Combine(root, "NuGet.Config")) || !Directory.Exists(Path.Combine(root, "Shared"))) root = Path.GetDirectoryName(root)!;
GameVersionChecks.Run(Test, root);
Console.WriteLine($"RESULT {passed} passed, {failed} failed");
return failed == 0 ? 0 : 1;
