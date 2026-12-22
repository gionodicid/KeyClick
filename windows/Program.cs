namespace KeyClick;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // One instance only, otherwise a second copy doubles every key sound.
        using var mutex = new Mutex(true, "KeyClickWindows", out bool created);
        if (!created) return;
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new TrayApp());
    }
}
