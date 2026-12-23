using DungeonSettlersDelvers.Core;
using Il2CppInterop.Runtime.Attributes;
using UnityEngine;

namespace DungeonSettlers10Slots;

// On a game version the hotbar was not checked with: it checks itself (Shared, the same files as in Delvers Core) and starts only
// when everything it uses in the game is there and unchanged. Then saves are copied before they are first overwritten, and the
// player is told once. With Core installed both share the folder of the copies and the notice; each decides for itself.
// Nothing here names a type of the game before the check has passed.
internal static class GameVersionCheck
{
    private const int MaxLines = 20;

    internal static bool Passes(string gameHash, HotbarLog log)
    {
        GameVersionBackup.Use(null);
        try { return Look(gameHash, log); }
        catch (Exception ex)
        {
            log.Error("HOTBAR_SELF_CHECK_FAILED " + ex.GetType().Name + ": " + ex.Message);
            return false;
        }
    }

    private static bool Look(string gameHash, HotbarLog log)
    {
        var own = typeof(GameVersionCheck).Assembly;
        var id = GameVersionBackup.FolderName(Application.version, gameHash);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        var result = GameRuntimeCheck.Compare(new[] { own.Location }, own.GetManifestResourceStream("GameBaseline.txt"));
        foreach (var method in result.Inside.Take(MaxLines)) log.Msg("HOTBAR_SELF_CHECK_INSIDE_CHANGED " + method);
        var numbers = $"game={id} checked={result.Checked} differences={result.Problems.Count} insideChanged={result.Inside.Count} ms={watch.ElapsedMilliseconds}";
        if (result.Problems.Count > 0)
        {
            log.Error("HOTBAR_SELF_CHECK_FAILED " + numbers + "; the hotbar stays off, waiting for an update.");
            foreach (var problem in result.Problems.Take(MaxLines)) log.Error("HOTBAR_SELF_CHECK_MISSING " + problem);
            return false;
        }
        GameVersionBackup.Use(Path.Combine(GameVersionBackup.Root(Application.persistentDataPath, Path.GetDirectoryName(Application.dataPath)), id),
            log.Msg, log.Warning, Application.persistentDataPath);
        log.Warning("HOTBAR_SELF_CHECK_PASSED " + numbers + "; not checked with this game version yet, saves are backed up first.");
        return true;
    }

    // null on the checked version or when the notice was seen. Whether Core shows it for all is decided in the title.
    internal static System.Collections.IEnumerator Notice(HotbarLog log)
        => TitleNotice.OncePerVersion(GameVersionNoticeText.Key, false, GameVersionNoticeText.Register, text => log.Msg("HOTBAR_VERSION_NOTICE " + text));
}
