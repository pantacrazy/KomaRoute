using System.ComponentModel;
using System.Runtime.CompilerServices;
using Avalonia.Media.Imaging;

namespace MangaReader.Presentation.Avalonia.ViewModels;

public sealed class PageImageItem : INotifyPropertyChanged, IDisposable
{
    private const double DefaultAspectRatio = 1.45;

    private Bitmap? image;
    private double displayWidth;
    private double displayHeight;
    private double aspectRatio = DefaultAspectRatio;

    public PageImageItem(int pageNumber, double displayWidth, double displayHeight)
    {
        PageNumber = pageNumber;
        this.displayWidth = displayWidth;
        this.displayHeight = displayHeight;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public int PageNumber { get; }

    public Bitmap? Image
    {
        get => image;
        private set
        {
            if (ReferenceEquals(image, value))
            {
                return;
            }

            image = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(IsLoaded));
        }
    }

    public bool IsLoaded => Image is not null;

    public double DisplayWidth
    {
        get => displayWidth;
        set
        {
            if (Math.Abs(displayWidth - value) < 0.01)
            {
                return;
            }

            displayWidth = value;
            OnPropertyChanged();
        }
    }

    public double DisplayHeight
    {
        get => displayHeight;
        set
        {
            if (Math.Abs(displayHeight - value) < 0.01)
            {
                return;
            }

            displayHeight = value;
            OnPropertyChanged();
        }
    }

    public void SetImage(Bitmap newImage, double displayWidth, double displayHeight)
    {
        ReaderViewModel.SafeDisposeBitmap(Image);
        if (displayWidth > 0 && displayHeight > 0)
        {
            aspectRatio = displayHeight / displayWidth;
        }

        Image = newImage;
        DisplayWidth = displayWidth;
        DisplayHeight = displayHeight;
    }

    public void ClearImage(double placeholderWidth)
    {
        ReaderViewModel.SafeDisposeBitmap(Image);
        Image = null;
        DisplayWidth = placeholderWidth;
        DisplayHeight = placeholderWidth * aspectRatio;
    }

    public void Dispose()
    {
        ClearImage(displayWidth);
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
