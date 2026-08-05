namespace ZenDeck.Models;

public enum DeckActionType { Key, Hotkey, Open, SwitchTab, Sound, Internal }

public sealed record DeckAction(
    string Id,
    string Label,
    DeckActionType Type,
    string Payload,
    string? Sublabel = null,
    string? Color = null,
    bool RequiresConfirm = false);
