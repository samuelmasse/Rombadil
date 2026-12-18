namespace Rombadil;

/// <summary>Safe filesystem enumeration helpers for ROM library folders.</summary>
public static class RombadilLibraryFs
{
    public static bool IsRomFile(string path)
    {
        var ext = Path.GetExtension(path);
        return ext.Equals(".nes", StringComparison.OrdinalIgnoreCase)
            || ext.Equals(".zip", StringComparison.OrdinalIgnoreCase);
    }

    public static string GetFolderDisplayName(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            return string.Empty;

        string trimmed = path.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
        string name = Path.GetFileName(trimmed);
        return string.IsNullOrEmpty(name) ? path : name;
    }

    public static string NormalizeFolderPath(string path)
    {
        string full = Path.GetFullPath(path);
        string? root = Path.GetPathRoot(full);

        if (root != null && string.Equals(full, root, StringComparison.OrdinalIgnoreCase))
            return full;

        return full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
    }

    public static string FormatBreadcrumb(string? sourceRoot, string currentPath)
    {
        if (string.IsNullOrWhiteSpace(sourceRoot))
            return currentPath;

        string normRoot = NormalizeFolderPath(sourceRoot);
        string normCurrent = NormalizeFolderPath(currentPath);
        string rootName = GetFolderDisplayName(normRoot);

        if (string.Equals(normRoot, normCurrent, StringComparison.OrdinalIgnoreCase))
            return rootName;

        string relative = Path.GetRelativePath(normRoot, normCurrent);

        if (relative.StartsWith("..", StringComparison.Ordinal))
            return normCurrent;

        char[] seps = [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar];
        string[] parts = relative.Split(seps, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 0 ? rootName : $"{rootName}  ›  {string.Join("  ›  ", parts)}";
    }

    public static bool TryGetParent(string currentPath, string? stopAtRoot, out string parentPath)
    {
        string normCurrent = NormalizeFolderPath(currentPath);

        if (!string.IsNullOrWhiteSpace(stopAtRoot)
            && string.Equals(normCurrent, NormalizeFolderPath(stopAtRoot), StringComparison.OrdinalIgnoreCase))
        {
            parentPath = string.Empty;
            return false;
        }

        DirectoryInfo? parent = Directory.GetParent(normCurrent);

        if (parent == null)
        {
            parentPath = string.Empty;
            return false;
        }

        parentPath = NormalizeFolderPath(parent.FullName);
        return true;
    }

    public static int CountDirectRoms(string folder)
    {
        if (!Directory.Exists(folder))
            return 0;

        try
        {
            var count = 0;

            foreach (var file in Directory.EnumerateFiles(folder))
            {
                if (IsRomFile(file))
                    count++;
            }

            return count;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return 0;
        }
    }

    public static void ListDirectory(string folder, bool includeRoms, List<RombadilLibraryEntry> destination)
    {
        destination.Clear();

        if (!Directory.Exists(folder))
            return;

        var dirs = new List<string>();
        var files = new List<string>();

        try
        {
            foreach (var dir in Directory.EnumerateDirectories(folder))
            {
                if (!IsHiddenOrSystem(dir))
                    dirs.Add(dir);
            }

            if (includeRoms)
            {
                foreach (var file in Directory.EnumerateFiles(folder))
                {
                    if (IsRomFile(file))
                        files.Add(file);
                }
            }
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            // Keep any already-collected entries cleanly.
        }

        dirs.Sort(StringComparer.OrdinalIgnoreCase);
        files.Sort(StringComparer.OrdinalIgnoreCase);

        for (var i = 0; i < dirs.Count; i++)
        {
            var path = NormalizeFolderPath(dirs[i]);
            destination.Add(new(GetFolderDisplayName(path), path, RombadilLibraryEntryKind.Folder, "DIR"));
        }

        for (var i = 0; i < files.Count; i++)
        {
            var path = files[i];
            var isZip = Path.GetExtension(path).Equals(".zip", StringComparison.OrdinalIgnoreCase);
            var displayName = Path.GetFileNameWithoutExtension(path);
            destination.Add(new(displayName, path, RombadilLibraryEntryKind.Rom, isZip ? "ZIP" : string.Empty));
        }
    }

    public static void CollectQuickLocations(List<RombadilLibraryEntry> destination)
    {
        destination.Clear();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        void TryAdd(string label, string? rawPath)
        {
            if (string.IsNullOrWhiteSpace(rawPath) || !Directory.Exists(rawPath))
                return;

            string norm = NormalizeFolderPath(rawPath);

            if (!seen.Add(norm))
                return;

            int roms = CountDirectRoms(norm);
            string badge = roms > 0 ? FormatRomCount(roms) : "DIR";
            destination.Add(new(label, norm, RombadilLibraryEntryKind.Folder, badge));
        }

        string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);
        string user = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);

        if (!string.IsNullOrWhiteSpace(docs))
        {
            TryAdd("Documents / Roms / NES", Path.Combine(docs, "Roms", "NES"));
            TryAdd("Documents / Roms", Path.Combine(docs, "Roms"));
            TryAdd("Documents", docs);
        }

        if (!string.IsNullOrWhiteSpace(user))
        {
            TryAdd("Downloads", Path.Combine(user, "Downloads"));
            TryAdd("Desktop", Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory));
            TryAdd("Home Folder", user);
        }

        try
        {
            foreach (var drive in DriveInfo.GetDrives())
            {
                if (!drive.IsReady)
                    continue;

                string label = string.IsNullOrWhiteSpace(drive.VolumeLabel)
                    ? drive.Name
                    : $"{drive.Name}  ({drive.VolumeLabel})";
                TryAdd(label, drive.RootDirectory.FullName);
            }
        }
        catch (IOException)
        {
            // Ignore unreadable drive metadata.
        }
    }

    public static string FormatRomCount(int count) => count == 1 ? "1 ROM" : $"{count} ROMs";

    public static string OpenFileManagerLabel() =>
        OperatingSystem.IsWindows() ? "Open File Explorer" : OperatingSystem.IsMacOS() ? "Open Finder" : "Open Files";

    private static bool IsHiddenOrSystem(string path)
    {
        try
        {
            var attrs = File.GetAttributes(path);
            return (attrs & (FileAttributes.Hidden | FileAttributes.System)) != 0;
        }
        catch (Exception ex) when (ex is UnauthorizedAccessException or IOException)
        {
            return true;
        }
    }
}
