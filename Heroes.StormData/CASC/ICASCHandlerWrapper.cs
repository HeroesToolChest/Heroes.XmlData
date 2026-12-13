namespace Heroes.StormData.CASC;

internal interface ICASCHandlerWrapper
{
    bool FileExists(string file);

    Stream? OpenFile(string name);

    /// <summary>
    /// Downloads files of an online storage at the same time, before they are read one at a time. Does nothing for a local storage.
    /// </summary>
    /// <param name="files">The full paths of the files that are about to be read.</param>
    /// <param name="cancellationToken">A token to cancel the downloads, including the ones in progress.</param>
    /// <returns>A scope to dispose when the files have been read, or <see langword="null"/> if nothing was downloaded.</returns>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    IDisposable? PrefetchFiles(IEnumerable<string> files, CancellationToken cancellationToken = default);
}
