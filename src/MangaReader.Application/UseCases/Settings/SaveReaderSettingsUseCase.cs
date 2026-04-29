using MangaReader.Application.Abstractions;
using MangaReader.Application.Models;

namespace MangaReader.Application.UseCases.Settings;

public sealed class SaveReaderSettingsUseCase
{
    private readonly IReaderSettingsStore readerSettingsStore;

    public SaveReaderSettingsUseCase(IReaderSettingsStore readerSettingsStore)
    {
        this.readerSettingsStore = readerSettingsStore;
    }

    public Task ExecuteAsync(WindowPlacement placement, CancellationToken cancellationToken)
    {
        return readerSettingsStore.SaveWindowPlacementAsync(placement, cancellationToken);
    }
}