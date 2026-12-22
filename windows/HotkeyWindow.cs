namespace KeyClick;

/// Hidden window that receives WM_HOTKEY for the app's global shortcuts.
internal sealed class HotkeyWindow : NativeWindow
{
    private readonly Action<int> pressed;

    public HotkeyWindow(Action<int> pressed)
    {
        this.pressed = pressed;
        CreateHandle(new CreateParams());
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == Native.WM_HOTKEY) pressed((int)m.WParam);
        base.WndProc(ref m);
    }
}
