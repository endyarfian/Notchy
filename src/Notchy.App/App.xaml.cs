using Microsoft.UI.Xaml;

namespace Notchy.App;

public partial class App : Application
{
    private Window? _window;

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = new MainWindow();
        _window.Activate();

        if (_window is MainWindow notchWindow)
        {
            notchWindow.ConfigureNotchWindow();
        }
    }
}
