using Microsoft.Win32;

namespace KeyClick;

/// Persistent preferences, stored under HKCU\Software\KeyClick.
internal sealed class Settings
{
    private readonly RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Software\KeyClick");

    public bool Enabled
    {
        get => GetBool("enabled", true);
        set => key.SetValue("enabled", value ? 1 : 0);
    }

    public bool MouseSounds
    {
        get => GetBool("mouseSounds", true);
        set => key.SetValue("mouseSounds", value ? 1 : 0);
    }

    public bool LoginConfigured
    {
        get => GetBool("loginItemConfigured", false);
        set => key.SetValue("loginItemConfigured", value ? 1 : 0);
    }

    public string Profile
    {
        get => key.GetValue("profile") as string ?? "";
        set => key.SetValue("profile", value);
    }

    public int Volume
    {
        get => key.GetValue("volume") as int? ?? 60;
        set => key.SetValue("volume", value);
    }

    private bool GetBool(string name, bool fallback)
        => key.GetValue(name) is int value ? value != 0 : fallback;
}
