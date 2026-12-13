namespace Heroes.StormData.CASC;

internal sealed class CASCHandlerWrapper : ICASCHandlerWrapper
{
    private readonly CASCStorage _cascStorage;

    public CASCHandlerWrapper(CASCStorage cascStorage)
    {
        _cascStorage = cascStorage;
    }

    public bool FileExists(string file) => _cascStorage.FileExists(file);

    public Stream? OpenFile(string name) => _cascStorage.OpenFile(name);

    public IDisposable? PrefetchFiles(IEnumerable<string> files, CancellationToken cancellationToken = default) => _cascStorage.Prefetch(files, cancellationToken);
}
