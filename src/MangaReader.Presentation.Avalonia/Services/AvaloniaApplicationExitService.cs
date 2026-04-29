using Avalonia.Controls;

namespace MangaReader.Presentation.Avalonia.Services;

public sealed class AvaloniaApplicationExitService : IApplicationExitService
{
    private readonly Window owner;

    public AvaloniaApplicationExitService(Window owner)
    {
        this.owner = owner;
    }

    public void Exit()
    {
        owner.Close();
    }
}
