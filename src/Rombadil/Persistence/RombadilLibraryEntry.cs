namespace Rombadil;

/// <summary>Kind of entry listed inside the in-app ROM library or folder picker.</summary>
public enum RombadilLibraryEntryKind
{
    Parent,
    Folder,
    Rom,
}

/// <summary>One selectable row inside the in-app ROM library or source folder browser.</summary>
public readonly record struct RombadilLibraryEntry(
    string Name,
    string FullPath,
    RombadilLibraryEntryKind Kind,
    string Badge);
