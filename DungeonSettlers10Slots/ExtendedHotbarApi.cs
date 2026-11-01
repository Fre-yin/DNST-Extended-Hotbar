namespace DungeonSettlers10Slots;

// Public read-only interface for other mods, found by reflection; no reference to this
// assembly is required. It never changes hotbar state or the active item-slot context.
public static class ExtendedHotbarApi
{
    // Not const, so callers read the value of the installed hotbar.
    public static readonly int ApiVersion = 1;

    // Item keys on the hotbar's two additional item slots of one unit (slot 2 and 3;
    // slot 1 is the game's own). Always two entries; "" marks an empty slot. An unknown
    // unit, an invalid GUID or an inactive hotbar return two empty entries.
    public static string[] ExtraItemKeys(string unitGuid)
    {
        try { return ItemSlotLookup.ExtraKeys(ItemSlotStorage.States(), unitGuid); }
        catch (Exception) { return new[] { "", "" }; }
    }

    public static string[] ExtraItemKeys(Guid unitGuid) => ExtraItemKeys(unitGuid.ToString("D"));
}
