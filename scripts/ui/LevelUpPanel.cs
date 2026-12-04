using Godot;

/// <summary>
/// Shows the options of a level-up as cards (story 021). A card is picked by click, by Enter on the
/// focused card, or with keys 1-3, which the <see cref="UpgradeManager"/> reads itself.
/// Each card shows the weapon icon above its name (story 025). The two filler cards of story 029 have no icon.
/// </summary>
public partial class LevelUpPanel : Control
{
    /// <summary>Path to the player.</summary>
    [Export]
    public NodePath PlayerPath { get; set; } = "../../../PlayerController";

    /// <summary>Size of one card in pixels.</summary>
    [Export]
    public Vector2 CardSize { get; set; } = new(300, 220);

    /// <summary>Largest width of the weapon icon on a card, in pixels.</summary>
    [Export]
    public int IconSize { get; set; } = 88;

    private UpgradeManager _upgrades;
    private ExperienceSystem _experience;
    private Label _title;
    private HBoxContainer _cards;

    /// <inheritdoc/>
    public override void _Ready()
    {
        _title = GetNode<Label>("%LevelUpTitle");
        _cards = GetNode<HBoxContainer>("%Cards");

        var player = GetNode<Node>(PlayerPath);
        _upgrades = player.GetNode<UpgradeManager>("UpgradeManager");
        _experience = player.GetNode<ExperienceSystem>("ExperienceSystem");
        _upgrades.OptionsOffered += Open;
        _upgrades.ChoiceClosed += Close;

        Visible = false;
    }

    private void Open()
    {
        Clear();
        bool filler = _upgrades.Offered[0].Kind is UpgradeKind.Break or UpgradeKind.SideJob;
        _title.Text = $"Level {_experience.Level}! {(filler ? "Was jetzt?" : "Wähle ein Upgrade")}";
        for (int i = 0; i < _upgrades.Offered.Count; i++)
        {
            _cards.AddChild(CreateCard(i, _upgrades.Offered[i]));
        }

        Visible = true;
        _cards.GetChild<Button>(0).GrabFocus();
    }

    private void Close()
    {
        Visible = false;
        Clear();
    }

    private void Clear()
    {
        foreach (Node card in _cards.GetChildren())
        {
            _cards.RemoveChild(card);
            card.QueueFree();
        }
    }

    private Button CreateCard(int index, UpgradeOption option)
    {
        (string name, string detail) = Describe(option);
        var card = new Button
        {
            ThemeTypeVariation = "Card",
            CustomMinimumSize = CardSize,
            Text = $"[{index + 1}]\n{name}\n{detail}",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            Icon = option.Icon,
            IconAlignment = HorizontalAlignment.Center,
            VerticalIconAlignment = VerticalAlignment.Top,
            ExpandIcon = true,
            TextureFilter = CanvasItem.TextureFilterEnum.LinearWithMipmaps,
        };
        card.AddThemeConstantOverride("icon_max_width", IconSize);
        card.Pressed += () => _upgrades.Choose(index);
        HoverFocus.Follow(card);
        return card;
    }

    /// <summary>Splits an option into its name and what choosing it does.</summary>
    private (string Name, string Detail) Describe(UpgradeOption option)
    {
        switch (option.Kind)
        {
            case UpgradeKind.WeaponLevel:
                return (option.Weapon.WeaponName, $"Level {option.Weapon.Level} -> {option.Weapon.Level + 1}");
            case UpgradeKind.WeaponUltimate:
                return (option.Weapon.WeaponName, "Ultimatives Upgrade");
            case UpgradeKind.Break:
                return (option.Label, $"+{_upgrades.BreakHeal} Leben\nSchild voll");
            case UpgradeKind.SideJob:
                return (option.Label, $"+{_upgrades.SideJobCredits} Credits\nam Run-Ende");
            default:
                // The label reads "Neue Waffe: <name>".
                return (option.Label[(option.Label.IndexOf(':') + 1)..].Trim(), "Neue Waffe");
        }
    }
}
