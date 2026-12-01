namespace Heroes.StormData.CASC.Tests;

[TestClass]
public sealed class PrefetchedFilesTests
{
    private const string FilePath = "mods/core.stormmod/base.stormdata/gamedata.xml";

    [TestMethod]
    public void TryTake_AddedFile_ReturnsStreamOnce()
    {
        // arrange
        using PrefetchedFiles prefetchedFiles = new();
        using MemoryStream stream = new([1, 2, 3]);
        prefetchedFiles.TryAdd(FilePath, stream).Should().BeTrue();

        // act
        bool taken = prefetchedFiles.TryTake(FilePath, out Stream? result);
        bool takenAgain = prefetchedFiles.TryTake(FilePath, out Stream? resultAgain);

        // assert
        taken.Should().BeTrue();
        result.Should().BeSameAs(stream);
        takenAgain.Should().BeFalse();
        resultAgain.Should().BeNull();
        prefetchedFiles.Contains(FilePath).Should().BeFalse();
    }

    [TestMethod]
    public void TryTake_DifferentCase_ReturnsStream()
    {
        // arrange
        using PrefetchedFiles prefetchedFiles = new();
        using MemoryStream stream = new();
        prefetchedFiles.TryAdd(FilePath, stream);

        // act
        bool taken = prefetchedFiles.TryTake(FilePath.ToUpperInvariant(), out Stream? result);

        // assert
        taken.Should().BeTrue();
        result.Should().BeSameAs(stream);
    }

    [TestMethod]
    public void TryTake_NothingKept_ReturnsFalse()
    {
        // arrange
        using PrefetchedFiles prefetchedFiles = new();

        // act
        bool taken = prefetchedFiles.TryTake(FilePath, out Stream? result);

        // assert
        taken.Should().BeFalse();
        result.Should().BeNull();
    }

    [TestMethod]
    public void TryTake_FailedDownload_ThrowsTheDownloadsExceptionOnce()
    {
        // arrange
        using PrefetchedFiles prefetchedFiles = new();
        InvalidOperationException exception = CreateThrownException("failed to fetch loose cdn file");
        prefetchedFiles.AddFailure(FilePath, exception);

        // act
        Action act = () => prefetchedFiles.TryTake(FilePath, out _);

        // assert
        prefetchedFiles.Contains(FilePath).Should().BeTrue();
        act.Should().Throw<InvalidOperationException>().Which.Should().BeSameAs(exception);
        prefetchedFiles.Contains(FilePath).Should().BeFalse();
        prefetchedFiles.TryTake(FilePath, out Stream? result).Should().BeFalse();
        result.Should().BeNull();
    }

    [TestMethod]
    public void TryTake_FailedDownload_KeepsTheDownloadsStackTrace()
    {
        // arrange
        using PrefetchedFiles prefetchedFiles = new();
        InvalidOperationException exception = CreateThrownException("failed to fetch loose cdn file");
        prefetchedFiles.AddFailure(FilePath, exception);

        // act
        Action act = () => prefetchedFiles.TryTake(FilePath, out _);

        // assert
        act.Should().Throw<InvalidOperationException>().Which.StackTrace.Should().Contain(nameof(CreateThrownException));
    }

    [TestMethod]
    public void TryAdd_SamePathTwice_SecondIsNotAdded()
    {
        // arrange
        using PrefetchedFiles prefetchedFiles = new();
        using MemoryStream first = new();
        using MemoryStream second = new();

        // act
        bool firstAdded = prefetchedFiles.TryAdd(FilePath, first);
        bool secondAdded = prefetchedFiles.TryAdd(FilePath.ToUpperInvariant(), second);

        // assert
        firstAdded.Should().BeTrue();
        secondAdded.Should().BeFalse();
        prefetchedFiles.TryTake(FilePath, out Stream? result).Should().BeTrue();
        result.Should().BeSameAs(first);
    }

    [TestMethod]
    public void TryAdd_AfterFailure_IsNotAddedAndFailureIsKept()
    {
        // arrange
        using PrefetchedFiles prefetchedFiles = new();
        InvalidOperationException exception = CreateThrownException("failed");
        prefetchedFiles.AddFailure(FilePath, exception);
        using MemoryStream stream = new();

        // act
        bool added = prefetchedFiles.TryAdd(FilePath, stream);

        // assert
        added.Should().BeFalse();
        Action act = () => prefetchedFiles.TryTake(FilePath, out _);
        act.Should().Throw<InvalidOperationException>();
    }

    [TestMethod]
    public void AddFailure_AfterStream_StreamIsKept()
    {
        // arrange
        using PrefetchedFiles prefetchedFiles = new();
        using MemoryStream stream = new();
        prefetchedFiles.TryAdd(FilePath, stream);

        // act
        prefetchedFiles.AddFailure(FilePath, CreateThrownException("failed"));

        // assert
        prefetchedFiles.TryTake(FilePath, out Stream? result).Should().BeTrue();
        result.Should().BeSameAs(stream);
    }

    [TestMethod]
    public void Release_StreamsAndFailures_DisposesStreamsAndForgetsFailures()
    {
        // arrange
        using PrefetchedFiles prefetchedFiles = new();
        const string failedPath = "mods/core.stormmod/base.stormdata/failed.xml";
        const string otherPath = "mods/core.stormmod/base.stormdata/other.xml";
        MemoryStream stream = new();
        using MemoryStream otherStream = new();
        prefetchedFiles.TryAdd(FilePath, stream);
        prefetchedFiles.TryAdd(otherPath, otherStream);
        prefetchedFiles.AddFailure(failedPath, CreateThrownException("failed"));

        // act
        prefetchedFiles.Release([FilePath, failedPath]);

        // assert
        stream.CanRead.Should().BeFalse("a released stream is disposed");
        prefetchedFiles.Contains(FilePath).Should().BeFalse();
        prefetchedFiles.Contains(failedPath).Should().BeFalse();
        prefetchedFiles.TryTake(failedPath, out _).Should().BeFalse("a released failure is not thrown, so the file is downloaded again");
        prefetchedFiles.TryTake(otherPath, out Stream? result).Should().BeTrue();
        result.Should().BeSameAs(otherStream);
    }

    [TestMethod]
    public void Release_TakenStream_IsNotDisposed()
    {
        // arrange
        using PrefetchedFiles prefetchedFiles = new();
        using MemoryStream stream = new();
        prefetchedFiles.TryAdd(FilePath, stream);
        prefetchedFiles.TryTake(FilePath, out _);

        // act
        prefetchedFiles.Release([FilePath]);

        // assert
        stream.CanRead.Should().BeTrue();
    }

    [TestMethod]
    public void Dispose_KeptStreamsAndFailures_DisposesStreamsAndForgetsFailures()
    {
        // arrange
        PrefetchedFiles prefetchedFiles = new();
        const string failedPath = "mods/core.stormmod/base.stormdata/failed.xml";
        MemoryStream stream = new();
        prefetchedFiles.TryAdd(FilePath, stream);
        prefetchedFiles.AddFailure(failedPath, CreateThrownException("failed"));

        // act
        prefetchedFiles.Dispose();

        // assert
        stream.CanRead.Should().BeFalse();
        prefetchedFiles.Contains(FilePath).Should().BeFalse();
        prefetchedFiles.Contains(failedPath).Should().BeFalse();
    }

    [TestMethod]
    public void TryAddAndAddFailure_AfterDispose_NothingIsKept()
    {
        // arrange
        PrefetchedFiles prefetchedFiles = new();
        prefetchedFiles.Dispose();
        using MemoryStream stream = new();

        // act
        bool added = prefetchedFiles.TryAdd(FilePath, stream);
        prefetchedFiles.AddFailure("mods/failed.xml", CreateThrownException("failed"));

        // assert
        added.Should().BeFalse("the caller disposes a stream that was not added");
        stream.CanRead.Should().BeTrue();
        prefetchedFiles.Contains(FilePath).Should().BeFalse();
        prefetchedFiles.Contains("mods/failed.xml").Should().BeFalse();
    }

    [TestMethod]
    public void Dispose_CalledTwice_DoesNotThrow()
    {
        // arrange
        PrefetchedFiles prefetchedFiles = new();
        prefetchedFiles.Dispose();

        // act
        Action act = prefetchedFiles.Dispose;

        // assert
        act.Should().NotThrow();
    }

    [TestMethod]
    public void TryAdd_WhileDisposing_EveryStreamIsDisposedOrNotAdded()
    {
        // runs the adds and the dispose at the same time many times; every stream must end up either disposed by Dispose,
        // or not added (and so left for the caller to dispose), never added and left open
        for (int run = 0; run < 200; run++)
        {
            // arrange
            PrefetchedFiles prefetchedFiles = new();
            MemoryStream[] streams = [.. Enumerable.Range(0, 64).Select(_ => new MemoryStream())];
            bool[] added = new bool[streams.Length];
            using Barrier barrier = new(2);

            // act
            Task adds = Task.Run(() =>
            {
                barrier.SignalAndWait();
                for (int i = 0; i < streams.Length; i++)
                    added[i] = prefetchedFiles.TryAdd($"mods/file{i}.xml", streams[i]);
            });

            Task dispose = Task.Run(() =>
            {
                barrier.SignalAndWait();
                prefetchedFiles.Dispose();
            });

            Task.WaitAll(adds, dispose);

            // assert
            for (int i = 0; i < streams.Length; i++)
            {
                if (added[i])
                    streams[i].CanRead.Should().BeFalse($"stream {i} was added, so Dispose disposes it (run {run})");
                else
                    streams[i].Dispose();
            }
        }
    }

    [TestMethod]
    public void TryTake_WhileDisposing_EveryStreamIsTakenOrDisposedNotBoth()
    {
        // runs the takes and the dispose at the same time many times; every stream must end up either taken (and left open for the reader),
        // or disposed by Dispose, never both and never neither
        for (int run = 0; run < 200; run++)
        {
            // arrange
            PrefetchedFiles prefetchedFiles = new();
            MemoryStream[] streams = [.. Enumerable.Range(0, 64).Select(_ => new MemoryStream())];

            for (int i = 0; i < streams.Length; i++)
                prefetchedFiles.TryAdd($"mods/file{i}.xml", streams[i]).Should().BeTrue();

            Stream?[] taken = new Stream?[streams.Length];
            using Barrier barrier = new(2);

            // act
            Task takes = Task.Run(() =>
            {
                barrier.SignalAndWait();
                for (int i = 0; i < streams.Length; i++)
                {
                    if (prefetchedFiles.TryTake($"mods/file{i}.xml", out Stream? stream))
                        taken[i] = stream;
                }
            });

            Task dispose = Task.Run(() =>
            {
                barrier.SignalAndWait();
                prefetchedFiles.Dispose();
            });

            Task.WaitAll(takes, dispose);

            // assert
            for (int i = 0; i < streams.Length; i++)
            {
                if (taken[i] is not null)
                {
                    taken[i].Should().BeSameAs(streams[i]);
                    streams[i].CanRead.Should().BeTrue($"stream {i} was taken, so it is the reader's and Dispose must not dispose it (run {run})");
                    streams[i].Dispose();
                }
                else
                {
                    streams[i].CanRead.Should().BeFalse($"stream {i} was not taken, so Dispose disposes it (run {run})");
                }
            }
        }
    }

    // an exception that was thrown, so it has a stack trace
    private static InvalidOperationException CreateThrownException(string message)
    {
        try
        {
            throw new InvalidOperationException(message);
        }
        catch (InvalidOperationException exception)
        {
            return exception;
        }
    }
}
