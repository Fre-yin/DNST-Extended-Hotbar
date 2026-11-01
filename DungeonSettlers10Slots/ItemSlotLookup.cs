namespace DungeonSettlers10Slots;

// Read-only lookup of the two extra item keys. Pure managed code without native
// calls, shared by the public API and the offline tests.
internal static class ItemSlotLookup
{
    internal const int ExtraSlots = 2;

    internal static string[] ExtraKeys(IEnumerable<ItemSlotState> states, string unitGuid)
    {
        var result = new string[ExtraSlots];
        for (var i = 0; i < result.Length; i++) result[i] = "";
        if (states == null || !Guid.TryParse(unitGuid, out var guid)) return result;
        // Stored keys use the native Guid text, which is the lowercase "D" format.
        var id = guid.ToString("D");
        foreach (var state in states)
        {
            if (state == null) continue;
            lock (state.Sync)
            {
                if (!state.Units.TryGetValue(id, out var keys) || keys == null) continue;
                for (var i = 0; i < result.Length && i < keys.Length; i++) result[i] = keys[i] ?? "";
                return result;
            }
        }
        return result;
    }
}
