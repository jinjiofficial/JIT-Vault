namespace JitVault.Desktop;

public partial class App : Application
{
    private Shell? window;
    public App() => InitializeComponent();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        window = new Shell();
        window.Activate();
    }
}
