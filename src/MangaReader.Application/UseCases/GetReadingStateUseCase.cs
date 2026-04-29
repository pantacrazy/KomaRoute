using MangaReader.Application.Models;
using MangaReader.Domain.Entities;

namespace MangaReader.Application.UseCases;

public sealed class GetReadingStateUseCase
{
    public ReadingState Execute(ReadingSession session) => ReadingState.FromSession(session);
}
