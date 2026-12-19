namespace Rombadil;

/// <summary>Shared folder navigation state for the in-app ROM Library across Home and Pause.</summary>
[Root]
public class RombadilLibraryNavState(RombadilSettings settings)
{
    private NavState s;

    public string? ActiveSourceRoot => s.ActiveSourceRoot;
    public string? CurrentLibraryPath => s.CurrentLibraryPath;
    public string? PickerPath => s.PickerPath;
    public bool HomeOnLibraryTab { get => s.HomeOnLibraryTab; set => s.HomeOnLibraryTab = value; }
    public int LibraryRevision => s.LibraryRevision;
    public int PickerRevision => s.PickerRevision;

    public void EnsureValidLibraryPath()
    {
        var folders = settings.LibraryFolders;

        if (folders.Count == 0)
        {
            if (s.ActiveSourceRoot != null || s.CurrentLibraryPath != null)
            {
                s.ActiveSourceRoot = null;
                s.CurrentLibraryPath = null;
                s.LibraryRevision++;
            }

            return;
        }

        if (s.ActiveSourceRoot != null && !ContainsFolder(folders, s.ActiveSourceRoot))
        {
            s.ActiveSourceRoot = null;
            s.CurrentLibraryPath = null;
            s.LibraryRevision++;
        }

        if (s.ActiveSourceRoot == null && folders.Count == 1)
        {
            s.ActiveSourceRoot = folders[0];
            s.CurrentLibraryPath = folders[0];
            s.LibraryRevision++;
        }
    }

    public void OpenLibrarySource(string sourceFolder)
    {
        s.ActiveSourceRoot = RombadilLibraryFs.NormalizeFolderPath(sourceFolder);
        s.CurrentLibraryPath = s.ActiveSourceRoot;
        s.LibraryRevision++;
    }

    public void OpenLibrarySubfolder(string folderPath)
    {
        s.CurrentLibraryPath = RombadilLibraryFs.NormalizeFolderPath(folderPath);
        s.LibraryRevision++;
    }

    public bool TryStepLibraryUp()
    {
        EnsureValidLibraryPath();

        if (s.CurrentLibraryPath == null)
            return false;

        if (RombadilLibraryFs.TryGetParent(s.CurrentLibraryPath, s.ActiveSourceRoot, out var parent))
        {
            s.LastExitedLibraryPath = s.CurrentLibraryPath;
            s.CurrentLibraryPath = parent;
            s.LibraryRevision++;
            return true;
        }

        if (settings.LibraryFolders.Count > 1)
        {
            s.LastExitedLibraryPath = s.ActiveSourceRoot;
            s.ActiveSourceRoot = null;
            s.CurrentLibraryPath = null;
            s.LibraryRevision++;
            return true;
        }

        return false;
    }

    public void ResetPicker()
    {
        s.PickerPath = null;
        s.LastExitedPickerPath = null;
        s.PickerRevision++;
    }

    public void OpenPickerFolder(string folderPath)
    {
        s.PickerPath = RombadilLibraryFs.NormalizeFolderPath(folderPath);
        s.PickerRevision++;
    }

    public bool TryStepPickerUp()
    {
        if (s.PickerPath == null)
            return false;

        s.LastExitedPickerPath = s.PickerPath;
        s.PickerPath = RombadilLibraryFs.TryGetParent(s.PickerPath, null, out var parent) ? parent : null;
        s.PickerRevision++;
        return true;
    }

    public string? TakeLastExitedLibraryPath()
    {
        var path = s.LastExitedLibraryPath;
        s.LastExitedLibraryPath = null;
        return path;
    }

    public string? TakeLastExitedPickerPath()
    {
        var path = s.LastExitedPickerPath;
        s.LastExitedPickerPath = null;
        return path;
    }

    private static bool ContainsFolder(IReadOnlyList<string> folders, string target)
    {
        for (int i = 0; i < folders.Count; i++)
        {
            if (string.Equals(folders[i], target, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    private struct NavState
    {
        public string? ActiveSourceRoot;
        public string? CurrentLibraryPath;
        public string? PickerPath;
        public string? LastExitedLibraryPath;
        public string? LastExitedPickerPath;
        public bool HomeOnLibraryTab;
        public int LibraryRevision;
        public int PickerRevision;
    }
}
