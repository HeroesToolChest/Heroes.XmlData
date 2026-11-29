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
    /// The default <see cref="LogFilePath"/>.
    /// </summary>
    public const string DefaultLogFilePath = "tactlib.log";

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
    /// Gets the product: <see cref="HeroesLoader.ProductName"/>, or <see cref="HeroesLoader.ProductPtrName"/> for the PTR.
    /// </summary>
    public string Product { get; }

    /// <summary>
    /// Gets a value indicating whether the storage is opened from Blizzard's online servers.
    /// </summary>
    public bool IsOnline { get; }

    /// <summary>
    /// Gets the region of Blizzard's online servers. Only <c>us</c> is used.
    /// </summary>
    public string Region { get; } = "us";

    /// <summary>
    /// Gets or sets a value indicating whether a file missing from a local installation is downloaded from Blizzard's online servers.
    /// This loads the CDN indices from the installation when the storage is opened, which takes a little longer. It does nothing for an online storage.
    /// The default is <see langword="false"/>.
    /// </summary>
    public bool DownloadMissingLocalFiles { get; set; }

    /// <summary>
    /// Gets or sets the directory to keep the files downloaded from Blizzard's online servers in, so they are read from there the next time,
    /// or <see langword="null"/> to not keep them. The default is <see langword="null"/>.
    /// <para>
    /// It is used for an online storage, and for a local storage with <see cref="DownloadMissingLocalFiles"/> set. A file in it is never checked again or replaced,
    /// because the files are stored under a hash of their contents, but nothing is removed either: the files of older builds stay until the directory is deleted.
    /// An online load of the stormmods, gamestrings, and depot cache keeps about 335 MB.
    /// </para>
    /// </summary>
    public string? CacheDirectory { get; set; }

    /// <summary>
    /// Gets or sets the path of the file that TACTLib's log is written to while the storage is open, or <see langword="null"/> to not write a log.
    /// The default is <c>tactlib.log</c>, in the current directory.
    /// <para>
    /// The file is created, or overwritten if it exists, when the storage is opened, and closed when the storage is disposed.
    /// TACTLib's log is shared by everything in the process, so while two storages are open, each log file also gets the other's messages.
    /// </para>
    /// </summary>
    public string? LogFilePath { get; set; } = DefaultLogFilePath;

    /// <summary>
    /// Gets or sets how long a download from Blizzard's online servers can go without receiving any data before it is abandoned and the next server is tried.
    /// It restarts each time data arrives, so a slow download that keeps receiving data is not abandoned. The default is 30 seconds.
    /// <see cref="Timeout.InfiniteTimeSpan"/> turns it off.
    /// <para>
    /// It is used for an online storage, and for a local storage with <see cref="DownloadMissingLocalFiles"/> set. It covers reading the body of a download;
    /// <see cref="HttpClient.Timeout"/> of the <see cref="HttpClient"/> passed to <see cref="HeroesLoader.OpenCASCStorage(CASCStorageConfig, HttpClient, IProgress{ProgressInfo}?)"/>
    /// only covers waiting for the response headers. With <see cref="HeroesLoader.OpenCASCStorage(CASCStorageConfig, HttpClient, IProgress{ProgressInfo}?)"/>
    /// a stalled download can be abandoned up to the <see cref="SocketsHttpHandler.ResponseDrainTimeout"/> of the <see cref="HttpClient"/>'s handler later
    /// (2 seconds by default).
    /// </para>
    /// </summary>
    /// <exception cref="ArgumentOutOfRangeException">The value is not positive and is not <see cref="Timeout.InfiniteTimeSpan"/>, or it is more than <see cref="int.MaxValue"/> milliseconds.</exception>
    public TimeSpan BodyReadIdleTimeout
    {
        get;
        set
        {
            if (value != Timeout.InfiniteTimeSpan && (value <= TimeSpan.Zero || value.TotalMilliseconds > int.MaxValue))
                throw new ArgumentOutOfRangeException(nameof(value), value, $"The value must be positive and at most {int.MaxValue} milliseconds, or {nameof(Timeout)}.{nameof(Timeout.InfiniteTimeSpan)}.");

            field = value;
        }
    } = HttpCDNClient.DefaultBodyReadIdleTimeout;

    internal static CASCStorageConfig ForLocal(string heroesDirectoryPath) => new(heroesDirectoryPath, HeroesLoader.ProductName, false);

    internal static CASCStorageConfig ForOnline(bool isPtr) => new(null, isPtr ? HeroesLoader.ProductPtrName : HeroesLoader.ProductName, true);
}
