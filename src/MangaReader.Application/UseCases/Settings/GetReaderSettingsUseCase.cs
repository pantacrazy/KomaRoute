using MangaReader.Application.Abstractions;
using MangaReader.Application.Models;

namespace MangaReader.Application.UseCases.Settings;

public sealed class GetReaderSettingsUseCase
{
    private readonly IReaderSettingsStore readerSettingsStore;

    public GetReaderSettingsUseCase(IReaderSettingsStore readerSettingsStore)
    {
        this.readerSettingsStore = readerSettingsStore;
    }

    public Task<ReaderSettings> ExecuteAsync(CancellationToken cancellationToken)
    {
        return readerSettingsStore.GetAsync(cancellationToken);
    }
}
