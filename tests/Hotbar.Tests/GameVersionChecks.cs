using System.Text.RegularExpressions;
using DungeonSettlersDelvers.Core;

// The check on a game version the hotbar does not know: its list of what the game must have and the copies of the saves.
// Reading the game's DLLs and asking the running game needs a game copy.
internal static class GameVersionChecks
{
    internal static void Run(Action<string, Action> test, string root)
    {
        var list = GameBaselineFile.Parse(File.ReadAllText(Path.Combine(root, "DungeonSettlersHotbar.BepInEx", "GameBaseline.txt")));
        var section = list.SectionFor("DungeonSettlersHotbar.BepInEx");
        test("game list: written from the supported game version", () =>
        {
            var source = File.ReadAllText(Path.Combine(root, "DungeonSettlers10Slots", "DungeonSettlers10SlotsMod.cs"));
            Check(list.Build == Regex.Match(source, "SupportedHash = \"([0-9A-F]{64})\"").Groups[1].Value && list.Unity.Length > 0);
        });
        test("game list: holds every patched method", () =>
        {
            Check(section != null && section.Members.Count(member => member.Patched) >= 30);
            Check(section.Members.Any(member => member.Patched && member.Name == "WriteJsonFileSafely"));
        });
        test("game list: a change inside a replaced slot method or a new field of the saved slots is a difference", () =>
        {
            Check(section.Members.Count(member => member.Replaced) == 3);
            Check(section.Members.Where(member => member.Replaced).All(member => member.Name is "Serialize" or "Deserialize"));
            foreach (var type in new[] { ".UnitQuickSlotContainer", ".QuickSlotData", ".QuickSlotSaveData" })
                Check(section.Routines.Any(data => data.Type.EndsWith(type, StringComparison.Ordinal) && data.Calls == GameBaselineFile.NoSteps));
        });
        test("game list: a moved number and another signature are differences", () =>
        {
            var inputs = section.Enums.Single(values => values.Values.Count > 0 && values.Type.EndsWith(".UIInputType", StringComparison.Ordinal));
            var moved = new Dictionary<string, string>(inputs.Values);
            Check(!GameBaselineFile.Moved(inputs, moved).Any());
            var first = moved.Keys.First();
            moved[first] = (int.Parse(moved[first]) + 1).ToString();
            Check(GameBaselineFile.Moved(inputs, moved).Count() == 1);
            Check(GameBaselineFile.Changed(section.Members[0], 1, new[] { "System.Void(System.Object other)!" }) != null);
        });
        test("game list: the hotbar's own numbers must stay free", () =>
        {
            var free = section.Enums.Where(values => values.Free != null).ToList();
            foreach (var number in new[] { 22001, 22002, 22101, 22102, 22103, 22104 })
                Check(free.Any(values => values.Type.EndsWith(".UIInputType", StringComparison.Ordinal) && values.Free.Value.From <= number && values.Free.Value.To >= number));
            var keys = free.Single(values => values.Type.EndsWith(".KeyInputType", StringComparison.Ordinal));
            Check(keys.Free.Value.From <= 12005 && keys.Free.Value.To >= 12109);
            Check(GameBaselineFile.Moved(keys, new Dictionary<string, string> { ["Taken"] = "12005" }).Any());
        });
        test("version notice: the hotbar speaks only where Core does not, whoever loads first, and once for each version", () =>
        {
            var folder = Path.Combine(Path.GetTempPath(), "hotbar-notice-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            void Start() => AppDomain.CurrentDomain.SetData(VersionNoticeTurn.Name, null);
            try
            {
                // The hotbar has loaded before Core and comes first in the title.
                Start();
                VersionNoticeTurn.Reserve();
                Check(!VersionNoticeTurn.Take(folder, false) && VersionNoticeTurn.Take(folder, true) && !VersionNoticeTurn.Take(folder, false));
                // Core comes first in the title.
                Start();
                VersionNoticeTurn.Reserve();
                Check(VersionNoticeTurn.Take(folder, true) && !VersionNoticeTurn.Take(folder, false));
                // Core is missing or stays off.
                Start();
                Check(VersionNoticeTurn.Take(folder, false) && !VersionNoticeTurn.Take(folder, false));
                File.WriteAllText(VersionNoticeTurn.Mark(folder), "");
                Start();
                Check(!VersionNoticeTurn.Take(folder, false));
            }
            finally
            {
                Start();
                Directory.Delete(folder, true);
            }
        });
        test("save copies: before the first overwrite only, never replaced, none on the supported version", () =>
        {
            var folder = Path.Combine(Path.GetTempPath(), "hotbar-version-" + Guid.NewGuid().ToString("N"));
            var save = Path.Combine(folder, "Clan.json");
            var copy = Path.Combine(folder, "backups", GameVersionBackup.Saves, "Clan.json");
            Directory.CreateDirectory(folder);
            try
            {
                File.WriteAllText(save, "old");
                GameVersionBackup.Use(null);
                GameVersionBackup.Before(save, GameVersionBackup.Saves);
                Check(!File.Exists(copy));
                GameVersionBackup.Use(Path.Combine(folder, "backups"));
                GameVersionBackup.Before(save, GameVersionBackup.Saves);
                File.WriteAllText(save, "new");
                GameVersionBackup.Use(Path.Combine(folder, "backups"));
                GameVersionBackup.Before(save, GameVersionBackup.Saves);
                Check(File.ReadAllText(copy) == "old" && Directory.GetFiles(Path.GetDirectoryName(copy)).Length == 1);
            }
            finally
            {
                GameVersionBackup.Use(null);
                Directory.Delete(folder, true);
            }
        });
    }

    private static void Check(bool value) { if (!value) throw new Exception("assertion failed"); }
}
