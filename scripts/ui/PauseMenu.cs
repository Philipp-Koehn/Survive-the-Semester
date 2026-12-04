using Godot;

/// <summary>
/// The pause menu (story 026): Esc pauses the run and resumes it, with "Weiter", "Einstellungen" and "Hauptmenü".
/// It only opens while nothing else has paused the game, so never over the level-up choice or the end screen.
/// When one of those arrives while the menu is open, the menu steps back and leaves the pause to it.
/// </summary>
public partial class PauseMenu : Control
{
    /// <summary>Path to the player.</summary>
    [Export]
    public NodePath PlayerPath { get; set; } = "../../../PlayerController";

    private RunManager _run;
    private Control _menu;
    private Button _resumeButton;
    private Button _settingsButton;
    private SettingsPanel _settings;

    /// <inheritdoc/>
    public override void _Ready()
    {
        // The game scene can be started directly, without the main menu.
        GameSettings.ApplyOnce();

        _menu = GetNode<Control>("%PauseButtons");
        _resumeButton = GetNode<Button>("%ResumeButton");
        _settingsButton = GetNode<Button>("%PauseSettingsButton");
        _settings = GetNode<SettingsPanel>("%PauseSettings");
        var leaveButton = GetNode<Button>("%LeaveButton");

        var player = GetNode<Node>(PlayerPath);
        _run = player.GetNode<RunManager>("RunManager");
        _run.RunEnded += (_, _, _, _) => Dismiss();
        player.GetNode<UpgradeManager>("UpgradeManager").OptionsOffered += Dismiss;

        _resumeButton.Pressed += Resume;
        _settingsButton.Pressed += OpenSettings;
        _settings.Closed += CloseSettings;
        leaveButton.Pressed += _run.LeaveToMenu;
        HoverFocus.Follow(_resumeButton);
        HoverFocus.Follow(_settingsButton);
        HoverFocus.Follow(leaveButton);

        Visible = false;
    }

    /// <inheritdoc/>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!@event.IsActionPressed("ui_cancel"))
        {
            return;
        }

        if (Visible)
        {
            Resume();
        }
        else if (!GetTree().Paused)
        {
            Open();
        }
        else
        {
            return;
        }

        GetViewport().SetInputAsHandled();
    }

    /// <summary>Pauses the game and shows the menu. Does nothing while the game is already paused.</summary>
    public void Open()
    {
        if (GetTree().Paused)
        {
            return;
        }

        GetTree().Paused = true;
        _settings.Visible = false;
        _menu.Visible = true;
        Visible = true;
        _resumeButton.GrabFocus();
    }

    /// <summary>Closes the menu and lifts the pause it set. Does nothing while the menu is closed.</summary>
    public void Resume()
    {
        if (!Visible)
        {
            return;
        }

        Visible = false;
        GetTree().Paused = false;
    }

    /// <summary>Shows the settings in place of the pause buttons.</summary>
    public void OpenSettings()
    {
        _menu.Visible = false;
        _settings.Open();
    }

    private void CloseSettings()
    {
        _menu.Visible = true;
        _settingsButton.GrabFocus();
    }

    // Another owner has paused the game: hide, but keep the pause.
    private void Dismiss() => Visible = false;
}
