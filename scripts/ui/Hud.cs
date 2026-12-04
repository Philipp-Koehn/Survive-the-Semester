using Godot;

/// <summary>
/// The ingame interface (story 021): XP and level, health and shield, week, remaining enemies and weapon slots.
/// It only reads the game objects and never changes them. It keeps running while the tree is paused,
/// so it stays correct behind the level-up choice and the end screen.
/// </summary>
/// <example>
/// Instance hud.tscn as the last child of the game scene, next to the player and the WaveManager.
/// </example>
public partial class Hud : CanvasLayer
{
    /// <summary>Path to the player.</summary>
    [Export]
    public NodePath PlayerPath { get; set; } = "../PlayerController";

    /// <summary>Path to the WaveManager. Week and enemy count stay empty without one.</summary>
    [Export]
    public NodePath WavesPath { get; set; } = "../WaveManager";

    /// <summary>Edge length of the weapon icon in a slot, in pixels.</summary>
    [Export]
    public int SlotIconSize { get; set; } = 40;

    private PlayerStats _stats;
    private ExperienceSystem _experience;
    private WeaponInventory _inventory;

    private ProgressBar _xpBar;
    private Label _levelLabel;
    private ProgressBar _healthBar;
    private Label _healthValue;
    private ProgressBar _shieldBar;
    private Label _shieldValue;
    private Control _weekPanel;
    private Label _weekLabel;
    private Label _enemiesLabel;
    private HBoxContainer _slots;

    /// <inheritdoc/>
    public override void _Ready()
    {
        _xpBar = GetNode<ProgressBar>("%XpBar");
        _levelLabel = GetNode<Label>("%LevelLabel");
        _healthBar = GetNode<ProgressBar>("%HealthBar");
        _healthValue = GetNode<Label>("%HealthValue");
        _shieldBar = GetNode<ProgressBar>("%ShieldBar");
        _shieldValue = GetNode<Label>("%ShieldValue");
        _weekPanel = GetNode<Control>("%WeekPanel");
        _weekLabel = GetNode<Label>("%WeekLabel");
        _enemiesLabel = GetNode<Label>("%EnemiesLabel");
        _slots = GetNode<HBoxContainer>("%Slots");

        var player = GetNode<Node>(PlayerPath);
        _stats = player.GetNode<PlayerStats>("PlayerStats");
        _experience = player.GetNode<ExperienceSystem>("ExperienceSystem");
        _inventory = player.GetNode<WeaponInventory>("WeaponInventory");

        _stats.VitalsChanged += RefreshVitals;
        _experience.XpChanged += ShowXp;
        RefreshVitals();
        ShowXp(_experience.Xp, _experience.XpNeeded, _experience.Level);

        var waves = GetNodeOrNull<WaveManager>(WavesPath);
        _weekPanel.Visible = waves != null;
        if (waves != null)
        {
            waves.WeekChanged += week => _weekLabel.Text = $"Woche {week}";
            waves.ExamPhaseStarted += () => _weekLabel.Text = "Prüfungsphase";
            waves.EnemiesRemainingChanged += ShowEnemies;
            _weekLabel.Text = waves.InExamPhase ? "Prüfungsphase" : $"Woche {Mathf.Max(1, waves.CurrentWeek)}";
            ShowEnemies(waves.WeekRemaining, waves.WeekTotal);
        }

        RefreshSlots();
    }

    /// <inheritdoc/>
    public override void _Process(double delta)
    {
        // The inventory has no signals; comparing a few labels per frame costs next to nothing.
        RefreshSlots();
    }

    private void RefreshVitals()
    {
        _healthBar.MaxValue = _stats.MaxHealth;
        _healthBar.Value = _stats.Health;
        _healthValue.Text = $"{_stats.Health}/{_stats.MaxHealth}";
        _shieldBar.MaxValue = _stats.MaxShield;
        _shieldBar.Value = _stats.Shield;
        _shieldValue.Text = $"{_stats.Shield}/{_stats.MaxShield}";
    }

    private void ShowXp(int xp, int xpNeeded, int level)
    {
        _xpBar.MaxValue = xpNeeded;
        _xpBar.Value = xp;
        _levelLabel.Text = $"Level {level}";
    }

    private void ShowEnemies(int remaining, int total)
    {
        // total = 0 means there is nothing to count (see docs/gegner-ki.md).
        _enemiesLabel.Visible = total > 0;
        _enemiesLabel.Text = $"noch {remaining} Gegner";
    }

    private void RefreshSlots()
    {
        while (_slots.GetChildCount() < _inventory.Count)
        {
            AddSlot();
        }

        for (int i = 0; i < _slots.GetChildCount(); i++)
        {
            var panel = _slots.GetChild<PanelContainer>(i);
            panel.Visible = i < _inventory.Count;
            if (!panel.Visible)
            {
                continue;
            }

            Weapon weapon = _inventory.Weapons[i];
            bool active = i == _inventory.ActiveIndex;
            var content = panel.GetChild<HBoxContainer>(0);
            var icon = content.GetChild<TextureRect>(0);
            var label = content.GetChild<Label>(1);
            if (icon.Texture != weapon.Icon)
            {
                icon.Texture = weapon.Icon;
                icon.Visible = weapon.Icon != null;
            }

            string level = weapon.HasUltimate ? "Ultimate" : $"Lv {weapon.Level}";
            string text = $"{i + 1}  {weapon.WeaponName}  {level}";
            if (label.Text != text)
            {
                label.Text = text;
            }

            StringName panelType = active ? "SlotActive" : "Slot";
            if (panel.ThemeTypeVariation != panelType)
            {
                panel.ThemeTypeVariation = panelType;
                label.ThemeTypeVariation = active ? "DarkLabel" : "SmallLabel";
            }
        }
    }

    private void AddSlot()
    {
        var panel = new PanelContainer
        {
            ThemeTypeVariation = "Slot",
            MouseFilter = Control.MouseFilterEnum.Ignore,
        };
        var content = new HBoxContainer { MouseFilter = Control.MouseFilterEnum.Ignore };
        content.AddThemeConstantOverride("separation", 8);
        TextureRect icon = WeaponIcon.Create(null, SlotIconSize);
        icon.Visible = false;
        content.AddChild(icon);
        content.AddChild(new Label { ThemeTypeVariation = "SmallLabel" });
        panel.AddChild(content);
        _slots.AddChild(panel);
    }
}
