using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.VisualTree;

using Vision.Desktop.Localization;
using Vision.Desktop.Services;
using Vision.Desktop.ViewModels;

namespace Vision.Desktop.Views;

public partial class MainWindow : Window
{
    private readonly MainViewModel _viewModel;

    public MainWindow()
    {
        InitializeComponent();

        _viewModel = new MainViewModel(new AvaloniaFilePickerService(this));
        DataContext = _viewModel;
        _viewModel.PreviewUpdated += () => PreviewImage.InvalidateVisual();

        if (_viewModel.StartMinimized)
            WindowState = WindowState.Minimized;

        ApplyLanguage();
        Loc.LanguageChanged += ApplyLanguage;

        PropertyChanged += (_, e) =>
        {
            if (e.Property == WindowStateProperty)
                UpdateMaximizedState();
        };
        Opened += (_, _) => _viewModel.Start();
        Closed += (_, _) =>
        {
            Loc.LanguageChanged -= ApplyLanguage;
            _viewModel.Dispose();
        };
        KeyDown += OnKeyDown;
        UpdateMaximizedState();
    }

    private void ApplyLanguage() => UpdateMaximizedState();

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.T && _viewModel.TeleportCommand.CanExecute(null))
        {
            _viewModel.TeleportCommand.Execute(null);
            e.Handled = true;
        }
    }

    private void UpdateMaximizedState()
    {
        bool maximized = WindowState == WindowState.Maximized;
        if (Application.Current is { } app &&
            app.TryGetResource(maximized ? "IconRestore" : "IconMaximize", app.ActualThemeVariant, out var resource) &&
            resource is Geometry geometry)
        {
            MaximizeIcon.Data = geometry;
        }
        ToolTip.SetTip(MaximizeButton, Loc.T(maximized ? "Window.Restore" : "Window.Maximize"));
    }

    private void OnMinimize(object? sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;

    private void OnMaximize(object? sender, RoutedEventArgs e) => ToggleMaximize();

    private void ToggleMaximize() =>
        WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;

    private void OnClose(object? sender, RoutedEventArgs e) => Close();

    private void OnTitleBarPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        if (e.Source is Visual visual &&
            (visual.FindAncestorOfType<Button>() is not null || visual.FindAncestorOfType<ComboBox>() is not null))
            return;

        if (e.ClickCount == 2)
        {
            ToggleMaximize();
            return;
        }

        BeginMoveDrag(e);
    }

    private void OnResizeGripPressed(object? sender, PointerPressedEventArgs e)
    {
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) return;
        if (sender is not Control { Tag: string tag }) return;
        if (Enum.TryParse<WindowEdge>(tag, out var edge))
        {
            BeginResizeDrag(edge, e);
            e.Handled = true;
        }
    }
}
