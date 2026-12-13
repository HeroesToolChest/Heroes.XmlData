using System.Collections.Concurrent;
using System.Runtime.ExceptionServices;

namespace Heroes.StormData.CASC;

/// <summary>
/// The files of an online <see cref="CASCStorage"/> that were downloaded by a prefetch and have not been read yet, and the files whose download failed.
/// Each is kept until it is taken by a read, released by its prefetch scope, or the store is disposed. Its members can be called from more than one thread.
/// </summary>
/// <remarks>
/// A failed download is kept so that reading the file throws the download's error instead of downloading it again,
/// which would wait for the same stalled or failing servers a second time.
/// </remarks>
internal sealed class PrefetchedFiles : IDisposable
{
    // by the storage's normalized paths, case-insensitive the same as its file lookup; a path has one entry, its downloaded file or its download's error
    private readonly ConcurrentDictionary<string, Entry> _entries = new(StringComparer.OrdinalIgnoreCase);

    // held while a file is added and while _isDisposed is set, so a download that finishes while the store is disposed is either
    // added before Dispose releases the files, or not added at all
    private readonly Lock _lock = new();

    private bool _isDisposed;

    /// <summary>
    /// Gets a value indicating whether a file was prefetched, or its download failed, and it has not been taken or released.
    /// </summary>
    /// <param name="path">The normalized path of the file.</param>
    /// <returns><see langword="true"/> if the file is kept; otherwise <see langword="false"/>.</returns>
    public bool Contains(string path) => _entries.ContainsKey(path);

    /// <summary>
    /// Keeps a downloaded file until it is taken or released.
    /// </summary>
    /// <param name="path">The normalized path of the file.</param>
    /// <param name="stream">The file's contents.</param>
    /// <returns>
    /// <see langword="true"/> if it was added; <see langword="false"/> if the store is disposed or the file is already kept, in which case the caller disposes <paramref name="stream"/>.
    /// </returns>
    public bool TryAdd(string path, Stream stream)
    {
        lock (_lock)
        {
            return !_isDisposed && _entries.TryAdd(path, Entry.ForStream(stream));
        }
    }

    /// <summary>
    /// Keeps the error of a file's failed download until the file is taken or released. Nothing is kept if the store is disposed or the file is already kept.
    /// </summary>
    /// <param name="path">The normalized path of the file.</param>
    /// <param name="exception">The error the download threw.</param>
    public void AddFailure(string path, Exception exception)
    {
        lock (_lock)
        {
            if (!_isDisposed)
                _entries.TryAdd(path, Entry.ForFailure(exception));
        }
    }

    /// <summary>
    /// Takes a prefetched file, so it is not kept anymore and is read like any other file the next time.
    /// </summary>
    /// <param name="path">The normalized path of the file.</param>
    /// <param name="stream">When this method returns <see langword="true"/>, the file's contents, which the caller disposes.</param>
    /// <returns><see langword="true"/> if the file was prefetched; <see langword="false"/> if it is not kept.</returns>
    /// <exception cref="Exception">The file's download failed: the error that the download threw is thrown, with its stack trace.</exception>
    public bool TryTake(string path, [NotNullWhen(true)] out Stream? stream)
    {
        stream = null;

        if (!_entries.TryRemove(path, out Entry entry))
            return false;

        if (!entry.HasStream)
            entry.Failure.Throw();

        stream = entry.Stream;

        return true;
    }

    /// <summary>
    /// Stops keeping files that were not taken: their contents are disposed and their errors forgotten, so they are downloaded again when they are read.
    /// </summary>
    /// <param name="paths">The normalized paths of the files.</param>
    /// <remarks>
    /// It does not take the lock that adding a file takes, so it must not be called while files are still being added for <paramref name="paths"/>,
    /// or a file added after its path is released would be kept until the store is disposed. A prefetch scope is only created once all of its
    /// downloads have finished (see <see cref="CASCStorage.Prefetch(IEnumerable{string}, CancellationToken)"/>), so its paths are no longer being added when it releases them.
    /// </remarks>
    public void Release(IEnumerable<string> paths)
    {
        foreach (string path in paths)
        {
            if (_entries.TryRemove(path, out Entry entry))
                entry.Stream?.Dispose();
        }
    }

    /// <summary>
    /// Disposes the contents of the files that were not taken, and keeps nothing added afterwards. Calling it again does nothing.
    /// </summary>
    public void Dispose()
    {
        lock (_lock)
        {
            if (_isDisposed)
                return;

            _isDisposed = true;
        }

        // nothing is added anymore, so these are all of them
        foreach (string path in _entries.Keys)
        {
            if (_entries.TryRemove(path, out Entry entry))
                entry.Stream?.Dispose();
        }
    }

    // a downloaded file, or the error of its failed download; it is only made by ForStream or ForFailure, so exactly one of them is set
    private readonly struct Entry
    {
        private Entry(Stream? stream, ExceptionDispatchInfo? failure)
        {
            Stream = stream;
            Failure = failure;
        }

        public Stream? Stream { get; }

        public ExceptionDispatchInfo? Failure { get; }

        [MemberNotNullWhen(true, nameof(Stream))]
        [MemberNotNullWhen(false, nameof(Failure))]
        public bool HasStream => Stream is not null;

        public static Entry ForStream(Stream stream) => new(stream, null);

        public static Entry ForFailure(Exception exception) => new(null, ExceptionDispatchInfo.Capture(exception));
    }
}
