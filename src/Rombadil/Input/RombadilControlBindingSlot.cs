namespace Rombadil;

/// <summary>Represents one individual bound key or gamepad slot on a row in the Controls screen.</summary>
/// <param name="BindingIndex">Zero-based index inside the action's bindings array.</param>
/// <param name="Label">Formatted live label shown on the binding pill.</param>
/// <param name="IsGamepad">Whether this slot originates from a gamepad button, trigger, or stick.</param>
public readonly record struct RombadilControlBindingSlot(int BindingIndex, string Label, bool IsGamepad);
