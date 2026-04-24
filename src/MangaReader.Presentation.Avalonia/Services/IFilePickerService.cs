using MangaReader.Application.Models;

namespace MangaReader.Presentation.Avalonia.Services;

public interface IFilePickerService
{
    Task<ComicSource?> PickFolderAsync(CancellationToken cancellationToken);

    Task<ComicSource?> PickCbzFileAsync(CancellationToken cancellationToken);
}
