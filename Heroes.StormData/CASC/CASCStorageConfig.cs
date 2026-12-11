using TACTLib.Client;
using TACTLib.Protocol;

namespace Heroes.StormData.CASC;

/// <summary>
/// Describes where to open a CASC storage of Heroes of the Storm from: a local installation, or Blizzard's online servers.
/// Created by <see cref="HeroesLoader.GetCASCConfig(string)"/> or <see cref="HeroesLoader.GetOnlineCASCConfig(bool)"/>,
/// and passed to <see cref="HeroesLoader.OpenCASCStorage(CASCStorageConfig, HttpClient, IProgress{ProgressInfo}?)"/>.
/// </summary>
public sealed class CASCStorageConfig
{
    /// <summary>
    /// The default <see cref="CDNIndexDownloadParallelism"/>.
    /// </summary>
    public const int DefaultCDNIndexDownloadParallelism = 8;

    /// <summary>
    /// The default <see cref="PrefetchParallelism"/>.
    /// </summary>
    public const int DefaultPrefetchParallelism = 16;

    /// <summary>
    /// The default <see cref="CacheMaxSize"/>, 1 GiB.
    /// </summary>
    public const long DefaultCacheMaxSize = 1L << 30;

    /// <summary>
    /// The default <see cref="CacheMaxUnusedAge"/>, 30 days.
    /// </summary>
    public static readonly TimeSpan DefaultCacheMaxUnusedAge = TimeSpan.FromDays(30);

    private CASCStorageConfig(string? heroesDirectoryPath, string product, bool isOnline)
    {
        HeroesDirectoryPath = heroesDirectoryPath;
        Product = product;
        IsOnline = isOnline;
    }

    /// <summary>
    /// Gets the path to the Heroes of the Storm directory of a local installation, or <see langword="null"/> for an online storage.
    /// </summary>
    public string? HeroesDirectoryPath { get; }

    /// <summary>
    /// Gets the product to open: <see cref="HeroesLoader.ProductName"/>, or <see cref="HeroesLoader.ProductPtrName"/> for the PTR.
    /// </summary>
    /// <remarks>
    /// For an online storage, it picks the live or PTR build. For a local installation it is always <see cref="HeroesLoader.ProductName"/>,
    /// and the installation's own build is opened, live or PTR; <see cref="CASCStorage.Product"/> tells which.
    /// </remarks>
    public string Product { get; }

    /// <summary>
    /// Gets a value indicating whether the storage is opened from Blizzard's online servers. The servers of the US region are used.
    /// </summary>
    public bool IsOnline { get; }

    /// <summary>
    /// Gets a value indicating whether the settings can no longer be changed. The <see cref="CASCStorage.Config"/> of an opened storage is read-only:
    /// it is a copy of the config the storage was opened with, so changing that config afterwards does not change it, and the config can be changed and used again.
    /// </summary>
    public bool IsReadOnly { get; private init; }

    /// <summary>
    /// Gets or sets a value indicating whether a file missing from a local installation is downloaded from Blizzard's online servers.
    /// This loads the CDN indices from the installation when the storage is opened, which takes a little longer. It does nothing for an online storage.
    /// The default is <see langword="false"/>.
    /// </summary>
    /// <exception cref="InvalidOperationException">The config is read-only (<see cref="IsReadOnly"/>).</exception>
    public bool DownloadMissingLocalFiles
    {
        get;
        set
        {
            ThrowIfReadOnly();

            field = value;
        }
    }

    /// <summary>
    /// Gets or sets the directory to keep the files downloaded from Blizzard's online servers in, so they are read from there the next time,
    /// or <see langword="null"/> to not keep them. The default is <see langword="null"/>.
    /// <para>
    /// It is used for an online storage, and for a local storage with <see cref="DownloadMissingLocalFiles"/> set. A file in it is never checked again or replaced,
    /// because the files are stored under a hash of their contents. An online load of the stormmods, gamestrings, and depot cache keeps about 335 MB.
    /// </para>
    /// <para>
    /// The directory is pruned when the storage is disposed, so it does not keep growing with each new build: the files that went unused for longer than
    /// <see cref="CacheMaxUnusedAge"/> are deleted, then the least recently used files until it holds no more than <see cref="CacheMaxSize"/>.
    /// Only the files the cache wrote are deleted, so the directory can be shared with other storages and other processes.
    /// </para>
    /// </summary>
    /// <exception cref="InvalidOperationException">The config is read-only (<see cref="IsReadOnly"/>).</exception>
    public string? CacheDirectory
    {
        get;
        set
        {
            ThrowIfReadOnly();

            field = value;
        }
    }

    /// <summary>
    /// Gets or sets the most bytes the <see cref="CacheDirectory"/> may hold once the storage is disposed, or <see langword="null"/> for no limit.
    /// The least recently used files are deleted until it is under this. The default is <see cref="DefaultCacheMaxSize"/> (1 GiB).
    /// It does nothing when <see cref="CacheDirectory"/> is not set.
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is negative.</exception>
    /// <exception cref="InvalidOperationException">The config is read-only (<see cref="IsReadOnly"/>).</exception>
    public long? CacheMaxSize
    {
        get;
        set
        {
            ThrowIfReadOnly();

            if (value is not null)
                ArgumentOutOfRangeException.ThrowIfNegative(value.Value, nameof(value));

            field = value;
        }
    } = DefaultCacheMaxSize;

    /// <summary>
    /// Gets or sets how long a file in the <see cref="CacheDirectory"/> may go unused before it is deleted when the storage is disposed,
    /// or <see langword="null"/> to keep files however long they go unused. The default is <see cref="DefaultCacheMaxUnusedAge"/> (30 days).
    /// It does nothing when <see cref="CacheDirectory"/> is not set.
    /// </summary>
    /// <remarks>
    /// A file is used when it is downloaded or read from the cache. The time is only updated when it is more than an hour old.
    /// </remarks>
    /// <exception cref="ArgumentOutOfRangeException">The value is zero or negative.</exception>
    /// <exception cref="InvalidOperationException">The config is read-only (<see cref="IsReadOnly"/>).</exception>
    public TimeSpan? CacheMaxUnusedAge
    {
        get;
        set
        {
            ThrowIfReadOnly();

            if (value is not null)
                ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(value.Value, TimeSpan.Zero, nameof(value));

            field = value;
        }
    } = DefaultCacheMaxUnusedAge;

    /// <summary>
    /// Gets or sets the path of the file that TACTLib's log is written to while the storage is open, or <see langword="null"/> to not write a log.
    /// The default is <see langword="null"/>.
    /// <para>
    /// The file is created, or overwritten if it exists, when the storage is opened, and closed when the storage is disposed.
    /// Opening the storage fails if the file cannot be created. TACTLib's log is shared by everything in the process, so while two storages are open,
    /// each log file also gets the other's messages; give each storage its own file, because two storages writing to the same file overwrite each other's lines.
    /// </para>
    /// </summary>
    /// <exception cref="InvalidOperationException">The config is read-only (<see cref="IsReadOnly"/>).</exception>
    public string? LogFilePath
    {
        get;
        set
        {
            ThrowIfReadOnly();

            field = value;
        }
    }

    /// <summary>
    /// Gets or sets the levels of TACTLib's messages that are written to <see cref="LogFilePath"/>. They can be combined, such as
    /// <c>LogLevels.Warn | LogLevels.Error</c>. The default is <see cref="LogLevels.All"/>. It does nothing when <see cref="LogFilePath"/> is not set.
    /// It is read when the storage is opened.
    /// </summary>
    /// <exception cref="InvalidOperationException">The config is read-only (<see cref="IsReadOnly"/>).</exception>
    public LogLevels LogLevels
    {
        get;
        set
        {
            ThrowIfReadOnly();

            field = value;
        }
    } = LogLevels.All;

    /// <summary>
    /// Gets or sets how long a download from Blizzard's online servers can go without receiving any data before it is abandoned and the next server is tried.
    /// It restarts each time data arrives, so a slow download that keeps receiving data is not abandoned. The default is 30 seconds.
    /// <see cref="Timeout.InfiniteTimeSpan"/> turns it off.
    /// <para>
    /// It is used for an online storage, and for a local storage with <see cref="DownloadMissingLocalFiles"/> set. It covers reading the body of a download;
    /// <see cref="HttpClient.Timeout"/> of the <see cref="HttpClient"/> passed to <see cref="HeroesLoader.OpenCASCStorage(CASCStorageConfig, HttpClient, IProgress{ProgressInfo}?)"/>
    /// only covers waiting for the response headers.
    /// </para>
    /// <para>
    /// A stalled synchronous download can be abandoned up to the <see cref="SocketsHttpHandler.ResponseDrainTimeout"/> of the <see cref="HttpClient"/>'s handler later
    /// (2 seconds by default). The downloads are synchronous when the storage is opened with
    /// <see cref="HeroesLoader.OpenCASCStorage(CASCStorageConfig, HttpClient, IProgress{ProgressInfo}?)"/>, and when a file that was not prefetched is read,
    /// such as a gamestrings file or a map file, whichever method opened the storage. Opening the storage with
    /// <see cref="HeroesLoader.OpenCASCStorageAsync(CASCStorageConfig, HttpClient, IProgress{ProgressInfo}?, CancellationToken)"/> and prefetching files are asynchronous.
    /// </para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is not positive and is not <see cref="Timeout.InfiniteTimeSpan"/>, or it is more than <see cref="int.MaxValue"/> milliseconds.</exception>
    /// <exception cref="InvalidOperationException">The config is read-only (<see cref="IsReadOnly"/>).</exception>
    public TimeSpan BodyReadIdleTimeout
    {
        get;
        set
        {
            ThrowIfReadOnly();

            if (value != Timeout.InfiniteTimeSpan && (value <= TimeSpan.Zero || value.TotalMilliseconds > int.MaxValue))
                throw new ArgumentOutOfRangeException(nameof(value), value, $"The value must be positive and at most {int.MaxValue} milliseconds, or {nameof(Timeout)}.{nameof(Timeout.InfiniteTimeSpan)}.");

            field = value;
        }
    } = HttpCDNClient.DefaultBodyReadIdleTimeout;

    /// <summary>
    /// Gets or sets a value indicating whether the storage does work at the same time on more than one thread. The default is <see langword="true"/>.
    /// <para>
    /// When <see langword="false"/>, the files of the root file are looked up and the file lookup of the storage is built on one thread,
    /// the blocks of a large file are decoded on the thread that reads it, and the CDN indices and prefetched files are downloaded one at a time,
    /// whatever <see cref="CDNIndexDownloadParallelism"/> and <see cref="PrefetchParallelism"/> are set to.
    /// It is read when the storage is opened.
    /// </para>
    /// </summary>
    /// <exception cref="InvalidOperationException">The config is read-only (<see cref="IsReadOnly"/>).</exception>
    public bool EnableParallelism
    {
        get;
        set
        {
            ThrowIfReadOnly();

            field = value;
        }
    } = true;

    /// <summary>
    /// Gets or sets how many CDN indices of an online storage are downloaded at a time when the storage is opened. The default is 8.
    /// <para>
    /// It is only used for an online storage, and only when <see cref="EnableParallelism"/> is <see langword="true"/>. 1 downloads them one at a time.
    /// It is read when the storage is opened.
    /// </para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than 1.</exception>
    /// <exception cref="InvalidOperationException">The config is read-only (<see cref="IsReadOnly"/>).</exception>
    public int CDNIndexDownloadParallelism
    {
        get;
        set
        {
            ThrowIfReadOnly();
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);

            field = value;
        }
    } = DefaultCDNIndexDownloadParallelism;

    /// <summary>
    /// Gets or sets how many files of an online storage are downloaded at a time when they are prefetched, before the files of a stormmod or the depot cache are read.
    /// The default is 16.
    /// <para>
    /// It is only used for an online storage, and only when <see cref="EnableParallelism"/> is <see langword="true"/>. 1 downloads them one at a time.
    /// It is read when the storage is opened.
    /// </para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is less than 1.</exception>
    /// <exception cref="InvalidOperationException">The config is read-only (<see cref="IsReadOnly"/>).</exception>
    public int PrefetchParallelism
    {
        get;
        set
        {
            ThrowIfReadOnly();
            ArgumentOutOfRangeException.ThrowIfLessThan(value, 1);

            field = value;
        }
    } = DefaultPrefetchParallelism;

    /// <summary>
    /// Gets a value indicating whether the storage downloads files from Blizzard's online servers, and so needs an <see cref="HttpClient"/>:
    /// an online storage, or a local storage with <see cref="DownloadMissingLocalFiles"/> set.
    /// </summary>
    internal bool DownloadsFiles => IsOnline || DownloadMissingLocalFiles;

    /// <summary>
    /// Gets the number of CDN indices that are downloaded at a time, from <see cref="EnableParallelism"/> and <see cref="CDNIndexDownloadParallelism"/>.
    /// </summary>
    internal int EffectiveCDNIndexDownloadParallelism => EnableParallelism ? CDNIndexDownloadParallelism : 1;

    /// <summary>
    /// Gets the number of prefetched files that are downloaded at a time, from <see cref="EnableParallelism"/> and <see cref="PrefetchParallelism"/>.
    /// </summary>
    internal int EffectivePrefetchParallelism => EnableParallelism ? PrefetchParallelism : 1;

    internal static CASCStorageConfig ForLocal(string heroesDirectoryPath) => new(heroesDirectoryPath, HeroesLoader.ProductName, false);

    internal static CASCStorageConfig ForOnline(bool isPtr) => new(null, isPtr ? HeroesLoader.ProductPtrName : HeroesLoader.ProductName, true);

    /// <summary>
    /// Creates a read-only copy of the config, for a storage to keep, so the caller's config can still be changed.
    /// </summary>
    /// <returns>The read-only copy, or this config if it is already read-only.</returns>
    internal CASCStorageConfig AsReadOnly()
    {
        if (IsReadOnly)
            return this;

        return new CASCStorageConfig(HeroesDirectoryPath, Product, IsOnline)
        {
            DownloadMissingLocalFiles = DownloadMissingLocalFiles,
            CacheDirectory = CacheDirectory,
            CacheMaxSize = CacheMaxSize,
            CacheMaxUnusedAge = CacheMaxUnusedAge,
            LogFilePath = LogFilePath,
            LogLevels = LogLevels,
            BodyReadIdleTimeout = BodyReadIdleTimeout,
            EnableParallelism = EnableParallelism,
            CDNIndexDownloadParallelism = CDNIndexDownloadParallelism,
            PrefetchParallelism = PrefetchParallelism,

            // last, so the settings above can still be set
            IsReadOnly = true,
        };
    }

    private void ThrowIfReadOnly()
    {
        if (IsReadOnly)
            throw new InvalidOperationException("The config is read-only: it is the config of an opened storage. Change the config the storage was opened with instead.");
    }
}
