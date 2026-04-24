using Avalonia.Controls;
using MangaReader.Application.UseCases;
using MangaReader.Application.UseCases.Settings;
using MangaReader.Infrastructure.ComicSources;
using MangaReader.Infrastructure.PageContent;
using MangaReader.Infrastructure.Persistence;
using MangaReader.Presentation.Avalonia.ViewModels;

namespace MangaReader.Presentation.Avalonia.Services;

public static class ReaderCompositionRoot
{
    public static ReaderViewModel CreateViewModel(
        Window owner,
        JsonReaderSettingsStore? settingsStore = null)
    {
        var sourceReader = new CompositeComicSourceReader();
        var pageContentProvider = new ComicPageContentProvider();
        var progressStore = new JsonReadingProgressStore();
        settingsStore ??= new JsonReaderSettingsStore();

        return new ReaderViewModel(
            new AvaloniaFilePickerService(owner),
            new AvaloniaFullscreenService(owner),
            new AvaloniaApplicationExitService(owner),
            new AvaloniaPageImageLoader(),
            new OpenComicUseCase(sourceReader, progressStore),
            new NavigatePageUseCase(),
            new GetCurrentPageContentUseCase(pageContentProvider),
            new SaveReadingProgressUseCase(progressStore),
            new GetReadingProgressUseCase(progressStore),
            new GetReaderSettingsUseCase(settingsStore),
            new RecordOpenedComicUseCase(settingsStore),
            new SaveReaderPreferencesUseCase(settingsStore));
    }
}
