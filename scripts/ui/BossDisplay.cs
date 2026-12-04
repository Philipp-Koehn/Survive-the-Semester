using Godot;

/// <summary>
/// The announcements below the top row of the HUD (story 026): boss health bar, warning before a boss
/// and the name of a new location. It only listens to the <see cref="WaveManager"/> and the boss
/// (docs/gegner-ki.md) and stays empty without a WaveManager.
/// </summary>
public partial class BossDisplay : VBoxContainer
{
    /// <summary>Path to the WaveManager.</summary>
    [Export]
    public NodePath WavesPath { get; set; } = "../../../WaveManager";

    /// <summary>Seconds the name of a new location stays on screen. Paused time does not count.</summary>
    [Export]
    public double LocationShowTime { get; set; } = 3.0;

    /// <summary>Width of a phase mark on the boss bar, in pixels.</summary>
    [Export]
    public float PhaseMarkWidth { get; set; } = 4.0f;

    /// <summary>How far a phase mark reaches above and below the boss bar, in pixels.</summary>
    [Export]
    public float PhaseMarkOverhang { get; set; } = 5.0f;

    /// <summary>Colour of the phase marks.</summary>
    [Export]
    public Color PhaseMarkColor { get; set; } = new(0.957f, 0.918f, 0.835f);

    private Control _bossPanel;
    private Label _bossName;
    private Label _bossValue;
    private ProgressBar _bossBar;
    private Control _phaseMarks;
    private Control _warningPanel;
    private Label _warningLabel;
    private Label _locationLabel;

    private Boss _boss;
    private int _bossStartMax;
    private string _warningName;
    private double _warningLeft;
    private double _locationLeft;

    /// <inheritdoc/>
    public override void _Ready()
    {
        _bossPanel = GetNode<Control>("%BossPanel");
        _bossName = GetNode<Label>("%BossName");
        _bossValue = GetNode<Label>("%BossValue");
        _bossBar = GetNode<ProgressBar>("%BossBar");
        _phaseMarks = GetNode<Control>("%PhaseMarks");
        _warningPanel = GetNode<Control>("%WarningPanel");
        _warningLabel = GetNode<Label>("%WarningLabel");
        _locationLabel = GetNode<Label>("%LocationLabel");

        _bossPanel.Visible = false;
        _warningPanel.Visible = false;
        _locationLabel.Visible = false;

        var waves = GetNodeOrNull<WaveManager>(WavesPath);
        if (waves != null)
        {
            waves.BossSpawned += ShowBoss;
            waves.BossWarning += ShowWarning;
            waves.LocationChanged += ShowLocation;
        }
    }

    /// <inheritdoc/>
    public override void _Process(double delta)
    {
        // The HUD runs while paused. The countdowns must wait with the game, and the announcements
        // would show through the titles of the pause menu and the level-up choice, so they are hidden.
        Visible = !GetTree().Paused;
        if (!Visible)
        {
            return;
        }

        if (_warningPanel.Visible)
        {
            _warningLeft -= delta;
            if (_warningLeft <= 0)
            {
                _warningPanel.Visible = false;
            }
            else
            {
                ShowWarningText();
            }
        }

        if (_locationLabel.Visible)
        {
            _locationLeft -= delta;
            _locationLabel.Visible = _locationLeft > 0;
        }
    }

    private void ShowWarning(string bossName, double seconds)
    {
        _warningName = bossName;
        _warningLeft = seconds;
        ShowWarningText();
        _warningPanel.Visible = true;
    }

    private void ShowWarningText()
    {
        string text = $"Achtung: {_warningName} in {Mathf.CeilToInt(_warningLeft)} s!";
        if (_warningLabel.Text != text)
        {
            _warningLabel.Text = text;
        }
    }

    private void ShowLocation(int index, string locationName)
    {
        _locationLabel.Text = locationName;
        _locationLeft = LocationShowTime;
        _locationLabel.Visible = true;
    }

    private void ShowBoss(Boss boss)
    {
        _warningPanel.Visible = false;
        _boss = boss;
        _bossStartMax = boss.MaxHealth;
        _bossName.Text = boss.BossName;
        BuildPhaseMarks(boss);
        ShowBossHealth(boss.Health, boss.MaxHealth);
        boss.HealthChanged += ShowBossHealth;
        boss.TreeExiting += () =>
        {
            if (_boss == boss)
            {
                _boss = null;
                _bossPanel.Visible = false;
            }
        };
        _bossPanel.Visible = true;
    }

    private void ShowBossHealth(int health, int maxHealth)
    {
        _bossBar.MaxValue = maxHealth;
        _bossBar.Value = health;
        _bossValue.Text = $"{health}/{maxHealth}";
        // The thresholds are shares of the starting maximum (docs/gegner-ki.md, section 45). Once the
        // boss gets a new maximum for the last phase, no further phase follows and the marks go.
        _phaseMarks.Visible = maxHealth == _bossStartMax;
    }

    // One line per threshold, for bosses with phases only.
    private void BuildPhaseMarks(Boss boss)
    {
        foreach (Node mark in _phaseMarks.GetChildren())
        {
            _phaseMarks.RemoveChild(mark);
            mark.QueueFree();
        }

        if (boss is not ExamBoss exam || exam.Phases.Count == 0)
        {
            return;
        }

        foreach (float threshold in exam.PhaseThresholds)
        {
            _phaseMarks.AddChild(new ColorRect
            {
                Color = PhaseMarkColor,
                MouseFilter = MouseFilterEnum.Ignore,
                AnchorLeft = threshold,
                AnchorRight = threshold,
                AnchorBottom = 1.0f,
                OffsetLeft = -PhaseMarkWidth / 2.0f,
                OffsetRight = PhaseMarkWidth / 2.0f,
                OffsetTop = -PhaseMarkOverhang,
                OffsetBottom = PhaseMarkOverhang,
            });
        }
    }
}
