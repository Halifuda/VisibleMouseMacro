using System.IO;
using VisibleMouseMacro.App.Overlay;
using VisibleMouseMacro.App.Services;
using VisibleMouseMacro.App.ViewModels;
using VisibleMouseMacro.App.Views;
using VisibleMouseMacro.Core.UseCases;
using VisibleMouseMacro.Infrastructure.Input;
using VisibleMouseMacro.Infrastructure.Playback;
using VisibleMouseMacro.Infrastructure.Storage;

namespace VisibleMouseMacro.App;

public partial class App : System.Windows.Application
{
    private MainViewModel? _mainViewModel;

    protected override async void OnStartup(System.Windows.StartupEventArgs e)
    {
        base.OnStartup(e);

        var overlayWindow = new OverlayWindow();
        overlayWindow.Show();

        var overlayService = new WpfOverlayService(overlayWindow);
        var inputHookService = new GlobalInputHookService();
        var macroRecorder = new DefaultMacroRecorder();
        var macroPlayer = new MacroPlayer();
        var hotkeyService = new GlobalHotkeyService();

        var storagePath = Path.Combine(AppContext.BaseDirectory, "Macros");

        var macroRepository = new JsonMacroRepository(storagePath);

        _mainViewModel = new MainViewModel(
            inputHookService,
            overlayService,
            macroRecorder,
            macroRepository,
            macroPlayer,
            hotkeyService);

        var window = new MainWindow
        {
            DataContext = _mainViewModel
        };

        MainWindow = window;
        window.Show();

        _mainViewModel.StartHooks();
        await _mainViewModel.InitializeAsync();
    }

    protected override async void OnExit(System.Windows.ExitEventArgs e)
    {
        if (_mainViewModel is not null)
        {
            _mainViewModel.StopHooks();
            await _mainViewModel.CleanupAsync();
            _mainViewModel.Dispose();
        }

        base.OnExit(e);
    }
}
