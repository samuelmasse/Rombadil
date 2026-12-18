namespace Rombadil;

/// <summary>Startup window sizing preference for <see cref="RombadilWindowLoader"/>.</summary>
/// <param name="ApplyDefaultSize">Whether to compute and apply the default NTSC-aspect window size.</param>
public record RombadilWindowOptions(bool ApplyDefaultSize);
