using MangaReader.Application.Abstractions;
using MangaReader.Application.Models;

namespace MangaReader.Application.UseCases.Settings;

public sealed class RecordOpenedComicUseCase
{
    private readonly IReaderSettingsStore readerSettingsStore;
    private readonly TimeProvider timeProvider;

    public RecordOpenedComicUseCase(
        IReaderSettingsStore readerSettingsStore,
        TimeProvider? timeProvider = null)
    {
        this.readerSettingsStore = readerSettingsStore;
        this.timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task ExecuteAsync(
        ComicSource source,
        string displayName,
        CancellationToken cancellationToken)
    {
        var currentSettings = await readerSettingsStore.GetAsync(cancellationToken);
        var updatedSettings = currentSettings.WithLastOpenedSource(
            source,
            displayName,
            timeProvider.GetUtcNow());

        await readerSettingsStore.SaveAsync(updatedSettings, cancellationToken);
    }
}
