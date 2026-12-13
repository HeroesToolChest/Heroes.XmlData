using TACTLib.Client;
using TACTLib.Config;
using TACTLib.Core;
using TACTLib.Core.Key;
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
/// <para>
/// The downloads use the <see cref="HttpClient"/> that the storage was opened with, so keep it until the storage is disposed. Once it is disposed,
/// a file that has to be downloaded can no longer be read, and the error does not say why, because every server's download fails the same way.
/// </para>
/// </remarks>
public sealed class CASCStorage : IDisposable
{
    // the installation info file of a local installation, the same as TACTLib's ClientCreateArgs.InstallInfoFileName
    private const string BuildInfoFileName = ".build.info";

    // the region of Blizzard's online servers, and its version server, which lists the region's builds and CDN servers; they are used together, so they must match
    private const string OnlineRegion = "us";
    private const string RibbitHost = ClientCreateArgs.US_RIBBIT;

    private readonly ClientHandler _clientHandler;
    private readonly ProductHandler_MNDX _productHandler;

    // writes TACTLib's log to the config's LogFilePath, or null if there is no log file
    private readonly IDisposable? _log;

    // keeps the downloaded files in the config's CacheDirectory, or null if there is none or the storage downloads nothing; pruned when the storage is disposed
    private readonly CachingCDNClient? _cachingCDNClient;

    // by full path with '/' separators, case-insensitive, the same lookup as CASCLib
    private readonly Dictionary<string, MNDXEntry> _entriesByPath;

    // the prefetched files that have not been read yet, and the ones whose download failed, by the same paths as _entriesByPath; a file is removed when it is read
    private readonly PrefetchedFiles _prefetchedFiles = new();

    // held while _isDisposed is set, so the storage is only closed once
    private readonly Lock _disposeLock = new();

    private volatile bool _isDisposed;

    private CASCStorage(CASCStorageConfig config, ClientHandler clientHandler, CachingCDNClient? cachingCDNClient, IDisposable? log)
    {
        Config = config;

        _clientHandler = clientHandler;
        _cachingCDNClient = cachingCDNClient;
        _log = log;
        _productHandler = clientHandler.ProductHandler as ProductHandler_MNDX ?? throw new HeroesStormDataException("The CASC storage has no Heroes of the Storm root file.");

        VersionName = clientHandler.InstallationInfo.Values.GetValueOrDefault("Version");
        Product = GetBuildProduct(clientHandler) ?? config.Product;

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
    /// Closes the data files of a local storage, prunes the <see cref="CASCStorageConfig.CacheDirectory"/> (see <see cref="CASCStorageConfig.CacheMaxSize"/>
    /// and <see cref="CASCStorageConfig.CacheMaxUnusedAge"/>), and closes the log file. Reading a file afterwards throws an <see cref="ObjectDisposedException"/>.
    /// Calling it again does nothing.
    /// </summary>
    public void Dispose()
    {
        lock (_disposeLock)
        {
            if (_isDisposed)
                return;

            _isDisposed = true;
        }

        _clientHandler.Dispose();

        // a prefetch still downloading no longer adds its files
        _prefetchedFiles.Dispose();

        // last of the files, so every file the storage read was marked as used, and before the log is closed, so the log says what was deleted
        PruneCache(_cachingCDNClient);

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

    /// <summary>
    /// Gets the size of a file without reading it. The path is case-insensitive, and either '/' or '\' may be used as the separator.
    /// </summary>
    /// <param name="path">The full path of the file in the storage (e.g. <c>mods/core.stormmod/base.stormdata/gamedata.xml</c>).</param>
    /// <param name="size">When this method returns <see langword="true"/>, the size of the file's contents in bytes, as it is once read; otherwise 0.</param>
    /// <returns><see langword="true"/> if the file exists and its size is known; otherwise <see langword="false"/>.</returns>
    /// <exception cref="ObjectDisposedException">The storage is disposed.</exception>
    /// <remarks>
    /// The size is read from the storage's encoding table, which is loaded when the storage is opened, so an online storage downloads nothing.
    /// </remarks>
    public bool TryGetFileSize(string path, out long size)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        return TryGetFileSize(_entriesByPath, _clientHandler.EncodingHandler, path, out size);
    }

    /// <summary>
    /// Opens a file without blocking a thread while it is downloaded. The path is case-insensitive, and either '/' or '\' may be used as the separator.
    /// </summary>
    /// <param name="path">The full path of the file in the storage (e.g. <c>mods/core.stormmod/base.stormdata/gamedata.xml</c>), such as one from <see cref="EnumerateFiles(string?)"/>.</param>
    /// <param name="cancellationToken">A token to cancel the download.</param>
    /// <returns>The file's contents. The caller owns the stream and must dispose of it.</returns>
    /// <exception cref="ArgumentNullException"><paramref name="path"/> is <see langword="null"/>.</exception>
    /// <exception cref="ObjectDisposedException">The storage is disposed.</exception>
    /// <exception cref="FileNotFoundException">The file does not exist in the storage, or it could not be read (e.g. its content key is not in the encoding table).</exception>
    /// <exception cref="OperationCanceledException"><paramref name="cancellationToken"/> was canceled.</exception>
    /// <exception cref="Exception">
    /// The file could not be downloaded. If its download already failed when it was prefetched (see <see cref="Prefetch(IEnumerable{string}, CancellationToken)"/>),
    /// that download's error is thrown, and the file is not downloaded again.
    /// </exception>
    /// <remarks>
    /// <para>
    /// For an online storage, the file is downloaded asynchronously, unless it was prefetched or is in the <see cref="CASCStorageConfig.CacheDirectory"/>,
    /// so many files can be downloaded at the same time without a thread waiting on each one.
    /// </para>
    /// <para>
    /// It reads the same contents as <see cref="HeroesLoader.GetFile(string, string?)"/> of a <see cref="HeroesLoader"/> that reads from this storage.
    /// </para>
    /// </remarks>
    public Task<Stream> OpenFileAsync(string path, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(path);
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        return OpenFileCoreAsync(_entriesByPath, _prefetchedFiles, _clientHandler.OpenCKeyAsync, path, cancellationToken);
    }

    internal static CASCStorage Open(CASCStorageConfig config, HttpClient? httpClient, IProgress<ProgressInfo>? progress)
    {
        // taken first, so the storage is opened with the same settings it reports, even if the caller's config is changed while it opens
        config = config.AsReadOnly();

        IDisposable? log = OpenLog(config);

        ClientCreateArgs createArgs;
        ClientHandler clientHandler;

        try
        {
            createArgs = CreateClientCreateArgs(config, httpClient, progress);
            clientHandler = new(config.HeroesDirectoryPath, createArgs);
        }
        catch
        {
            log?.Dispose();
            throw;
        }

        return CreateOrDispose(config, clientHandler, createArgs.CustomCDNClient as CachingCDNClient, log);
    }

    internal static async Task<CASCStorage> OpenAsync(CASCStorageConfig config, HttpClient? httpClient, IProgress<ProgressInfo>? progress, CancellationToken cancellationToken)
    {
        // taken first, so the storage is opened with the same settings it reports, even if the caller's config is changed while it opens
        config = config.AsReadOnly();

        IDisposable? log = OpenLog(config);

        ClientCreateArgs createArgs;
        ClientHandler clientHandler;
        try
        {
            createArgs = CreateClientCreateArgs(config, httpClient, progress);
            clientHandler = await ClientHandler.CreateAsync(config.HeroesDirectoryPath, createArgs, cancellationToken).ConfigureAwait(false);
        }
        catch
        {
            log?.Dispose();
            throw;
        }

        return CreateOrDispose(config, clientHandler, createArgs.CustomCDNClient as CachingCDNClient, log);
    }

    /// <summary>
    /// Gets the version of the build that a storage would be opened with, without opening it. See <see cref="HeroesLoader.GetCASCVersion(CASCStorageConfig, HttpClient)"/>.
    /// </summary>
    /// <param name="config">Where the storage would be opened from.</param>
    /// <param name="httpClient">The <see cref="HttpClient"/> to download the version with. It is required for an online storage, and not used for a local one.</param>
    /// <returns>The version, or <see langword="null"/> if it is not listed.</returns>
    internal static string? GetVersionName(CASCStorageConfig config, HttpClient? httpClient)
    {
        if (!config.IsOnline)
            return GetLocalVersionName(config);

        ArgumentNullException.ThrowIfNull(httpClient);

        return GetOnlineVersionName(CreateRibbitClient(httpClient).GetVersion(config.Product, OnlineRegion));
    }

    /// <summary>
    /// Gets the version of the build that a storage would be opened with, without opening it. See <see cref="HeroesLoader.GetCASCVersionAsync(CASCStorageConfig, HttpClient, CancellationToken)"/>.
    /// </summary>
    /// <param name="config">Where the storage would be opened from.</param>
    /// <param name="httpClient">The <see cref="HttpClient"/> to download the version with. It is required for an online storage, and not used for a local one.</param>
    /// <param name="cancellationToken">A token to cancel the download.</param>
    /// <returns>The version, or <see langword="null"/> if it is not listed.</returns>
    internal static async Task<string?> GetVersionNameAsync(CASCStorageConfig config, HttpClient? httpClient, CancellationToken cancellationToken)
    {
        if (!config.IsOnline)
            return GetLocalVersionName(config);

        ArgumentNullException.ThrowIfNull(httpClient);

        return GetOnlineVersionName(await CreateRibbitClient(httpClient).GetVersionAsync(config.Product, OnlineRegion, cancellationToken).ConfigureAwait(false));
    }

    // by the normalized path (see NormalizePath), the same paths as the files of CreateFolderTree; the first of two paths that differ only by case is kept
    internal static Dictionary<string, MNDXEntry> CreateEntriesByPath(List<MNDXEntry> entries)
    {
        Dictionary<string, MNDXEntry> entriesByPath = new(entries.Count, StringComparer.OrdinalIgnoreCase);

        foreach (MNDXEntry entry in entries)
        {
            string path = NormalizePath(entry.Path);

            if (path.Length > 0)
                entriesByPath.TryAdd(path, entry);
        }

        return entriesByPath;
    }

    // the files are listed by their normalized paths (see NormalizePath), so each file's FullName is a path of CreateEntriesByPath; the first of two paths that differ only by case is kept
    internal static CASCFolder CreateFolderTree(List<MNDXEntry> entries)
    {
        CASCFolder root = new("root");

        // the root file lists the files of a folder one after another, so most entries are in the folder of the entry before them,
        // which is then used without looking up each of its folders again from the root
        string previousPath = string.Empty;
        int previousDirectoryLength = -1;
        CASCFolder previousFolder = root;

        foreach (MNDXEntry entry in entries)
        {
            string path = NormalizePath(entry.Path);

            if (path.Length == 0)
                continue;

            // a normalized path only has '/' between non-empty names
            int directoryLength = path.AsSpan().LastIndexOf('/');

            CASCFolder folder;
            ReadOnlySpan<char> fileName;

            // compared case-insensitively, the same as the folder names, so the folder found would be the same one
            if (directoryLength >= 0 && directoryLength == previousDirectoryLength &&
                path.AsSpan(0, directoryLength).Equals(previousPath.AsSpan(0, directoryLength), StringComparison.OrdinalIgnoreCase))
            {
                folder = previousFolder;
                fileName = path.AsSpan(directoryLength + 1);
            }
            else
            {
                folder = GetOrAddFolders(root, path, out fileName);
            }

            previousPath = path;
            previousDirectoryLength = directoryLength;
            previousFolder = folder;

            if (folder.Files.GetAlternateLookup<ReadOnlySpan<char>>().ContainsKey(fileName))
                continue;

            folder.Files[fileName.Length == path.Length ? path : fileName.ToString()] = new CASCFile(path);
        }

        return root;
    }

    // a file of entriesByPath (see CreateEntriesByPath), opened by its content key with openCKeyAsync; a prefetched file, or its download's error, is taken first, the same as OpenFile
    internal static async Task<Stream> OpenFileCoreAsync(
        Dictionary<string, MNDXEntry> entriesByPath,
        PrefetchedFiles prefetchedFiles,
        Func<FullKey, CancellationToken, Task<Stream?>> openCKeyAsync,
        string path,
        CancellationToken cancellationToken)
    {
        string normalizedPath = NormalizePath(path);

        // only taken once, then the file is opened again like any other file
        if (prefetchedFiles.TryTake(normalizedPath, out Stream? prefetchedStream))
            return prefetchedStream;

        if (!entriesByPath.TryGetValue(normalizedPath, out MNDXEntry? entry))
            throw new FileNotFoundException($"Could not find the file in the CASC storage: {path}", path);

        Stream? stream = await openCKeyAsync(entry.Key, cancellationToken).ConfigureAwait(false);

        return stream ?? throw new FileNotFoundException($"Could not read the file from the CASC storage: {path}", path);
    }

    // the size of a file of entriesByPath (see CreateEntriesByPath), from its content key's entry in the encoding table
    internal static bool TryGetFileSize(Dictionary<string, MNDXEntry> entriesByPath, EncodingHandler? encodingHandler, string path, out long size)
    {
        size = 0;

        if (encodingHandler is null || !entriesByPath.TryGetValue(NormalizePath(path), out MNDXEntry? entry))
            return false;

        if (!encodingHandler.TryGetContentSize(entry.Key, out uint contentSize))
            return false;

        size = contentSize;

        return true;
    }

    // a path as the storage keeps it: '/' as the separator, with no empty names (no leading, trailing or doubled separators).
    // The lookups and the paths of the root file are both normalized, so a path is found the same way whichever separators it was written with.
    // The paths of the root file are already normalized, so they are returned as they are.
    internal static string NormalizePath(string path)
    {
        if (!path.Contains('\\', StringComparison.Ordinal) && !path.StartsWith('/') && !path.EndsWith('/') && !path.Contains("//", StringComparison.Ordinal))
            return path;

        return string.Join('/', path.Split(['/', '\\'], StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>
    /// Gets the client a storage downloads its files with.
    /// </summary>
    /// <param name="config">The settings of the storage.</param>
    /// <param name="httpCDNClient">The client that downloads the files.</param>
    /// <returns>
    /// A <see cref="CachingCDNClient"/> around <paramref name="httpCDNClient"/> that keeps the files in the config's <see cref="CASCStorageConfig.CacheDirectory"/>,
    /// with the config's limits, or <paramref name="httpCDNClient"/> itself if there is no cache directory.
    /// </returns>
    internal static ICDNClient CreateCDNClient(CASCStorageConfig config, ICDNClient httpCDNClient)
    {
        if (string.IsNullOrWhiteSpace(config.CacheDirectory))
            return httpCDNClient;

        return new CachingCDNClient(httpCDNClient, config.CacheDirectory)
        {
            MaxCacheSize = config.CacheMaxSize,
            MaxUnusedAge = config.CacheMaxUnusedAge,
        };
    }

    /// <summary>
    /// Prunes the cache of a storage without throwing, since it is done when the storage is disposed: a cache that can't be pruned is left as it is.
    /// </summary>
    /// <param name="cachingCDNClient">The client that keeps the storage's files, or <see langword="null"/> if the storage has no cache.</param>
    /// <returns>What was deleted and what is left, or <see langword="null"/> if there is no cache or it could not be pruned.</returns>
    internal static CDNCachePruneResult? PruneCache(CachingCDNClient? cachingCDNClient)
    {
        if (cachingCDNClient is null)
            return null;

        try
        {
            return cachingCDNClient.Prune();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Logger.Warn("CDN", $"Could not prune the cache in {cachingCDNClient.CacheDirectory}: {e.Message}");
            return null;
        }
    }

    // the downloads of Prefetch: the files of entriesByPath (see CreateEntriesByPath) are opened by their content keys with openCKeyAsync, maxDegreeOfParallelism at a time,
    // and kept in prefetchedFiles. A path that is already kept there is skipped.
    internal static IDisposable? PrefetchCore(
        Dictionary<string, MNDXEntry> entriesByPath,
        PrefetchedFiles prefetchedFiles,
        Func<FullKey, CancellationToken, Task<Stream?>> openCKeyAsync,
        IEnumerable<string> paths,
        int maxDegreeOfParallelism,
        CancellationToken cancellationToken)
    {
        List<(string Path, MNDXEntry Entry)> files = [];
        HashSet<string> addedPaths = new(StringComparer.OrdinalIgnoreCase);

        foreach (string path in paths)
        {
            string normalizedPath = NormalizePath(path);

            if (addedPaths.Add(normalizedPath) && !prefetchedFiles.Contains(normalizedPath) && entriesByPath.TryGetValue(normalizedPath, out MNDXEntry? entry))
                files.Add((normalizedPath, entry));
        }

        if (files.Count == 0)
            return null;

        ParallelOptions parallelOptions = new()
        {
            MaxDegreeOfParallelism = maxDegreeOfParallelism,
            TaskScheduler = TaskScheduler.Default,
            CancellationToken = cancellationToken,
        };

        List<string> prefetchedPaths = files.ConvertAll(file => file.Path);

        try
        {
            Parallel.ForEachAsync(files, parallelOptions, (file, token) => PrefetchFileAsync(prefetchedFiles, openCKeyAsync, file, token)).GetAwaiter().GetResult();
        }
        catch
        {
            // the caller gets no scope to release them, so the files downloaded before the cancel are released here.
            // ForEachAsync only ends once all of its downloads have, so none are added after this
            prefetchedFiles.Release(prefetchedPaths);
            throw;
        }

        return new PrefetchScope(prefetchedFiles, prefetchedPaths);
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
    /// <exception cref="Exception">
    /// The file could not be downloaded. If its download already failed when it was prefetched (see <see cref="Prefetch(IEnumerable{string}, CancellationToken)"/>),
    /// that download's error is thrown, and the file is not downloaded again.
    /// </exception>
    internal Stream? OpenFile(string path)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        string normalizedPath = NormalizePath(path);

        // a prefetched file, or its download's error, is only taken once, then it is opened again like any other file
        if (_prefetchedFiles.TryTake(normalizedPath, out Stream? prefetchedStream))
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
    /// <param name="cancellationToken">A token to cancel the downloads, including the ones in progress.</param>
    /// <returns>
    /// A scope to dispose when the files have been read, which releases the files that were not read; or <see langword="null"/> if nothing was downloaded.
    /// </returns>
    /// <exception cref="ObjectDisposedException">The storage is disposed.</exception>
    /// <exception cref="OperationCanceledException">
    /// <paramref name="cancellationToken"/> was canceled. The files that were downloaded before the cancel are released, so none are kept.
    /// </exception>
    /// <remarks>
    /// <para>
    /// The loading that reads the files is synchronous, so this waits for the downloads, which run on the thread pool.
    /// </para>
    /// <para>
    /// A file that could not be downloaded does not stop the others. Its error is kept instead: reading the file before the scope is disposed throws that error,
    /// without downloading the file again and waiting for the same servers a second time. After the scope is disposed, reading it downloads it again.
    /// </para>
    /// </remarks>
    internal IDisposable? Prefetch(IEnumerable<string> paths, CancellationToken cancellationToken = default)
    {
        ObjectDisposedException.ThrowIf(_isDisposed, this);

        if (!Config.IsOnline)
            return null;

        // the config is a read-only copy, so this is what the storage was opened with
        return PrefetchCore(_entriesByPath, _prefetchedFiles, _clientHandler.OpenCKeyAsync, paths, Config.EffectivePrefetchParallelism, cancellationToken);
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

    // the version server that GetVersionName asks and that an online storage is opened from (see CreateClientCreateArgs)
    private static RibbitHttpClient CreateRibbitClient(HttpClient httpClient) => new(RibbitHost, httpClient);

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

    private static IDisposable? OpenLog(CASCStorageConfig config) => string.IsNullOrWhiteSpace(config.LogFilePath) ? null : Logger.RegisterFile(config.LogFilePath, levels: config.LogLevels);

    private static CASCStorage CreateOrDispose(CASCStorageConfig config, ClientHandler clientHandler, CachingCDNClient? cachingCDNClient, IDisposable? log)
    {
        try
        {
            return new CASCStorage(config, clientHandler, cachingCDNClient, log);
        }
        catch
        {
            // the caller never gets the storage, so close it here
            clientHandler.Dispose();
            log?.Dispose();
            throw;
        }
    }

    // httpClient is only used, and required, when the storage downloads files (see CASCStorageConfig.DownloadsFiles)
    private static ClientCreateArgs CreateClientCreateArgs(CASCStorageConfig config, HttpClient? httpClient, IProgress<ProgressInfo>? progress)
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
            createArgs.OnlineRegion = OnlineRegion;
            createArgs.MaxCDNIndexLoadingParallelism = config.EffectiveCDNIndexDownloadParallelism;
        }
        else
        {
            createArgs.VersionSource = ClientCreateArgs.InstallMode.Local;
            createArgs.Online = config.DownloadMissingLocalFiles;
        }

        if (createArgs.Online)
        {
            // checked against the read-only copy too, in case the caller's config was changed after HeroesLoader checked it
            ArgumentNullException.ThrowIfNull(httpClient);

            createArgs.CustomNGDPClient = CreateRibbitClient(httpClient);

            HttpCDNClient httpCDNClient = new(httpClient)
            {
                BodyReadIdleTimeout = config.BodyReadIdleTimeout,
            };
            createArgs.CustomCDNClient = CreateCDNClient(config, httpCDNClient);
        }

        return createArgs;
    }

    // the folder of a normalized path's file, adding the folders that do not exist yet; a name is only made a string when its folder is added
    private static CASCFolder GetOrAddFolders(CASCFolder root, string path, out ReadOnlySpan<char> fileName)
    {
        CASCFolder folder = root;
        ReadOnlySpan<char> remaining = path;
        int separatorIndex;

        while ((separatorIndex = remaining.IndexOf('/')) >= 0)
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

        fileName = remaining;

        return folder;
    }

    private static async ValueTask PrefetchFileAsync(
        PrefetchedFiles prefetchedFiles,
        Func<FullKey, CancellationToken, Task<Stream?>> openCKeyAsync,
        (string Path, MNDXEntry Entry) file,
        CancellationToken cancellationToken)
    {
        Stream? stream;

        // a cancel is not kept as a failed download (see the catch's filter): it is thrown, which stops the prefetch
        try
        {
            stream = await openCKeyAsync(file.Entry.Key, cancellationToken).ConfigureAwait(false);
        }
#pragma warning disable CA1031 // Do not catch general exception types
        catch (Exception exception) when (exception is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
#pragma warning restore CA1031 // Do not catch general exception types
        {
            // kept, so reading the file throws it instead of downloading the file again and waiting for the same servers a second time
            prefetchedFiles.AddFailure(file.Path, exception);
            return;
        }

        if (stream is null)
            return;

        // not added if the storage is disposed, or the file was already prefetched
        if (!prefetchedFiles.TryAdd(file.Path, stream))
            await stream.DisposeAsync().ConfigureAwait(false);
    }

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

    private sealed class PrefetchScope : IDisposable
    {
        private readonly PrefetchedFiles _prefetchedFiles;
        private readonly List<string> _paths;
        private bool _isDisposed;

        public PrefetchScope(PrefetchedFiles prefetchedFiles, List<string> paths)
        {
            _prefetchedFiles = prefetchedFiles;
            _paths = paths;
        }

        public void Dispose()
        {
            if (_isDisposed)
                return;

            _isDisposed = true;
            _prefetchedFiles.Release(_paths);
        }
    }
}
