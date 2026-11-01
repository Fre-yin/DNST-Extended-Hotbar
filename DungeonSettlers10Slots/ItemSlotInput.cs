using System.Reflection;
using HarmonyLib;
#if BEPINEX
using global::Refactor.Control;
using global::Refactor.Main;
using global::Refactor.Main.Event;
using global::Refactor.Main.InputModule;
#else
using Il2CppRefactor.Control;
using Il2CppRefactor.Main;
using Il2CppRefactor.Main.Event;
using Il2CppRefactor.Main.InputModule;
#endif

namespace DungeonSettlers10Slots;

internal static class ItemSlotInput
{
    internal const UIInputType Use = (UIInputType)22101;
    internal const UIInputType Set = (UIInputType)22102;
    internal const UIInputType Unset = (UIInputType)22103;
    internal const UIInputType Show = (UIInputType)22104;
    internal static KeyInputType Key(int slot) => slot == 0 ? KeyInputType.UseItemQuickSlot_1 : (KeyInputType)(12100 + slot);
    internal static bool IsExtra(KeyInputType type) => type == Key(1) || type == Key(2);
    internal static readonly (UIInputType Extra, UIInputType Native)[] Actions =
    {
        (Use, UIInputType.QuickSlot_UseItem), (Set, UIInputType.InteractionOption_SetItemQuickSlot),
        (Unset, UIInputType.InteractionOption_UnsetItemQuickSlot), (Show, UIInputType.ShowInteraction_ItemQuickSlot)
    };

    // Native UseItemQuickSlotRequested has no index. Retain slot metadata until
    // the normal event dispatcher delivers that exact native object, not just
    // until the input factory returns. Strong references prevent pointer reuse.
    const int MaxPending = 256;
    static readonly object sync = new();
    static readonly Dictionary<IntPtr, (IEventData Event, int Slot)> pending = new();
    static Queue<IntPtr> pendingOrder = new();
    internal static void Tag(ref IEventData evt, int slot)
    {
        if (evt == null || !ItemSlotContext.IsExtra(slot)) return;
        lock (sync)
        {
            if (pending.TryGetValue(evt.Pointer, out _))
            {
                pending[evt.Pointer] = (evt, slot);
                return;
            }
            if (pending.Count >= MaxPending)
                EvictOldestPending();
            if (pending.Count >= MaxPending)
            {
                evt = null; // Never fall back to executing item 1 when metadata is lost.
                DungeonSettlers10SlotsMod.Log.Warning("Zusatz-Itemeingabe verworfen: Ereigniswarteschlange voll.");
                return;
            }
            pendingOrder.Enqueue(evt.Pointer);
            pending.Add(evt.Pointer, (evt, slot));
        }
    }
    static bool evictionLogged;
    // A full table means earlier tagged events were never dispatched (dropped by an
    // input gate). The oldest entries are those leaks; a live event would need 256
    // newer tags before its own dispatch. Warn once so a real leak stays visible.
    static void EvictOldestPending()
    {
        var evicted = 0;
        while (pending.Count >= MaxPending && pendingOrder.Count != 0)
        {
            if (pending.Remove(pendingOrder.Dequeue())) evicted++;
        }
        if (evicted == 0 || evictionLogged) return;
        evictionLogged = true;
        DungeonSettlers10SlotsMod.Log.Warning($"Zusatz-Itemeingabe: {evicted} nie zugestellte Ereignisse verworfen (Warteschlange voll). Diese Meldung erscheint nur einmal.");
    }
    static void RemoveFromOrder(IntPtr pointer)
    {
        if (pendingOrder.Count == 0) return;
        var cleaned = new Queue<IntPtr>(pendingOrder.Count);
        foreach (var item in pendingOrder)
            if (item != pointer)
                cleaned.Enqueue(item);
        pendingOrder = cleaned;
    }
    internal static int Take(Il2CppSystem.Object evt)
    {
        if (evt == null) return 0;
        lock (sync)
        {
            if (!pending.Remove(evt.Pointer, out var item)) return 0;
            RemoveFromOrder(evt.Pointer);
            return item.Slot;
        }
    }
}

[HarmonyPatch(typeof(InputEventFactory), nameof(InputEventFactory.ConvertKeyInputToEventData))]
internal static class ExtraItemKeyEvent
{
    static void Prefix(ref KeyInputType keyInput, out int __state)
    {
        __state = ItemSlotInput.IsExtra(keyInput) ? (int)keyInput - 12100 : 0;
        if (__state != 0) keyInput = KeyInputType.UseItemQuickSlot_1;
    }
    static void Postfix(int __state, ref IEventData __result)
    {
        if (__state == 0 || __result == null) return;
        if (__result.TryCast<UseItemQuickSlotRequested>() == null) { __result = null; return; }
        ItemSlotInput.Tag(ref __result, __state);
    }
}

[HarmonyPatch(typeof(InputEventFactory), nameof(InputEventFactory.ConvertUIEventToEventData), new[] { typeof(UIInput), typeof(ModifierKey) })]
internal static class ExtraItemUIEvent
{
    // DS_B.0.4.23 adds a modifier argument. Remap only the action/slot;
    // the original method receives the player's modifier unchanged.
    static bool Prefix(ref UIInput uiInput, out int __state, ref IEventData __result)
    {
        __state = 0;
        foreach (var action in ItemSlotInput.Actions)
        {
            if (uiInput.UIInputType != action.Extra) continue;
            if (!ItemSlotContext.IsExtra(uiInput.ParamIndex1)) { __result = null; return false; }
            __state = uiInput.ParamIndex1;
            uiInput.UIInputType = action.Native;
            return true;
        }
        return true;
    }
    static void Postfix(int __state, ref IEventData __result) => ItemSlotInput.Tag(ref __result, __state);
}

[HarmonyPatch]
internal static class ExtraItemDispatch
{
    static IEnumerable<MethodBase> TargetMethods()
    {
        yield return AccessTools.Method(typeof(PlayerControlEventHandler), nameof(PlayerControlEventHandler.OnEvent), new[] { typeof(UseItemQuickSlotRequested) });
        foreach (var type in new[] { typeof(SetItemQuickSlotRequested), typeof(UnsetItemQuickSlotRequested), typeof(ShowInteractionRequested_ItemQuickSlot) })
            yield return AccessTools.Method(typeof(InputEventHandler), nameof(InputEventHandler.OnEvent), new[] { type });
    }
    static void Prefix(Il2CppSystem.Object msg, out ItemSlotContext __state) => __state = new ItemSlotContext(ItemSlotInput.Take(msg));
    static void Finalizer(ItemSlotContext __state) => __state?.Dispose();
}

[HarmonyPatch(typeof(InteractionFactory), nameof(InteractionFactory.CreateUnsetItemQuickSlot))]
internal static class ExtraItemRemoveMenu
{
    static void Postfix(ref Interaction __result)
    {
        if (ItemSlotContext.IsExtra(ItemSlotContext.Current))
            ExtraInteractions.SetAction(__result, ItemSlotContext.Current, ItemSlotInput.Unset);
    }
}

[HarmonyPatch(typeof(InputFilter), nameof(InputFilter.InitializeInputConditions))]
internal static class ExtraItemInputGate
{
    static void Postfix(InputFilter __instance)
    {
        var keys = __instance.KeyInputFilter._inputConditionMapping;
        for (var slot = 1; slot < 3; slot++) keys[ItemSlotInput.Key(slot)] = keys[KeyInputType.UseItemQuickSlot_1];
        var ui = __instance.UIInputFilter._inputConditionMapping;
        foreach (var action in ItemSlotInput.Actions)
            if (ui.TryGetValue(action.Native, out var condition)) ui[action.Extra] = condition;
    }
}

[HarmonyPatch(typeof(InputObserverMapper), nameof(InputObserverMapper.Map), new[] { typeof(KeyInputType) })]
internal static class ExtraItemObserver
{
    static void Prefix(ref KeyInputType keyInput)
    {
        if (ItemSlotInput.IsExtra(keyInput)) keyInput = KeyInputType.UseItemQuickSlot_1;
    }
}
