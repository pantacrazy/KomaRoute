using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using MangaReader.Application.Models;
using MangaReader.Infrastructure.Persistence;
using MangaReader.Presentation.Avalonia.Services;
using MangaReader.Presentation.Avalonia.ViewModels;

namespace MangaReader.Presentation.Avalonia;

public sealed partial class MainWindow : Window
{
    private readonly Guid instanceId = Guid.NewGuid();
    private readonly MainWindowPlacementService placementService;
    private int layoutUpdatedCount;

    public MainWindow(WindowPlacement? startupPlacement)
    {
        var t0 = Program.ElapsedMs;
        Console.WriteLine($"[{t0}ms] [MainWindow {instanceId}] Constructor START, startupPlacement: {startupPlacement?.IsMaximized ?? false}, Bounds: {Bounds}");

        InitializeComponent();
        var t1 = Program.ElapsedMs;
        Console.WriteLine($"[{t1}ms] [MainWindow {instanceId}] InitializeComponent END, Width={Width}, Height={Height}, State={WindowState}");

        // Log pre-placement values
        var t2 = Program.ElapsedMs;
        Console.WriteLine($"[{t2}ms] [MainWindow {instanceId}] PRE-PLACEMENT: Width={Width}, Height={Height}, MinW={MinWidth}, MinH={MinHeight}, Pos={Position}, State={WindowState}, Startup={WindowStartupLocation}");

        var settingsStore = new JsonReaderSettingsStore();
        placementService = new MainWindowPlacementService(
            this,
            settingsStore,
            new MangaReader.Application.UseCases.Settings.SaveReaderSettingsUseCase(settingsStore));

        // Apply startup placement IMMEDIATELY after InitializeComponent
        // CRITICAL: If maximized, set WindowState BEFORE anything else to avoid visual jump
        var t3 = Program.ElapsedMs;
        Console.WriteLine($"[{t3}ms] [MainWindow {instanceId}] Applying startup placement START");

        if (startupPlacement?.IsMaximized == true)
        {
            // MAXIMIZED: Set WindowState immediately, do NOT set Width/Height/Position
            Console.WriteLine($"[{Program.ElapsedMs}ms] [MainWindow {instanceId}] Applying MAXIMIZED state EARLY");
            WindowState = WindowState.Maximized;
            Console.WriteLine($"[{Program.ElapsedMs}ms] [MainWindow {instanceId}] WindowState set to Maximized: {WindowState}");
        }
        else
        {
            // NORMAL: Apply size and position
            var width = startupPlacement?.Width ?? 1200;
            var height = startupPlacement?.Height ?? 800;
            Width = width;
            Height = height;
            Console.WriteLine($"[{Program.ElapsedMs}ms] [MainWindow {instanceId}] Applied normal size: {width}x{height}");

            if (startupPlacement?.PositionX != null && startupPlacement?.PositionY != null)
            {
                Position = new PixelPoint((int)Math.Round(startupPlacement.PositionX.Value), (int)Math.Round(startupPlacement.PositionY.Value));
                Console.WriteLine($"[{Program.ElapsedMs}ms] [MainWindow {instanceId}] Applied position: {Position}");
            }
            else
            {
                WindowStartupLocation = WindowStartupLocation.CenterScreen;
                Console.WriteLine($"[{Program.ElapsedMs}ms] [MainWindow {instanceId}] Using CenterScreen (no saved position)");
            }
        }

        var t4 = Program.ElapsedMs;
        Console.WriteLine($"[{t4}ms] [MainWindow {instanceId}] Applying startup placement END, Width={Width}, Height={Height}, Pos={Position}, State={WindowState}");

        // Log post-placement values
        var t5 = Program.ElapsedMs;
        Console.WriteLine($"[{t5}ms] [MainWindow {instanceId}] POST-PLACEMENT: Width={Width}, Height={Height}, MinW={MinWidth}, MinH={MinHeight}, Pos={Position}, State={WindowState}, Startup={WindowStartupLocation}");

        // Log DataContext assignment
        var t6 = Program.ElapsedMs;
        Console.WriteLine($"[{t6}ms] [MainWindow {instanceId}] DataContext assignment START");
        DataContext = ReaderCompositionRoot.CreateViewModel(this, settingsStore);
        var t7 = Program.ElapsedMs;
        Console.WriteLine($"[{t7}ms] [MainWindow {instanceId}] DataContext assignment END");

        // Register events
        Opened += OnOpened;
        Loaded += OnLoaded;
        AttachedToVisualTree += OnAttachedToVisualTree;
        Activated += OnActivated;
        LayoutUpdated += OnLayoutUpdated;
        PropertyChanged += OnPropertyChanged;
        Closing += OnClosing;
        Closed += OnClosed;

        var t8 = Program.ElapsedMs;
        Console.WriteLine($"[{t8}ms] [MainWindow {instanceId}] Constructor END");
    }

    private void OnOpened(object? sender, EventArgs e)
    {
        var t = Program.ElapsedMs;
        Console.WriteLine($"[{t}ms] [MainWindow {instanceId}] Opened, Width={Width}, Height={Height}, Pos={Position}, State={WindowState}");
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        var t = Program.ElapsedMs;
        Console.WriteLine($"[{t}ms] [MainWindow {instanceId}] Loaded, Width={Width}, Height={Height}, Pos={Position}, State={WindowState}");
    }

    private void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        var t = Program.ElapsedMs;
        Console.WriteLine($"[{t}ms] [MainWindow {instanceId}] AttachedToVisualTree, Width={Width}, Height={Height}, Pos={Position}, State={WindowState}");
    }

    private void OnActivated(object? sender, EventArgs e)
    {
        var t = Program.ElapsedMs;
        Console.WriteLine($"[{t}ms] [MainWindow {instanceId}] Activated, Width={Width}, Height={Height}, Pos={Position}, State={WindowState}");
    }

    private void OnLayoutUpdated(object? sender, EventArgs e)
    {
        if (layoutUpdatedCount >= 3)
        {
            return;
        }

        var t = Program.ElapsedMs;
        layoutUpdatedCount++;
        Console.WriteLine($"[{t}ms] [MainWindow {instanceId}] LayoutUpdated #{layoutUpdatedCount}, Width={Width}, Height={Height}, Pos={Position}, State={WindowState}");
    }

    private void OnPropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e)
    {
        // Log relevant window properties
        if (e.Property == WindowStateProperty
            || e.Property == WidthProperty
            || e.Property == HeightProperty)
        {
            var t = Program.ElapsedMs;
            var propName = e.Property.Name;
            var oldVal = e.OldValue?.ToString() ?? "null";
            var newVal = e.NewValue?.ToString() ?? "null";
            Console.WriteLine($"[{t}ms] [MainWindow {instanceId}] PropertyChanged {propName}: {oldVal} -> {newVal}");
        }
    }

    private void OnClosing(object? sender, WindowClosingEventArgs e)
    {
        var t = Program.ElapsedMs;
        Console.WriteLine($"[{t}ms] [MainWindow {instanceId}] Closing");
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        var t = Program.ElapsedMs;
        Console.WriteLine($"[{t}ms] [MainWindow {instanceId}] Closed");
    }

    private void InitializeComponent()
    {
        AvaloniaXamlLoader.Load(this);
    }
}