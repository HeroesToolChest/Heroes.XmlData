using System.Collections.Concurrent;
using TACTLib.Client;
using TACTLib.Config;
using TACTLib.Core.Product.MNDX;
using TACTLib.Protocol;
using TACTLib.Protocol.NGDP;

namespace Heroes.StormData.CASC;

/// <summary>
/// An opened CASC storage of Heroes of the Storm, local or online, from <see cref="HeroesLoader.OpenCASCStorage(CASCStorageConfig, HttpClient, IProgress{ProgressInfo}?)"/>
/// or <see cref="HeroesLoader.OpenCASCStorageAsync(CASCStorageConfig, HttpClient, IProgress{ProgressInfo}?, CancellationToken)"/>.
/// </summary>
/// <remarks>
/// <para>
/// The caller owns it: a local storage keeps its data files open until it is disposed, so dispose of it when done with the
/// <see cref="HeroesLoader"/> instances that use it. After it is disposed, reading a file from it throws an <see cref="ObjectDisposedException"/>.
/// </para>
/// <para>
/// Reading files only reads from the storage, so files can be read from more than one thread.
/// For an online storage, each file is downloaded when it is read, unless it was prefetched or is in the <see cref="CASCStorageConfig.CacheDirectory"/>.
/// </para>
/// </remarks>
public sealed class CASCStorage : IDisposable
{
    // the installation info file of a local installation, the same as TACTLib's ClientCreateArgs.InstallInfoFileName
    private const string BuildInfoFileName = ".build.info";

    private readonly ClientHandler _clientHandler;
    private readonly ProductHandler_MNDX _productHandler;

    // writes TACTLib's log to the config's LogFilePath, or null if there is no log file
    private readonly IDisposable? _log;

    // by full path with '/' separators, case-insensitive, the same lookup as CASCLib
    private readonly Dictionary<string, MNDXEntry> _entriesByPath;

    // the downloaded files that have not been read yet, by the same paths as _entriesByPath; a file is removed when it is read
    private readonly ConcurrentDictionary<string, Stream> _prefetchedFiles = new(StringComparer.OrdinalIgnoreCase);

    // the files of an online storage that are prefetched are downloaded this many at a time; read from the config when the storage is opened
    private readonly int _prefetchParallelism;

    private volatile bool _isDisposed;

    private CASCStorage(CASCStorageConfig config, ClientHandler clientHandler, IDisposable? log)
    {
        Config = config;

        _clientHandler = clientHandler;
        _log = log;
        _productHandler = clientHandler.ProductHandler as ProductHandler_MNDX ?? throw new HeroesStormDataException("The CASC storage has no Heroes of the Storm root file.");

        VersionName = clientHandler.InstallationInfo.Values.GetValueOrDefault("Version");
        Product = GetBuildProduct(clientHandler) ?? clientHandler.ProductCode ?? config.Product;

        _prefetchParallelism = config.EffectivePrefetchParallelism;

        if (config.EnableParallelism)
        {
            // both only read the entries, so they are built at the same time
            Dictionary<string, MNDXEntry>? entriesByPath = null;
            CASCFolder? root = null;

            Parallel.Invoke(
                () => entriesByPath = CreateEntriesByPath(_productHandler.Entries),
                () => root = CreateFolderTree(_productHandler.Entries));

            _entriesByPath = entriesByPath!;
            Root = root!;
        }
        else
        {
            _entriesByPath = CreateEntriesByPath(_productHandler.Entries);
            Root = CreateFolderTree(_productHandler.Entries);
        }
    }

    /// <summary>
    /// Gets the settings the storage was opened with.
    /// </summary>
    /// <remarks>
    /// It is a read-only copy (<see cref="CASCStorageConfig.IsReadOnly"/>) of the <see cref="CASCStorageConfig"/> passed in when the storage was opened,
    /// so changing that config afterwards does not change it, and that config can be changed and used to open another storage.
    /// </remarks>
    public CASCStorageConfig Config { get; }

    /// <summary>
    /// Gets the product of the build in the storage: <see cref="HeroesLoader.ProductName"/>, or <see cref="HeroesLoader.ProductPtrName"/> for the PTR.
    /// </summary>
    /// <remarks>
    /// It is read from the build, so for a local installation it tells whether the installation is the PTR, whatever <see cref="CASCStorageConfig.Product"/> is.
    /// </remarks>
    public string Product { get; }

    /// <summary>
    /// Gets the version of the Heroes of the Storm build in the storage, e.g. <c>2.57.1.98785</c>, or <see langword="null"/> if it is unknown.
    /// </summary>
    public string? VersionName { get; }

    /// <summary>
    /// Gets the number of files in the storage.
    /// </summary>
    public int FileCount => _entriesByPath.Count;

    /// <summary>
    /// Gets the root folder of the storage.
    /// </summary>
    internal CASCFolder Root { get; }

    /// <summary>
    /// Closes the data files of a local storage, and the log file. Reading a file afterwards throws an <see cref="ObjectDisposedException"/>.
    /// </summary>
    public void Dispose()
    {
        _isDisposed = true;
        _clientHandler.Dispose();

        foreach (string path in _prefetchedFiles.Keys)
        {
            if (_prefetchedFiles.TryRemove(path, out Stream? stream))
                stream.Dispose();
        }

        _log?.Dispose();
    }

    /// <summary>
    /// Gets a value indicating whether a directory exists. The path is case-insensitive, and either '/' or '\' may be used as the separator.
    /// </summary>
    /// <param name="directory">The path of the directory in the storage (e.g. <c>mods/core.stormmod</c>). <see langword="null"/> or empty is the root of the storage, which always exists.</param>
    /// <returns><see langword="true"/> if the directory exists; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ObjectDisposedException">The storage is disposed.</exception>
    public bool DirectoryExists(string? directory)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        return TryGetFolder(directory, out _);
    }

    /// <summary>
    /// Gets the paths of the files in a directory and all of its subdirectories. The directory path is case-insensitive, and either '/' or '\' may be used as the separator.
    /// </summary>
    /// <param name="directory">The path of the directory in the storage (e.g. <c>mods</c>). <see langword="null"/> or empty is the root of the storage.</param>
    /// <returns>
    /// The full paths of the files in the storage, with '/' as the separator (e.g. <c>mods/core.stormmod/base.stormdata/gamedata.xml</c>), which can be passed to
    /// <see cref="HeroesLoader.GetFile(string, string?)"/> of a <see cref="HeroesLoader"/> that reads from this storage.
    /// The files of a directory are listed before the files of its subdirectories. The order is otherwise not defined.
    /// </returns>
    /// <exception cref="ObjectDisposedException">The storage is disposed.</exception>
    /// <exception cref="DirectoryNotFoundException">The directory was not found.</exception>
    public IEnumerable<string> EnumerateFiles(string? directory = null)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        // looked up now, so a directory that is not found throws here instead of when the files are enumerated
        if (!TryGetFolder(directory, out CASCFolder? folder))
            throw new DirectoryNotFoundException($"Could not find the directory in the CASC storage: {directory}");

        return EnumerateFiles(folder);
    }

    internal static CASCStorage Open(CASCStorageConfig config, HttpClient httpClient, IProgress<ProgressInfo>? progress)
    {
        // taken first, so the storage is opened with the same settings it reports, even if the caller's config is changed while it opens
        config = config.AsReadOnly();

        IDisposable? log = OpenLog(config);

        ClientHandler clientHandler;

        try
        {
            clientHandler = new(config.HeroesDirectoryPath, CreateClientCreateArgs(config, httpClient, progress));
        }
        catch
        {
            log?.Dispose();
            throw;
        }

        return CreateOrDispose(config, clientHandler, log);
    }

    internal static async Task<CASCStorage> OpenAsync(CASCStorageConfig config, HttpClient httpClient, IProgress<ProgressInfo>? progress, CancellationToken cancellationToken)
    {
        // taken first, so the storage is opened with the same settings it reports, even if the caller's config is changed while it opens
        config = config.AsReadOnly();

        IDisposable? log = OpenLog(config);

        ClientHandler clientHandler;
        try
        {
            clientHandler = await ClientHandler.CreateAsync(config.HeroesDirectoryPath, CreateClientCreateArgs(config, httpClient, progress), cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            log?.Dispose();
            throw;
        }

        return CreateOrDispose(config, clientHandler, log);
    }

    /// <summary>
    /// Gets the version of the build that a storage would be opened with, without opening it. See <see cref="HeroesLoader.GetCASCVersion(CASCStorageConfig, HttpClient)"/>.
    /// </summary>
    /// <param name="config">Where the storage would be opened from.</param>
    /// <param name="httpClient">The <see cref="HttpClient"/> to download the version with, for an online storage.</param>
    /// <returns>The version, or <see langword="null"/> if it is not listed.</returns>
    internal static string? GetVersionName(CASCStorageConfig config, HttpClient httpClient)
    {
        if (!config.IsOnline)
            return GetLocalVersionName(config);

        return GetOnlineVersionName(CreateRibbitClient(httpClient).GetVersion(config.Product, config.Region));
    }

    /// <summary>
    /// Gets the version of the build that a storage would be opened with, without opening it. See <see cref="HeroesLoader.GetCASCVersionAsync(CASCStorageConfig, HttpClient, CancellationToken)"/>.
    /// </summary>
    /// <param name="config">Where the storage would be opened from.</param>
    /// <param name="httpClient">The <see cref="HttpClient"/> to download the version with, for an online storage.</param>
    /// <param name="cancellationToken">A token to cancel the download.</param>
    /// <returns>The version, or <see langword="null"/> if it is not listed.</returns>
    internal static async Task<string?> GetVersionNameAsync(CASCStorageConfig config, HttpClient httpClient, CancellationToken cancellationToken)
    {
        if (!config.IsOnline)
            return GetLocalVersionName(config);

        return GetOnlineVersionName(await CreateRibbitClient(httpClient).GetVersionAsync(config.Product, config.Region, cancellationToken).ConfigureAwait(false));
    }

    /// <summary>
    /// Gets a value indicating whether a file exists. The path is case-insensitive, and either '/' or '\' may be used as the separator.
    /// </summary>
    /// <param name="path">The full path of the file in the storage.</param>
    /// <returns><see langword="true"/> if the file exists; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ObjectDisposedException">The storage is disposed.</exception>
    internal bool FileExists(string path)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        return _entriesByPath.ContainsKey(NormalizePath(path));
    }

    /// <summary>
    /// Opens a file. The path is case-insensitive, and either '/' or '\' may be used as the separator.
    /// </summary>
    /// <param name="path">The full path of the file in the storage.</param>
    /// <returns>The file's contents, or <see langword="null"/> if the file does not exist or could not be read.</returns>
    /// <exception cref="ObjectDisposedException">The storage is disposed.</exception>
    internal Stream? OpenFile(string path)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        string normalizedPath = NormalizePath(path);

        // a prefetched file is only read once, then it is opened again like any other file
        if (_prefetchedFiles.TryRemove(normalizedPath, out Stream? prefetchedStream))
            return prefetchedStream;

        if (!_entriesByPath.TryGetValue(normalizedPath, out MNDXEntry? entry))
            return null;

        return _productHandler.OpenFile(entry);
    }

    /// <summary>
    /// For an online storage, downloads files at the same time, so reading them one at a time afterwards does not wait for each download.
    /// Does nothing for a local storage.
    /// </summary>
    /// <param name="paths">The full paths of the files that are about to be read. Paths that do not exist are skipped.</param>
    /// <returns>
    /// A scope to dispose when the files have been read, which releases the files that were not read; or <see langword="null"/> if nothing was downloaded.
    /// </returns>
    /// <exception cref="ObjectDisposedException">The storage is disposed.</exception>
    /// <remarks>
    /// The loading that reads the files is synchronous, so this waits for the downloads, which run on the thread pool.
    /// A file that could not be downloaded is skipped; it is downloaded again (and the error thrown) when it is read.
    /// </remarks>
    internal IDisposable? Prefetch(IEnumerable<string> paths)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        if (!Config.IsOnline)
            return null;

        List<(string Path, MNDXEntry Entry)> files = [];
        HashSet<string> addedPaths = new(StringComparer.OrdinalIgnoreCase);

        foreach (string path in paths)
        {
            string normalizedPath = NormalizePath(path);

            if (addedPaths.Add(normalizedPath) && !_prefetchedFiles.ContainsKey(normalizedPath) && _entriesByPath.TryGetValue(normalizedPath, out MNDXEntry? entry))
                files.Add((normalizedPath, entry));
        }

        if (files.Count == 0)
            return null;

        ParallelOptions parallelOptions = new()
        {
            MaxDegreeOfParallelism = _prefetchParallelism,
            TaskScheduler = TaskScheduler.Default,
        };

        Parallel.ForEachAsync(files, parallelOptions, PrefetchFileAsync).GetAwaiter().GetResult();

        return new PrefetchScope(this, files.ConvertAll(file => file.Path));
    }

    // the same .build.info file and product lookup that the storage is opened with (see TACTLib's ClientHandler)
    private static string? GetLocalVersionName(CASCStorageConfig config)
    {
        string buildInfoFilePath = Path.Combine(config.HeroesDirectoryPath!, BuildInfoFileName);

        if (!File.Exists(buildInfoFilePath))
            throw new FileNotFoundException($"Could not find the {BuildInfoFileName} file of the Heroes of the Storm installation: {buildInfoFilePath}", buildInfoFilePath);

        InstallationInfoFile installationInfoFile = new(buildInfoFilePath);

        return new InstallationInfo(installationInfoFile.Values, config.Product).Values.GetValueOrDefault("Version");
    }

    // the product the build was made for, from its build config (e.g. "herot" for a local PTR installation, whose .build.info has no product)
    private static string? GetBuildProduct(ClientHandler clientHandler) =>
        clientHandler.ConfigHandler.BuildConfig.Values.TryGetValue("build-uid", out List<string>? values) && values.Count > 0 && !string.IsNullOrWhiteSpace(values[0]) ? values[0] : null;

    // the version server's name for the version, which the storage renames to "Version"
    private static string? GetOnlineVersionName(Dictionary<string, string>? versionValues) => versionValues?.GetValueOrDefault("VersionsName");

    // the same version server that an online storage is opened from (see CreateClientCreateArgs)
    private static RibbitHttpClient CreateRibbitClient(HttpClient httpClient) => new(ClientCreateArgs.US_RIBBIT, httpClient);

    private static IEnumerable<string> EnumerateFiles(CASCFolder folder)
    {
        Stack<CASCFolder> folders = new();
        folders.Push(folder);

        while (folders.Count > 0)
        {
            CASCFolder currentFolder = folders.Pop();

            foreach (CASCFile file in currentFolder.Files.Values)
                yield return file.FullName;

            foreach (CASCFolder subfolder in currentFolder.Folders.Values)
                folders.Push(subfolder);
        }
    }

    private static IDisposable? OpenLog(CASCStorageConfig config) => string.IsNullOrWhiteSpace(config.LogFilePath) ? null : Logger.RegisterFile(config.LogFilePath);

    private static CASCStorage CreateOrDispose(CASCStorageConfig config, ClientHandler clientHandler, IDisposable? log)
    {
        try
        {
            return new CASCStorage(config, clientHandler, log);
        }
        catch
        {
            // the caller never gets the storage, so close it here
            clientHandler.Dispose();
            log?.Dispose();
            throw;
        }
    }

    private static ClientCreateArgs CreateClientCreateArgs(CASCStorageConfig config, HttpClient httpClient, IProgress<ProgressInfo>? progress)
    {
        ClientCreateArgs createArgs = new()
        {
            Product = config.Product,
            Progress = progress,
            MaxDegreeOfParallelism = config.EnableParallelism ? -1 : 1,
        };

        if (config.IsOnline)
        {
            createArgs.VersionSource = ClientCreateArgs.InstallMode.Remote;
            createArgs.UseContainer = false;
            createArgs.OnlineRegion = config.Region;
            createArgs.MaxCDNIndexLoadingParallelism = config.EffectiveCDNIndexDownloadParallelism;
        }
        else
        {
            createArgs.VersionSource = ClientCreateArgs.InstallMode.Local;
            createArgs.Online = config.DownloadMissingLocalFiles;
        }

        if (createArgs.Online)
        {
            createArgs.CustomNGDPClient = new RibbitHttpClient(ClientCreateArgs.US_RIBBIT, httpClient);

            HttpCDNClient httpCDNClient = new(httpClient)
            {
                BodyReadIdleTimeout = config.BodyReadIdleTimeout,
            };
            createArgs.CustomCDNClient = string.IsNullOrWhiteSpace(config.CacheDirectory) ? httpCDNClient : new CachingCDNClient(httpCDNClient, config.CacheDirectory);
        }

        return createArgs;
    }

    private static Dictionary<string, MNDXEntry> CreateEntriesByPath(List<MNDXEntry> entries)
    {
        Dictionary<string, MNDXEntry> entriesByPath = new(entries.Count, StringComparer.OrdinalIgnoreCase);

        foreach (MNDXEntry entry in entries)
        {
            entriesByPath.TryAdd(entry.Path, entry);
        }

        return entriesByPath;
    }

    private static CASCFolder CreateFolderTree(List<MNDXEntry> entries)
    {
        CASCFolder root = new("root");

        foreach (MNDXEntry entry in entries)
        {
            CASCFolder folder = root;
            ReadOnlySpan<char> remaining = entry.Path;
            int separatorIndex;

            // the same parts as splitting on '/' and '\'; a name is only made a string when it is added
            while ((separatorIndex = remaining.IndexOfAny('/', '\\')) >= 0)
            {
                ReadOnlySpan<char> folderName = remaining[..separatorIndex];

                if (!folder.Folders.GetAlternateLookup<ReadOnlySpan<char>>().TryGetValue(folderName, out CASCFolder? subfolder))
                {
                    subfolder = new CASCFolder(folderName.ToString());
                    folder.Folders[subfolder.Name] = subfolder;
                }

                folder = subfolder;
                remaining = remaining[(separatorIndex + 1)..];
            }

            if (remaining.IsEmpty || folder.Files.GetAlternateLookup<ReadOnlySpan<char>>().ContainsKey(remaining))
                continue;

            folder.Files[remaining.Length == entry.Path.Length ? entry.Path : remaining.ToString()] = new CASCFile(entry.Path);
        }

        return root;
    }

    // the paths in the storage only use '/'
    private static string NormalizePath(string path) => path.Contains('\\', StringComparison.Ordinal) ? path.Replace('\\', '/') : path;

    // null or empty is the root
    private bool TryGetFolder(string? directory, [NotNullWhen(true)] out CASCFolder? folder)
    {
        if (string.IsNullOrEmpty(directory))
        {
            folder = Root;
            return true;
        }

        return Root.TryGetLastDirectory(directory, out folder);
    }

    private async ValueTask PrefetchFileAsync((string Path, MNDXEntry Entry) file, CancellationToken cancellationToken)
    {
        Stream? stream;

        try
        {
            stream = await _clientHandler.OpenCKeyAsync(file.Entry.Key, cancellationToken).ConfigureAwait(false);
        }
#pragma warning disable CA1031 // Do not catch general exception types
        catch (Exception)
#pragma warning restore CA1031 // Do not catch general exception types
        {
            // read again when the file is opened, which then throws the error
            return;
        }

        if (stream is null)
            return;

        if (_isDisposed || !_prefetchedFiles.TryAdd(file.Path, stream))
            await stream.DisposeAsync().ConfigureAwait(false);
    }

    private void ReleasePrefetchedFiles(List<string> paths)
    {
        foreach (string path in paths)
        {
            if (_prefetchedFiles.TryRemove(path, out Stream? stream))
                stream.Dispose();
        }
    }

    private sealed class PrefetchScope : IDisposable
    {
        private readonly CASCStorage _cascStorage;
        private readonly List<string> _paths;
        private bool _isDisposed;

        public PrefetchScope(CASCStorage cascStorage, List<string> paths)
        {
            _cascStorage = cascStorage;
            _paths = paths;
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;
            _cascStorage.ReleasePrefetchedFiles(_paths);
        }
    }
}
