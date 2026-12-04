using Godot;

/// <summary>
/// The player's settings (story 026): master volume and fullscreen, saved in <c>user://settings.cfg</c>.
/// Volume goes to the master bus, so music and effects of the SoundManager follow without a change there.
/// A missing file, or a value that cannot be read, leaves the default.
/// </summary>
/// <example>
/// Call <see cref="ApplyOnce"/> from the first screen; it loads and applies the saved settings once per game start.
/// </example>
public static class GameSettings
{
    private const string SavePath = "user://settings.cfg";
    private const string AudioSection = "audio";
    private const string VolumeKey = "master_volume";
    private const string VideoSection = "video";
    private const string FullscreenKey = "fullscreen";
    private const int MasterBus = 0;

    private static bool _applied;

    /// <summary>Master volume from 0 (silent) to 1 (full).</summary>
    public static float MasterVolume { get; private set; } = 1.0f;

    /// <summary>True when the game should fill the screen.</summary>
    public static bool Fullscreen { get; private set; }

    /// <summary>Loads and applies the saved settings. Does nothing after the first call.</summary>
    public static void ApplyOnce()
    {
        if (_applied)
        {
            return;
        }

        _applied = true;
        Load();
        ApplyVolume();
        ApplyFullscreen();
    }

    /// <summary>Sets and saves the master volume, clamped to 0..1.</summary>
    public static void SetMasterVolume(float volume)
    {
        MasterVolume = Mathf.Clamp(volume, 0.0f, 1.0f);
        ApplyVolume();
        Save();
    }

    /// <summary>Switches between fullscreen and window, and saves the choice.</summary>
    public static void SetFullscreen(bool fullscreen)
    {
        Fullscreen = fullscreen;
        ApplyFullscreen();
        Save();
    }

    private static void Load()
    {
        // Without a saved choice the window stays as it was started.
        Fullscreen = IsWindowFullscreen();

        var config = new ConfigFile();
        Error error = config.Load(SavePath);
        if (error == Error.FileNotFound)
        {
            return;
        }

        if (error != Error.Ok)
        {
            GD.PushWarning($"GameSettings: '{SavePath}' ist nicht lesbar ({error}), es gelten die Standardwerte.");
            return;
        }

        Variant volume = config.GetValue(AudioSection, VolumeKey, MasterVolume);
        if (volume.VariantType is Variant.Type.Float or Variant.Type.Int && float.IsFinite(volume.AsSingle()))
        {
            MasterVolume = Mathf.Clamp(volume.AsSingle(), 0.0f, 1.0f);
        }
        else
        {
            GD.PushWarning($"GameSettings: ungültige Lautstärke in '{SavePath}'.");
        }

        Variant fullscreen = config.GetValue(VideoSection, FullscreenKey, Fullscreen);
        if (fullscreen.VariantType == Variant.Type.Bool)
        {
            Fullscreen = fullscreen.AsBool();
        }
        else
        {
            GD.PushWarning($"GameSettings: ungültiger Vollbild-Wert in '{SavePath}'.");
        }
    }

    private static void Save()
    {
        var config = new ConfigFile();
        config.SetValue(AudioSection, VolumeKey, MasterVolume);
        config.SetValue(VideoSection, FullscreenKey, Fullscreen);
        Error error = config.Save(SavePath);
        if (error != Error.Ok)
        {
            GD.PushWarning($"GameSettings: '{SavePath}' konnte nicht gespeichert werden ({error}).");
        }
    }

    private static void ApplyVolume()
    {
        // Muted at 0, because 0 has no value in decibels.
        AudioServer.SetBusMute(MasterBus, MasterVolume <= 0.0f);
        if (MasterVolume > 0.0f)
        {
            AudioServer.SetBusVolumeDb(MasterBus, Mathf.LinearToDb(MasterVolume));
        }
    }

    private static bool IsWindowFullscreen()
    {
        return DisplayServer.WindowGetMode()
            is DisplayServer.WindowMode.Fullscreen or DisplayServer.WindowMode.ExclusiveFullscreen;
    }

    private static void ApplyFullscreen()
    {
        // Only on a real change, so a maximized window stays maximized.
        if (Fullscreen != IsWindowFullscreen())
        {
            DisplayServer.WindowSetMode(Fullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
        }
    }
}
