using Avalonia.Media.Imaging;

namespace MangaReader.Presentation.Avalonia.Services;

public sealed class AvaloniaPageImageLoader : IPageImageLoader
{
    public Task<Bitmap> LoadAsync(Stream stream, CancellationToken cancellationToken)
    {
        return Task.Run(() =>
        {
            cancellationToken.ThrowIfCancellationRequested();

            using var imageData = new MemoryStream();

            if (stream.CanSeek)
            {
                stream.Position = 0;
            }

            stream.CopyTo(imageData);
            imageData.Position = 0;

            return new Bitmap(imageData);
        }, cancellationToken);
    }
}
