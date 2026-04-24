namespace MangaReader.Infrastructure.Persistence;

public static class LocalApplicationDataPath
{
    public const string ApplicationFolderName = "MangaReader";

    public static string GetDefaultDataDirectory()
    {
        var localApplicationData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

        if (string.IsNullOrWhiteSpace(localApplicationData))
        {
            localApplicationData = AppContext.BaseDirectory;
        }

        return Path.Combine(localApplicationData, ApplicationFolderName);
    }
}
