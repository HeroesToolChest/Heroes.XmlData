namespace Heroes.StormData.CASC;

/// <summary>
/// A folder of a CASC storage, with its files and subfolders. Names are compared case-insensitively.
/// </summary>
internal sealed class CASCFolder
{
    public CASCFolder(string name)
    {
        Name = name;
    }

    /// <summary>
    /// Gets the name of the folder.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Gets the files of the folder, by file name.
    /// </summary>
    public Dictionary<string, CASCFile> Files { get; } = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Gets the subfolders of the folder, by folder name.
    /// </summary>
    public Dictionary<string, CASCFolder> Folders { get; } = new(StringComparer.OrdinalIgnoreCase);

    // not annotated, the same as the CASCLib folder these replaced: the result is null when the name is not found
#nullable disable annotations

    /// <summary>
    /// Gets a file of the folder.
    /// </summary>
    /// <param name="name">The file name.</param>
    /// <returns>The file, or <see langword="null"/> if it was not found.</returns>
    public CASCFile GetFile(string name)
    {
        Files.TryGetValue(name, out CASCFile file);
        return file;
    }

    /// <summary>
    /// Gets a subfolder of the folder.
    /// </summary>
    /// <param name="name">The folder name.</param>
    /// <returns>The folder, or <see langword="null"/> if it was not found.</returns>
    public CASCFolder GetFolder(string name)
    {
        Folders.TryGetValue(name, out CASCFolder folder);
        return folder;
    }

#nullable restore annotations
}
