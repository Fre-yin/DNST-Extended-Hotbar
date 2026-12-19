namespace DungeonSettlers10Slots;

// Decides whether a file write inside SaveFile is the campaign file. A mod loader may
// route the save to another folder after the SaveFile prefix ran (the Dungeon Settlers Modded Loader does so
// natively for a new save name of a normal world), so the path is looked up again at
// write time. Without such a loader both lookups agree and nothing changes.
internal static class SavePathMatch
{
    internal static bool IsCampaignFile(string path, string prepared, Func<string> current)
    {
        if (SamePath(path, prepared)) return true;
        string now;
        try { now = current?.Invoke(); }
        catch (Exception) { return false; }
        return SamePath(path, now);
    }

    // Same file, regardless of separators or relative segments in either spelling.
    internal static bool SamePath(string left, string right)
    {
        if (string.Equals(left, right, StringComparison.OrdinalIgnoreCase)) return true;
        if (string.IsNullOrEmpty(left) || string.IsNullOrEmpty(right)) return false;
        try
        {
            return string.Equals(System.IO.Path.GetFullPath(left), System.IO.Path.GetFullPath(right),
                StringComparison.OrdinalIgnoreCase);
        }
        catch (Exception) { return false; }
    }
}
