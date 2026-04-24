using MangaReader.Application.Abstractions;
using MangaReader.Application.Models;

namespace MangaReader.Application.UseCases.Settings;

public sealed class SaveWindowPlacementUseCase
{
    private readonly IReaderSettingsStore readerSettingsStore;

    public SaveWindowPlacementUseCase(IReaderSettingsStore readerSettingsStore)
    {
        this.readerSettingsStore = readerSettingsStore;
    }

    public async Task ExecuteAsync(
        WindowPlacement windowPlacement,
        CancellationToken cancellationToken)
    {
        var currentSettings = await readerSettingsStore.GetAsync(cancellationToken);
        await readerSettingsStore.SaveAsync(
            currentSettings.WithWindowPlacement(windowPlacement),
            cancellationToken);
    }
}
