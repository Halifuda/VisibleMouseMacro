using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using VisibleMouseMacro.App.ViewModels;

namespace VisibleMouseMacro.App.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        Deactivated += OnDeactivated;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        if (DataContext is INotifyPropertyChanged notifier)
        {
            notifier.PropertyChanged += OnViewModelPropertyChanged;
        }

        ApplyTheme(isDark: true);
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(MainViewModel.IsRecording) or nameof(MainViewModel.IsEditorMode))
        {
            UpdateKeepForegroundState();
        }
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        if (!ShouldKeepForeground())
        {
            return;
        }

        Dispatcher.BeginInvoke(() =>
        {
            if (!ShouldKeepForeground() || WindowState == WindowState.Minimized)
            {
                return;
            }

            Activate();
            var handle = new WindowInteropHelper(this).Handle;
            SetForegroundWindow(handle);
        }, DispatcherPriority.ApplicationIdle);
    }

    private void UpdateKeepForegroundState()
    {
        Topmost = ShouldKeepForeground();

        if (ShouldKeepForeground())
        {
            Activate();
        }
    }

    private bool ShouldKeepForeground()
    {
        return DataContext is MainViewModel vm && (vm.IsRecording || vm.IsEditorMode);
    }

    private void ThemeToggle_OnChecked(object sender, RoutedEventArgs e)
    {
        ApplyTheme(isDark: true);
    }

    private void ThemeToggle_OnUnchecked(object sender, RoutedEventArgs e)
    {
        ApplyTheme(isDark: false);
    }

    private void ApplyTheme(bool isDark)
    {
        if (isDark)
        {
            SetThemeColor("WindowBg", "#0B1324");
            SetThemeColor("PrimaryText", "#E8EEF9");
            SetThemeColor("MutedText", "#A8B6D3");
            SetThemeColor("PanelBg", "#15223D");
            SetThemeColor("PanelBorder", "#2A3B63");
            SetThemeColor("TopBannerBg", "#172949");
            SetThemeColor("TopBannerBorder", "#2F4A78");
            SetThemeColor("StatusBg", "#15294A");
            SetThemeColor("StatusBorder", "#2F4A78");
            SetThemeColor("TabBg", "#1A2B4A");
            SetThemeColor("TabHoverBg", "#20365C");
            SetThemeColor("TabSelectedBg", "#223B67");
            SetThemeColor("TabBorder", "#2E4674");
            SetThemeColor("TabSelectedBorder", "#3F6AAF");
            SetThemeColor("ButtonBg", "#2B5CAB");
            SetThemeColor("ButtonHoverBg", "#356CC6");
            SetThemeColor("ButtonPressedBg", "#244B8B");
            SetThemeColor("ButtonBorder", "#4F7FC9");
            SetThemeColor("InputBg", "#101C33");
            SetThemeColor("InputBorder", "#345484");
            SetThemeColor("GridBg", "#101B31");
            SetThemeColor("GridRowBg", "#111D34");
            SetThemeColor("GridAltRowBg", "#0F1A2E");
            SetThemeColor("GridHeaderBg", "#1C3157");
            SetThemeColor("SuccessBg", "#153B33");
            SetThemeColor("SuccessBorder", "#2FA47A");
            SetThemeColor("WarnBg", "#4A2D11");
            SetThemeColor("WarnBorder", "#E89542");
            SetThemeColor("WarnText", "#FFD7AD");
            if (ThemeToggle is not null)
            {
                ThemeToggle.Content = "Dark Theme";
                ThemeToggle.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#E8EEF9"));
            }
        }
        else
        {
            SetThemeColor("WindowBg", "#F2F6FC");
            SetThemeColor("PrimaryText", "#13233F");
            SetThemeColor("MutedText", "#4D6286");
            SetThemeColor("PanelBg", "#FFFFFF");
            SetThemeColor("PanelBorder", "#C7D5EB");
            SetThemeColor("TopBannerBg", "#E5EDF8");
            SetThemeColor("TopBannerBorder", "#C1D3EB");
            SetThemeColor("StatusBg", "#E7EFFA");
            SetThemeColor("StatusBorder", "#C1D3EB");
            SetThemeColor("TabBg", "#DCE8F8");
            SetThemeColor("TabHoverBg", "#CEDFF6");
            SetThemeColor("TabSelectedBg", "#C0D6F4");
            SetThemeColor("TabBorder", "#AFC4E2");
            SetThemeColor("TabSelectedBorder", "#8CAAD6");
            SetThemeColor("ButtonBg", "#2F6FCE");
            SetThemeColor("ButtonHoverBg", "#3C7DDD");
            SetThemeColor("ButtonPressedBg", "#2A61B6");
            SetThemeColor("ButtonBorder", "#4D86DE");
            SetThemeColor("InputBg", "#FFFFFF");
            SetThemeColor("InputBorder", "#9FB7DA");
            SetThemeColor("GridBg", "#FFFFFF");
            SetThemeColor("GridRowBg", "#FFFFFF");
            SetThemeColor("GridAltRowBg", "#F5F9FF");
            SetThemeColor("GridHeaderBg", "#E3EEFD");
            SetThemeColor("SuccessBg", "#DFF6EC");
            SetThemeColor("SuccessBorder", "#7ACBA9");
            SetThemeColor("WarnBg", "#FFF3E2");
            SetThemeColor("WarnBorder", "#E8B06A");
            SetThemeColor("WarnText", "#875317");
            if (ThemeToggle is not null)
            {
                ThemeToggle.Content = "Light Theme";
                ThemeToggle.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#13233F"));
            }
        }

        Background = (Brush)Resources["WindowBg"];
        Foreground = (Brush)Resources["PrimaryText"];
        ApplyTitleBarTheme(isDark);
    }

    private void SetThemeColor(string key, string colorHex)
    {
        Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(colorHex));
    }

    private void ApplyTitleBarTheme(bool isDark)
    {
        var hwnd = new WindowInteropHelper(this).Handle;
        if (hwnd == IntPtr.Zero)
        {
            return;
        }

        var useDark = isDark ? 1 : 0;
        _ = DwmSetWindowAttribute(hwnd, DwmaUseImmersiveDarkMode, ref useDark, sizeof(int));
        _ = DwmSetWindowAttribute(hwnd, DwmaUseImmersiveDarkModeBefore20H1, ref useDark, sizeof(int));
    }

    private const int DwmaUseImmersiveDarkMode = 20;
    private const int DwmaUseImmersiveDarkModeBefore20H1 = 19;

    [DllImport("user32.dll")]
    private static extern bool SetForegroundWindow(IntPtr hWnd);

    [DllImport("dwmapi.dll", PreserveSig = true)]
    private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int pvAttribute, int cbAttribute);
}
