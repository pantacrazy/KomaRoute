using MangaReader.Application.Abstractions;
using MangaReader.Domain.Entities;
using MangaReader.Domain.ValueObjects;

namespace MangaReader.Application.UseCases;

public sealed class SaveReadingProgressUseCase
{
    private readonly IReadingProgressStore readingProgressStore;
    private readonly TimeProvider timeProvider;

    public SaveReadingProgressUseCase(
        IReadingProgressStore readingProgressStore,
        TimeProvider? timeProvider = null)
    {
        this.readingProgressStore = readingProgressStore;
        this.timeProvider = timeProvider ?? TimeProvider.System;
    }

    public Task ExecuteAsync(
        ReadingSession session,
        CancellationToken cancellationToken)
    {
        return ExecuteAsync(session, continuousPosition: null, cancellationToken);
    }

    public Task ExecuteAsync(
        ReadingSession session,
        ContinuousReadingPosition? continuousPosition,
        CancellationToken cancellationToken)
    {
        var progress = new ReadingProgress(
            session.ComicBook.Id,
            session.CurrentPageIndex,
            timeProvider.GetUtcNow(),
            continuousPosition);

        return readingProgressStore.SaveAsync(progress, cancellationToken);
    }
}
