namespace Heroes.StormData.CASC;

/// <summary>
/// A file of a CASC storage.
/// </summary>
internal sealed class CASCFile
{
    public CASCFile(string fullName)
    {
        FullName = fullName;
    }

    /// <summary>
    /// Gets the name of the file, without its folders.
    /// </summary>
    public string Name => FullName[(FullName.AsSpan().LastIndexOfAny('/', '\\') + 1)..];

    /// <summary>
    /// Gets the full path of the file in the storage, with '/' as the separator.
    /// </summary>
    public string FullName { get; }
}
