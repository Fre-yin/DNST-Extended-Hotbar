using HarmonyLib;
#if BEPINEX
using global::Refactor;
#else
using Il2CppRefactor;
#endif

namespace DungeonSettlers10Slots;

[HarmonyPatch(typeof(SaveLoadHelper), nameof(SaveLoadHelper.DeserializeCampaignSaveDataSafely))]
internal static class LoadItemExtension
{
    static void Postfix(string json, CampaignSaveData __result)
    {
        var state = ItemSlotSaveCodec.Decode(json);
        ItemSlotStorage.Remember(__result.PlayerUnitsSaveData?.QuickSlots, state);
        if (state.OpaqueExtension != null)
            DungeonSettlers10SlotsMod.Log.Warning("Unbekannte Itemslot-Zusatzdaten: unverändert erhalten; Zusatzslots in diesem Spielstand gesperrt.");
        if (state.SaveBlockReason != null) DungeonSettlers10SlotsMod.Log.Error(state.SaveBlockReason + " Weiterspeichern gesperrt; Originaldatei bleibt erhalten.");
    }
}

[HarmonyPatch(typeof(SaveLoadHelper), nameof(SaveLoadHelper.SaveFile))]
internal static class SaveItemExtension
{
    internal sealed class WriteContext
    {
        internal readonly WriteContext Previous;
        internal string Path;
        internal ItemSlotState State;
        internal bool CampaignPrepared;
        internal bool Failed;
        internal WriteContext(WriteContext previous) { Previous = previous; }
    }
    [ThreadStatic] internal static WriteContext Current;

    static bool Prefix(CampaignSaveData saveData, out WriteContext __state, ref bool __result)
    {
        __state = Current = new WriteContext(Current);
        try
        {
            if (!ItemSlotStorage.TrySnapshot(saveData.PlayerUnitsSaveData?.QuickSlots, out var state))
                throw new InvalidOperationException("Zuordnung der Itemslot-Zusatzdaten fehlt.");
            if (state.SaveBlockReason != null) throw new InvalidOperationException(state.SaveBlockReason);
            Current.State = state;
            Current.Path = SaveLoadHelper.GetCampaignSavePath(saveData.CampaignSaveHeader.SaveName);
            if (string.IsNullOrEmpty(Current.Path)) throw new InvalidOperationException("Kampagnenpfad fehlt.");
            return true;
        }
        catch (Exception ex)
        {
            Current.Failed = true;
            __result = false;
            DungeonSettlers10SlotsMod.Log.Error("Speichern abgebrochen; vorhandene Datei bleibt unverändert: " + ex.Message);
            return false;
        }
    }

    static void Postfix(WriteContext __state, ref bool __result)
    {
        // The native save reported success, but the campaign file never passed through
        // the item-slot encoder: say so instead of failing silently.
        if (__result && __state != null && !__state.Failed && !__state.CampaignPrepared)
            DungeonSettlers10SlotsMod.Log.Error("Speichern nicht bestätigt: Die Kampagnendatei wurde ohne Itemslot-Zusatzdaten geschrieben (unerwarteter Speicherpfad).");
        if (__state == null || __state.Failed || !__state.CampaignPrepared) __result = false;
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

    static void Finalizer(WriteContext __state) => Current = __state?.Previous;
}

    [HarmonyPatch(typeof(SaveLoadHelper), nameof(SaveLoadHelper.WriteJsonFileSafely))]
    internal static class WriteItemExtension
    {
        static bool Prefix(string path, ref string contents)
        {
            var context = SaveItemExtension.Current;
            if (context == null) return true;
            if (context.Failed) return false; // Also suppress the subsequent save-header write.
            if (!SaveItemExtension.SamePath(path, context.Path)) return true;
            if (context.CampaignPrepared) return true;
            try
            {
                contents = ItemSlotSaveCodec.Encode(contents, context.State?.Copy());
                context.CampaignPrepared = true;
                return true;
            }
        catch (Exception ex)
        {
            // Managed exceptions must not escape into the IL2CPP trampoline:
            // explicitly skip the native write instead of risking plain JSON.
            context.Failed = true;
            DungeonSettlers10SlotsMod.Log.Error("Itemslot-Speicherung abgebrochen; Datei bleibt unverändert: " + ex.Message);
            return false;
        }
    }

    static void Finalizer(Exception __exception, string path)
    {
        var context = SaveItemExtension.Current;
        if (__exception != null && context != null && SaveItemExtension.SamePath(path, context.Path))
            context.Failed = true;
    }
}

[HarmonyPatch(typeof(SaveLoadHelper), nameof(SaveLoadHelper.UpsertSaveHeaderCache))]
internal static class GuardItemSaveHeader
{
    [HarmonyPriority(Priority.First)]
    static bool Prefix(ref bool __result)
    {
        var context = SaveItemExtension.Current;
        if (context == null || context.CampaignPrepared && !context.Failed) return true;
        __result = false;
        return false;
    }
}
