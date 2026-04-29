using Avalonia.Media.Imaging;

namespace MangaReader.Presentation.Avalonia.Services;

public interface IPageImageLoader
{
    Task<Bitmap> LoadAsync(Stream stream, CancellationToken cancellationToken);
}
