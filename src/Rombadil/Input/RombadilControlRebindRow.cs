namespace Rombadil;

/// <summary>Represents one rebindable control row shown in the Controls screen.</summary>
/// <param name="ActionId">Target input action identifier.</param>
/// <param name="CompositeStep">Zero-based step index inside an Axis/Vector2 composite, or <c>-1</c> for digital actions.</param>
/// <param name="Category">Human-readable category heading (<c>Player 1</c>, <c>Player 2</c>, <c>Emulator</c>, <c>System</c>).</param>
/// <param name="DisplayName">Player-facing control label.</param>
public readonly record struct RombadilControlRebindRow(
    InputActionId ActionId,
    int CompositeStep,
    string Category,
    string DisplayName);
