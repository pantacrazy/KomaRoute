namespace MangaReader.Presentation.Avalonia.Services;

internal static class PlacementDebugLog
{
    public static void Write(string source, string message)
    {
#if DEBUG
        var line = $"{DateTimeOffset.Now:O} [KomaRoute Placement][{source}] {message}";
        System.Diagnostics.Debug.WriteLine(line);

        try
        {
            var localApplicationData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (string.IsNullOrWhiteSpace(localApplicationData))
            {
                localApplicationData = AppContext.BaseDirectory;
            }

            var directory = Path.Combine(localApplicationData, "MangaReader");
            Directory.CreateDirectory(directory);

            var filePath = Path.Combine(directory, "placement-debug.log");
            File.AppendAllText(filePath, line + Environment.NewLine);
        }
        catch
        {
            // Debug logging must never affect application behavior.
        }
#endif
    }
}
