using MangaReader.Application.Models;

namespace MangaReader.Application.Abstractions;

public interface IReaderSettingsStore
{
    Task<ReaderSettings> GetAsync(CancellationToken cancellationToken);

    Task SaveAsync(ReaderSettings settings, CancellationToken cancellationToken);
}
