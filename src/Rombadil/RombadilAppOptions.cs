namespace Rombadil;

/// <summary>Application startup and persistence options supplied by the desktop or dev launcher.</summary>
public record RombadilAppOptions(
    GameUserPaths UserPaths,
    bool PersistSettings,
    string? InitialRomPath,
    bool ApplyDefaultWindowSize);
