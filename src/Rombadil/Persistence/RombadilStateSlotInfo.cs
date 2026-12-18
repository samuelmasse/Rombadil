namespace Rombadil;

/// <summary>Metadata describing one persisted save-state slot for the active ROM.</summary>
public readonly record struct RombadilStateSlotInfo(int Slot, bool Exists, DateTime? SavedLocalTime);
