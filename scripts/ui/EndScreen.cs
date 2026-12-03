using Godot;

/// <summary>
/// The screen after a run (story 021): defeat or victory, level, week and earned credits,
/// and the way back to the main menu.
/// </summary>
public partial class EndScreen : Control
{
    /// <summary>Path to the player.</summary>
    [Export]
    public NodePath PlayerPath { get; set; } = "../../../PlayerController";

    /// <summary>Seconds after the end of the run before the screen appears.</summary>
    [Export]
    public double ShowDelay { get; set; } = 1.0;

    private RunManager _run;
    private Button _menuButton;

    /// <inheritdoc/>
    public override void _Ready()
    {
        _menuButton = GetNode<Button>("%MenuButton");
        _run = GetNode<Node>(PlayerPath).GetNode<RunManager>("RunManager");
        _run.HasEndScreen = true;
        _run.RunEnded += Open;
        _menuButton.Pressed += _run.LeaveToMenu;
        HoverFocus.Follow(_menuButton);

        Visible = false;
    }

    private async void Open(bool won, int level, int week, int credits)
    {
        GetNode<Label>("%EndTitle").Text = won ? "Bestanden!" : "Durchgefallen";
        GetNode<Label>("%EndSubtitle").Text = won
            ? "Du hast das Semester überlebt."
            : "Das Semester war stärker.";
        GetNode<Label>("%EndStats").Text = $"Level {level}\nWoche {week}\n+{credits} Credits";

        // A short moment, so a key or click from the fight does not skip the screen.
        await ToSignal(GetTree().CreateTimer(ShowDelay, processAlways: true), SceneTreeTimer.SignalName.Timeout);
        if (!IsInsideTree())
        {
            return;
        }

        Visible = true;
        _menuButton.GrabFocus();
    }
}
