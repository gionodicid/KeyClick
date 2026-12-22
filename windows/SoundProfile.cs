namespace KeyClick;

internal enum SoundProfile { Clicky, Thock, Typewriter, Soft, Bubble }

internal static class SoundProfiles
{
    public static string Title(this SoundProfile profile) => profile switch
    {
        SoundProfile.Clicky => "Clicky (blue switch)",
        SoundProfile.Thock => "Thock (deep)",
        SoundProfile.Typewriter => "Typewriter",
        SoundProfile.Soft => "Soft (laptop)",
        SoundProfile.Bubble => "Bubble pop",
        _ => profile.ToString(),
    };
}
