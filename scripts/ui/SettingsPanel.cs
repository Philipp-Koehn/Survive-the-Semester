using Godot;

/// <summary>
/// The settings (story 026): master volume and fullscreen, used by the main menu and the pause menu.
/// Hidden until <see cref="Open"/>; "Zurück" and Esc close it. The screen that opened it hides its own
/// buttons meanwhile and takes the focus back on <see cref="Closed"/>.
/// </summary>
public partial class SettingsPanel : Control
{
    /// <summary>Raised when the player leaves the settings through "Zurück" or Esc.</summary>
    [Signal]
    public delegate void ClosedEventHandler();

    private HSlider _volume;
    private Label _volumeValue;
    private Button _fullscreen;

    /// <inheritdoc/>
    public override void _Ready()
    {
        _volume = GetNode<HSlider>("%VolumeSlider");
        _volumeValue = GetNode<Label>("%VolumeValue");
        _fullscreen = GetNode<Button>("%FullscreenButton");
        var caption = GetNode<Label>("%VolumeCaption");
        var back = GetNode<Button>("%BackButton");

        _volume.ValueChanged += value =>
        {
            GameSettings.SetMasterVolume((float)(value / _volume.MaxValue));
            ShowVolume();
        };
        // The slider has no focus frame of its own, so its caption shows the selection.
        _volume.FocusEntered += () => caption.ThemeTypeVariation = "AccentLabel";
        _volume.FocusExited += () => caption.ThemeTypeVariation = "SmallLabel";
        _fullscreen.Pressed += () =>
        {
            GameSettings.SetFullscreen(!GameSettings.Fullscreen);
            ShowFullscreen();
        };
        back.Pressed += Close;
        HoverFocus.Follow(_fullscreen);
        HoverFocus.Follow(back);

        Visible = false;
    }

    /// <inheritdoc/>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (IsVisibleInTree() && @event.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            Close();
        }
    }

    /// <summary>Shows the current settings and focuses the volume slider.</summary>
    public void Open()
    {
        _volume.SetValueNoSignal(GameSettings.MasterVolume * _volume.MaxValue);
        ShowVolume();
        ShowFullscreen();
        Visible = true;
        _volume.GrabFocus();
    }

    /// <summary>Hides the panel and raises <see cref="Closed"/>.</summary>
    public void Close()
    {
        Visible = false;
        EmitSignal(SignalName.Closed);
    }

    private void ShowVolume() => _volumeValue.Text = $"{_volume.Value:0} %";

    private void ShowFullscreen() => _fullscreen.Text = GameSettings.Fullscreen ? "Vollbild: An" : "Vollbild: Aus";
}
