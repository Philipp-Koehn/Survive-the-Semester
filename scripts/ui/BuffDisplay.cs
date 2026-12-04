using Godot;

/// <summary>
/// The coffee display (story 026): remaining time of the buff and cooldown of the coffee cup.
/// Only visible while the player carries the cup. It only reads <see cref="PlayerStats"/> and the weapon.
/// </summary>
public partial class BuffDisplay : PanelContainer
{
    /// <summary>Path to the player.</summary>
    [Export]
    public NodePath PlayerPath { get; set; } = "../../../PlayerController";

    /// <summary>Icon while the buff runs. Without a buff the icon of the cup is shown.</summary>
    [Export]
    public Texture2D BuffIcon { get; set; }

    private PlayerStats _stats;
    private WeaponInventory _inventory;
    private TextureRect _icon;
    private Label _buffLabel;
    private Label _cooldownLabel;

    /// <inheritdoc/>
    public override void _Ready()
    {
        _icon = GetNode<TextureRect>("%BuffIconRect");
        _buffLabel = GetNode<Label>("%BuffLabel");
        _cooldownLabel = GetNode<Label>("%CupLabel");

        var player = GetNode<Node>(PlayerPath);
        _stats = player.GetNode<PlayerStats>("PlayerStats");
        _inventory = player.GetNode<WeaponInventory>("WeaponInventory");

        Visible = false;
    }

    /// <inheritdoc/>
    public override void _Process(double delta)
    {
        CoffeeWeapon cup = FindCup();
        Visible = cup != null;
        if (cup == null)
        {
            return;
        }

        bool buffed = _stats.IsBuffActive;
        Texture2D icon = buffed ? BuffIcon : cup.Icon;
        if (_icon.Texture != icon)
        {
            _icon.Texture = icon;
        }

        _buffLabel.Visible = buffed;
        if (buffed)
        {
            SetText(_buffLabel, $"Buff: noch {Mathf.CeilToInt(_stats.BuffTimeLeft)} s");
        }

        double cooldown = cup.CooldownLeft;
        SetText(_cooldownLabel, cooldown > 0 ? $"Becher: in {Mathf.CeilToInt(cooldown)} s" : "Becher: bereit");
    }

    private CoffeeWeapon FindCup()
    {
        foreach (Weapon weapon in _inventory.Weapons)
        {
            if (weapon is CoffeeWeapon cup)
            {
                return cup;
            }
        }

        return null;
    }

    private static void SetText(Label label, string text)
    {
        if (label.Text != text)
        {
            label.Text = text;
        }
    }
}
