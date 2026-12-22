using System.Runtime.InteropServices;

namespace KeyClick;

/// Tray icon, menu, global hooks and hotkeys. Owns the app lifetime through ApplicationContext.
internal sealed class TrayApp : ApplicationContext
{
    // shift, ctrl, alt, caps lock, left/right win, left/right shift/ctrl/alt
    private static readonly HashSet<uint> ModifierKeys = [0x10, 0x11, 0x12, 0x14, 0x5B, 0x5C, 0xA0, 0xA1, 0xA2, 0xA3, 0xA4, 0xA5];
    // space, return, backspace, tab get the deeper "big key" sound
    private static readonly HashSet<uint> BigKeys = [0x20, 0x0D, 0x08, 0x09];

    private readonly Settings settings = new();
    private readonly SoundEngine sound = new();
    private readonly NotifyIcon tray = new();
    private readonly ContextMenuStrip menu = new();
    private readonly TrackBar volumeSlider = new();
    private readonly HotkeyWindow hotkeys;
    private readonly Native.HookProc keyboardProc;
    private readonly Native.HookProc mouseProc;
    private readonly IntPtr keyboardHook;
    private readonly IntPtr mouseHook;
    private readonly HashSet<uint> heldModifiers = [];
    private readonly Dictionary<SoundProfile, ToolStripMenuItem> profileItems = [];
    private ToolStripMenuItem soundsItem = null!, mouseItem = null!, loginItem = null!;
    private bool syncing;

    private bool enabled
    {
        get => settings.Enabled;
        set { settings.Enabled = value; UpdateIcon(); }
    }
    private bool mouseSounds
    {
        get => settings.MouseSounds;
        set => settings.MouseSounds = value;
    }
    private SoundProfile profile
    {
        get => Enum.TryParse<SoundProfile>(settings.Profile, true, out var p) ? p : SoundProfile.Clicky;
        set => settings.Profile = value.ToString().ToLowerInvariant();
    }

    public TrayApp()
    {
        sound.Volume = settings.Volume / 100f;

        volumeSlider.Minimum = 25;
        volumeSlider.Maximum = 100;
        volumeSlider.Value = Math.Clamp(settings.Volume, 25, 100);
        volumeSlider.TickStyle = TickStyle.None;
        volumeSlider.AutoSize = false;
        volumeSlider.Size = new Size(180, 30);
        volumeSlider.Location = new Point(32, 2);
        volumeSlider.ValueChanged += (_, _) =>
        {
            if (syncing) return;
            sound.Volume = volumeSlider.Value / 100f;
            settings.Volume = volumeSlider.Value;
        };
        volumeSlider.MouseUp += (_, _) => sound.Play(profile, false);

        BuildMenu();
        UpdateIcon();
        tray.Text = "KeyClick";
        tray.ContextMenuStrip = menu;
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) tray.ShowContextMenu(); };
        tray.Visible = true;

        // Start with Windows by default, once. The menu toggle can turn it off afterwards.
        if (!settings.LoginConfigured)
        {
            Startup.SetEnabled(true);
            settings.LoginConfigured = true;
        }

        hotkeys = new HotkeyWindow(OnHotkey);
        RegisterHotkey(1, Keys.K);
        RegisterHotkey(2, Keys.M);
        for (int i = 0; i < 5; i++) RegisterHotkey(3 + i, (Keys)((int)Keys.D1 + i));
        RegisterHotkey(8, Keys.Q);

        keyboardProc = KeyboardHook;
        mouseProc = MouseHook;
        IntPtr module = Native.GetModuleHandle(null);
        keyboardHook = Native.SetWindowsHookEx(Native.WH_KEYBOARD_LL, keyboardProc, module, 0);
        mouseHook = Native.SetWindowsHookEx(Native.WH_MOUSE_LL, mouseProc, module, 0);
    }

    // MARK: Keyboard and mouse

    private IntPtr KeyboardHook(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0)
        {
            int msg = (int)wParam;
            uint vk = (uint)Marshal.ReadInt32(lParam);
            if (msg == Native.WM_KEYDOWN || msg == Native.WM_SYSKEYDOWN)
            {
                if (enabled && ModifierKeys.Contains(vk))
                {
                    // sound on press, not on held repeat
                    if (heldModifiers.Add(vk)) sound.Play(profile, false);
                }
                else if (enabled) sound.Play(profile, BigKeys.Contains(vk));
            }
            else if (msg == Native.WM_KEYUP || msg == Native.WM_SYSKEYUP)
            {
                heldModifiers.Remove(vk);
            }
        }
        return Native.CallNextHookEx(keyboardHook, nCode, wParam, lParam);
    }

    private IntPtr MouseHook(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && enabled && mouseSounds)
        {
            int msg = (int)wParam;
            if (msg == Native.WM_LBUTTONDOWN || msg == Native.WM_RBUTTONDOWN
                || msg == Native.WM_MBUTTONDOWN || msg == Native.WM_XBUTTONDOWN)
            {
                sound.Play(profile, false);
            }
        }
        return Native.CallNextHookEx(mouseHook, nCode, wParam, lParam);
    }

    // MARK: Tray menu

    private void BuildMenu()
    {
        var volumePanel = new Panel { Size = new Size(224, 34) };
        volumePanel.Controls.Add(new Label
        {
            Text = "🔊",
            AutoSize = true,
            Location = new Point(6, 7),
            Font = new Font("Segoe UI Emoji", 11f),
        });
        volumePanel.Controls.Add(volumeSlider);

        soundsItem = new ToolStripMenuItem("Key sounds", null, (_, _) => ToggleEnabled())
            { ShortcutKeyDisplayString = "Ctrl+Alt+K" };
        mouseItem = new ToolStripMenuItem("Mouse & trackpad clicks", null, (_, _) => ToggleMouse())
            { ShortcutKeyDisplayString = "Ctrl+Alt+M" };
        loginItem = new ToolStripMenuItem("Start with Windows", null, (_, _) => ToggleLogin());

        menu.Items.Add(soundsItem);
        menu.Items.Add(mouseItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem("Sound") { Enabled = false });
        foreach (var p in Enum.GetValues<SoundProfile>())
        {
            var item = new ToolStripMenuItem(p.Title(), null, (_, _) => ChooseProfile(p))
                { ShortcutKeyDisplayString = $"Ctrl+Alt+{(int)p + 1}" };
            profileItems[p] = item;
            menu.Items.Add(item);
        }
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripControlHost(volumePanel) { AutoSize = false, Width = 224, Height = 34 });
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(loginItem);
        menu.Items.Add(new ToolStripMenuItem("Quit KeyClick", null, (_, _) => Quit())
            { ShortcutKeyDisplayString = "Ctrl+Alt+Q" });
        menu.Opening += (_, _) => RefreshMenu();
    }

    /// Refreshed every time the menu opens, so checkmarks and autostart state are always current.
    private void RefreshMenu()
    {
        soundsItem.Checked = enabled;
        mouseItem.Checked = mouseSounds;
        foreach (var (p, item) in profileItems) item.Checked = p == profile;
        loginItem.Checked = Startup.IsEnabled;
        syncing = true;
        volumeSlider.Value = Math.Clamp(settings.Volume, 25, 100);
        syncing = false;
    }

    private void UpdateIcon()
    {
        var old = tray.Icon;
        tray.Icon = TrayIcon.Create(enabled, SystemInformation.SmallIconSize);
        old?.Dispose();
    }

    // MARK: Hotkeys

    private void RegisterHotkey(int id, Keys key)
    {
        Native.RegisterHotKey(hotkeys.Handle, id, Native.MOD_CONTROL | Native.MOD_ALT | Native.MOD_NOREPEAT, (uint)key);
    }

    private void OnHotkey(int id)
    {
        switch (id)
        {
            case 1: ToggleEnabled(); break;
            case 2: ToggleMouse(); break;
            case >= 3 and <= 7: ChooseProfile((SoundProfile)(id - 3)); break;
            case 8: Quit(); break;
        }
    }

    // MARK: Actions

    private void ToggleEnabled() { enabled = !enabled; }

    private void ToggleMouse() { mouseSounds = !mouseSounds; }

    private void ChooseProfile(SoundProfile p)
    {
        profile = p;
        enabled = true;
        sound.Play(p, false);   // preview
    }

    private void ToggleLogin()
    {
        Startup.SetEnabled(!Startup.IsEnabled);
    }

    private void Quit()
    {
        if (keyboardHook != IntPtr.Zero) Native.UnhookWindowsHookEx(keyboardHook);
        if (mouseHook != IntPtr.Zero) Native.UnhookWindowsHookEx(mouseHook);
        tray.Visible = false;
        tray.Icon?.Dispose();
        tray.Dispose();
        hotkeys.DestroyHandle();
        ExitThread();
    }
}
