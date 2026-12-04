using Godot;

/// <summary>
/// Ends the run when the player dies or the semester is finished: awards the credits, pauses the game and
/// raises <see cref="RunEnded"/>. With an end screen (<see cref="HasEndScreen"/>) that screen leaves for the
/// main menu through <see cref="LeaveToMenu"/>; without one the run leaves after <see cref="LeaveDelay"/>.
/// Pausing stops input, weapons, enemies and the enemy spawner at once.
/// A new run starts when the game scene is loaded again, so everything begins from its start values.
/// </summary>
/// <example>
/// <see cref="MainMenuScenePath"/> is set in PlayerController.tscn. If the scene is missing,
/// the run restarts after a warning.
/// </example>
public partial class RunManager : Node
{
    /// <summary>Raised once when the run is over.</summary>
    /// <param name="won">True when the semester was finished, false after the death.</param>
    /// <param name="level">Level reached.</param>
    /// <param name="week">Week reached.</param>
    /// <param name="credits">Credits earned in this run.</param>
    [Signal]
    public delegate void RunEndedEventHandler(bool won, int level, int week, int credits);

    /// <summary>Set by an end screen: the run then waits for <see cref="LeaveToMenu"/>.</summary>
    public bool HasEndScreen { get; set; }

    /// <summary>Scene to load after the run.</summary>
    [Export(PropertyHint.File, "*.tscn")]
    public string MainMenuScenePath { get; set; } = "";

    /// <summary>Seconds between the death and leaving the scene, used only without an end screen.</summary>
    [Export]
    public double LeaveDelay { get; set; } = 2.0;

    /// <summary>Credits per level reached at the end of the run (story 008).</summary>
    [Export]
    public int CreditsPerLevel { get; set; } = 5;

    /// <summary>Credits per week reached at the end of the run.</summary>
    [Export]
    public int CreditsPerWeek { get; set; } = 10;

    /// <summary>Credits per defeated boss.</summary>
    [Export]
    public int CreditsPerBoss { get; set; } = 25;

    private ExperienceSystem _experience;
    private WaveManager _waves;
    private int _bossesDefeated;
    private bool _awarded;
    private bool _ended;
    private int _earnedCredits;
    private bool _warnedNoWaveManager;

    /// <inheritdoc/>
    public override void _Ready()
    {
        // The pause must not stop this node, or the delay could never finish.
        ProcessMode = ProcessModeEnum.Always;
        var stats = GetNode<PlayerStats>("../PlayerStats");
        stats.Died += OnPlayerDied;
        _experience = GetNode<ExperienceSystem>("../ExperienceSystem");

        // Run start: the bought passive upgrades go onto the stats. The starter weapon is placed by the WeaponInventory.
        MetaProgress.Instance.ApplyPassivesTo(stats);

        foreach (Node node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node is Enemy enemy)
            {
                Connect(enemy);
            }
        }

        GetTree().NodeAdded += OnNodeAdded;

        // The WaveManager is a sibling of the player and may not be ready yet.
        CallDeferred(MethodName.ConnectWaveManager);
    }

    /// <inheritdoc/>
    public override void _ExitTree()
    {
        GetTree().NodeAdded -= OnNodeAdded;
    }

    private void OnNodeAdded(Node node)
    {
        if (node is Enemy enemy)
        {
            Connect(enemy);
        }
    }

    private void Connect(Enemy enemy)
    {
        Callable callable = Callable.From<Enemy>(OnEnemyDied);
        if (!enemy.IsConnected(Enemy.SignalName.Died, callable))
        {
            enemy.Died += OnEnemyDied;
        }
    }

    private void ConnectWaveManager()
    {
        _waves = GetTree().CurrentScene?.GetNodeOrNull<WaveManager>("WaveManager");
        if (_waves == null)
        {
            if (!_warnedNoWaveManager)
            {
                _warnedNoWaveManager = true;
                GD.PushWarning("RunManager: kein WaveManager gefunden, Woche zählt als 0.");
            }

            return;
        }

        _waves.SemesterFinished += OnSemesterFinished;
    }

    private void OnEnemyDied(Enemy enemy)
    {
        if (!_awarded && enemy.IsInGroup("bosses"))
        {
            _bossesDefeated++;
        }
    }

    /// <summary>Gives the credits for level, week, bosses and side jobs once per run and saves them.</summary>
    private void AwardCredits()
    {
        if (_awarded)
        {
            return;
        }

        _awarded = true;
        int week = _waves?.CurrentWeek ?? 0;
        int sideJobs = GetNode<UpgradeManager>("../UpgradeManager").SideJobCreditsEarned;
        int credits = _experience.Level * CreditsPerLevel + week * CreditsPerWeek + _bossesDefeated * CreditsPerBoss + sideJobs;
        _earnedCredits = credits;
        MetaProgress.Instance.AddCredits(credits);
        GD.Print($"[Meta] Run-Ende: +{credits} Credits (Level {_experience.Level}, Woche {week}, Bosse {_bossesDefeated}, Nebenjob {sideJobs}), gesamt {MetaProgress.Instance.Credits}");
    }

    private void OnSemesterFinished()
    {
        if (!_ended)
        {
            EndRun(won: true);
        }
    }

    private async void OnPlayerDied()
    {
        if (_ended)
        {
            return;
        }

        EndRun(won: false);
        if (HasEndScreen)
        {
            return;
        }

        GD.Print($"Zurück zum Hauptmenü in {LeaveDelay:0.#} s.");
        await ToSignal(GetTree().CreateTimer(LeaveDelay, processAlways: true), SceneTreeTimer.SignalName.Timeout);
        LeaveToMenu();
    }

    private void EndRun(bool won)
    {
        _ended = true;
        AwardCredits();
        GD.Print(won ? "Run gewonnen." : "Run beendet.");
        GetNode<UpgradeManager>("../UpgradeManager").ShutDown();
        GetTree().Paused = true;
        EmitSignal(SignalName.RunEnded, won, _experience.Level, _waves?.CurrentWeek ?? 0, _earnedCredits);
    }

    /// <summary>Lifts the pause and loads the main menu. Restarts the run if the menu scene is missing.</summary>
    public void LeaveToMenu()
    {
        // The pause outlives a scene change, so it must be lifted first.
        GetTree().Paused = false;

        if (MainMenuScenePath != "" && ResourceLoader.Exists(MainMenuScenePath))
        {
            Error error = GetTree().ChangeSceneToFile(MainMenuScenePath);
            if (error == Error.Ok)
            {
                return;
            }

            GD.PushWarning($"Hauptmenü '{MainMenuScenePath}' konnte nicht geladen werden ({error}). Der Run startet neu.");
        }
        else
        {
            GD.PushWarning($"Keine Hauptmenü-Szene gefunden (Pfad: '{MainMenuScenePath}'). Setze MainMenuScenePath am RunManager. Der Run startet neu.");
        }

        GetTree().ReloadCurrentScene();
    }
}
