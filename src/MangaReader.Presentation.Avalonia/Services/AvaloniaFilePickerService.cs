using Avalonia.Controls;
using Avalonia.Platform.Storage;
using MangaReader.Application.Models;

namespace MangaReader.Presentation.Avalonia.Services;

public sealed class AvaloniaFilePickerService : IFilePickerService
{
    private static readonly FilePickerFileType CbzFileType = new("Comic Book ZIP")
    {
        Patterns = new[] { "*.cbz", "*.zip" }
    };

    private readonly Window owner;

    public AvaloniaFilePickerService(Window owner)
    {
        this.owner = owner;
    }

    public async Task<ComicSource?> PickFolderAsync(CancellationToken cancellationToken)
    {
        var folders = await owner.StorageProvider.OpenFolderPickerAsync(new FolderPickerOpenOptions
        {
            Title = "Abrir carpeta con imágenes",
            AllowMultiple = false
        });

        cancellationToken.ThrowIfCancellationRequested();

        var folder = folders.FirstOrDefault();
        return folder is null
            ? null
            : new ComicSource(ComicSourceKind.Folder, folder.Path.LocalPath);
    }

    public async Task<ComicSource?> PickCbzFileAsync(CancellationToken cancellationToken)
    {
        var files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Abrir CBZ",
            AllowMultiple = false,
            FileTypeFilter = new[] { CbzFileType }
        });

        cancellationToken.ThrowIfCancellationRequested();

        var file = files.FirstOrDefault();
        return file is null
            ? null
            : new ComicSource(ComicSourceKind.Cbz, file.Path.LocalPath);
    }
}
