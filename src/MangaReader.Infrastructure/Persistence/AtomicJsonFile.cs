namespace MangaReader.Infrastructure.Persistence;

internal static class AtomicJsonFile
{
    private static readonly StringComparer FilePathComparer = OperatingSystem.IsWindows()
        ? StringComparer.OrdinalIgnoreCase
        : StringComparer.Ordinal;
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> FileGates = new(
        FilePathComparer);

    public static SemaphoreSlim GetGate(string filePath)
    {
        return FileGates.GetOrAdd(
            Path.GetFullPath(filePath),
            _ => new SemaphoreSlim(1, 1));
    }

    public static async Task WriteAsync(
        string filePath,
        Func<Stream, CancellationToken, Task> writeAsync,
        CancellationToken cancellationToken)
    {
        var directory = Path.GetDirectoryName(filePath);

        if (!string.IsNullOrWhiteSpace(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var tempFilePath = $"{filePath}.{Guid.NewGuid():N}.tmp";

        try
        {
            await using (var stream = new FileStream(
                tempFilePath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 81920,
                FileOptions.WriteThrough | FileOptions.Asynchronous))
            {
                await writeAsync(stream, cancellationToken);
                await stream.FlushAsync(cancellationToken);
            }

            await ReplaceOrMoveWithRetryAsync(tempFilePath, filePath, cancellationToken);
        }
        finally
        {
            if (File.Exists(tempFilePath))
            {
                try
                {
                    File.Delete(tempFilePath);
                }
                catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
                {
                    // Do not mask the original write/replace failure with a best-effort temp cleanup failure.
                }
            }
        }
    }

    private static async Task ReplaceOrMoveWithRetryAsync(
        string tempFilePath,
        string filePath,
        CancellationToken cancellationToken)
    {
        const int MaxAttempts = 5;

        for (var attempt = 1; attempt <= MaxAttempts; attempt++)
        {
            try
            {
                ReplaceOrMove(tempFilePath, filePath);

                return;
            }
            catch (Exception exception) when (attempt < MaxAttempts
                && exception is IOException or UnauthorizedAccessException)
            {
                await Task.Delay(TimeSpan.FromMilliseconds(25 * attempt), cancellationToken);
            }
        }
    }

    private static void ReplaceOrMove(string tempFilePath, string filePath)
    {
        if (!File.Exists(filePath))
        {
            File.Move(tempFilePath, filePath);
            return;
        }

        try
        {
            File.Replace(tempFilePath, filePath, destinationBackupFileName: null);
        }
        catch (UnauthorizedAccessException)
        {
            File.Move(tempFilePath, filePath, overwrite: true);
        }
    }
}
