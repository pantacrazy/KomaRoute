using MangaReader.Application.Abstractions;
using MangaReader.Application.Models;
using MangaReader.Domain.Enums;

namespace MangaReader.Application.UseCases.Settings;

public sealed class SaveReaderPreferencesUseCase
{
    private readonly IReaderSettingsStore readerSettingsStore;

    public SaveReaderPreferencesUseCase(IReaderSettingsStore readerSettingsStore)
    {
        this.readerSettingsStore = readerSettingsStore;
    }

    public async Task ExecuteAsync(
        PageFitMode pageFitMode,
        ReadingDirection readingDirection,
        CancellationToken cancellationToken)
    {
        var currentSettings = await readerSettingsStore.GetAsync(cancellationToken);
        var updatedSettings = currentSettings.WithPreferences(pageFitMode, readingDirection);

        await readerSettingsStore.SaveAsync(updatedSettings, cancellationToken);
    }

    public async Task ExecuteAsync(
        PageFitMode pageFitMode,
        ReadingDirection readingDirection,
        ReadingViewMode readingViewMode,
        int zoomPercentage,
        CancellationToken cancellationToken)
    {
        var currentSettings = await readerSettingsStore.GetAsync(cancellationToken);
        var updatedSettings = currentSettings.WithPreferences(
            pageFitMode,
            readingDirection,
            readingViewMode,
            zoomPercentage);

        await readerSettingsStore.SaveAsync(updatedSettings, cancellationToken);
    }

    public async Task ExecuteAsync(
        PageFitMode pageFitMode,
        ReadingDirection readingDirection,
        ReadingViewMode readingViewMode,
        int zoomPercentage,
        int scrollSpeedPercentage,
        CancellationToken cancellationToken)
    {
        var currentSettings = await readerSettingsStore.GetAsync(cancellationToken);
        var updatedSettings = currentSettings.WithPreferences(
            pageFitMode,
            readingDirection,
            readingViewMode,
            zoomPercentage,
            scrollSpeedPercentage);

        await readerSettingsStore.SaveAsync(updatedSettings, cancellationToken);
    }

}
