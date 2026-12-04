using System.Collections.Generic;
using Godot;

/// <summary>What a level-up option does when chosen.</summary>
public enum UpgradeKind
{
    /// <summary>Raise a weapon by one level.</summary>
    WeaponLevel,

    /// <summary>Apply the ultimate upgrade to a maxed weapon.</summary>
    WeaponUltimate,

    /// <summary>Add a new weapon into a free slot.</summary>
    NewWeapon,

    /// <summary>Filler when nothing else is left: heal and refill the shield.</summary>
    Break,

    /// <summary>Filler when nothing else is left: credits paid out at the end of the run.</summary>
    SideJob,
}

/// <summary>One choice offered on a level-up.</summary>
public sealed class UpgradeOption
{
    /// <summary>What the option does.</summary>
    public UpgradeKind Kind { get; init; }

    /// <summary>The weapon to upgrade (null for a new weapon and the fillers).</summary>
    public Weapon Weapon { get; init; }

    /// <summary>The scene of the new weapon (null for an upgrade).</summary>
    public PackedScene Scene { get; init; }

    /// <summary>Text for the choice list.</summary>
    public string Label { get; init; }

    /// <summary>Icon of the weapon the option is about. Null when the weapon has none.</summary>
    public Texture2D Icon { get; init; }
}

/// <summary>
/// Offers random upgrade options on a level-up and applies the chosen one.
/// The game is paused during the choice. The HUD shows it (see <c>LevelUpPanel</c>).
/// Story 029: the ultimate is only offered when the weapon's skill tree unlocked it, and with nothing left
/// there are two fillers (design/upgrade-konzept.md, section 4).
/// </summary>
/// <example>
/// Call <see cref="TriggerLevelUp"/> when the player levels up; the choice is made with keys 1-3 or by click.
/// </example>
public partial class UpgradeManager : Node
{
    /// <summary>Raised when a choice opens. The options are in <see cref="Offered"/>.</summary>
    [Signal]
    public delegate void OptionsOfferedEventHandler();

    /// <summary>Raised when the open choice is gone, chosen or cancelled.</summary>
    [Signal]
    public delegate void ChoiceClosedEventHandler();

    /// <summary>Path to the <see cref="WeaponInventory"/> this manager upgrades.</summary>
    [Export]
    public NodePath InventoryPath { get; set; } = "../WeaponInventory";

    /// <summary>Weapon scenes that can be offered as new weapons.</summary>
    [Export]
    public PackedScene[] WeaponPool { get; set; } = System.Array.Empty<PackedScene>();

    /// <summary>How many options a level-up offers at most.</summary>
    [Export]
    public int OptionCount { get; set; } = 3;

    /// <summary>Health the filler "Pause machen" restores. It also refills the shield.</summary>
    [Export]
    public int BreakHeal { get; set; } = 30;

    /// <summary>Credits the filler "Nebenjob" adds to the run-end award.</summary>
    [Export]
    public int SideJobCredits { get; set; } = 10;

    /// <summary>Credits collected with "Nebenjob" in this run. The <see cref="RunManager"/> pays them out.</summary>
    public int SideJobCreditsEarned { get; private set; }

    private readonly List<UpgradeOption> _offered = new();
    private readonly RandomNumberGenerator _rng = new();
    private WeaponInventory _inventory;
    private bool _shutDown;

    /// <summary>True while the player is choosing and the game is paused.</summary>
    public bool IsChoosing => _offered.Count > 0;

    /// <summary>The options currently on offer.</summary>
    public IReadOnlyList<UpgradeOption> Offered => _offered;

    /// <inheritdoc/>
    public override void _Ready()
    {
        // Must keep running while the tree is paused, or the choice could never be made.
        ProcessMode = ProcessModeEnum.Always;
        _rng.Randomize();
        _inventory = GetNode<WeaponInventory>(InventoryPath);
    }


    /// <summary>Starts a level-up: offers options and pauses.</summary>
    public void TriggerLevelUp()
    {
        // No level-up while choosing, and none after death: the run is over and the game is paused.
        if (_shutDown || IsChoosing || GetNode<PlayerStats>("../PlayerStats").IsDead)
        {
            return;
        }

        _offered.AddRange(BuildOptions());
        GetTree().Paused = true;
        GD.Print("Level-Up! Wähle mit 1-" + _offered.Count + ":");
        for (int i = 0; i < _offered.Count; i++)
        {
            GD.Print($"  {i + 1}) {_offered[i].Label}");
        }

        EmitSignal(SignalName.OptionsOffered);
    }

    /// <summary>
    /// Drops an open choice and blocks further level-ups. Called when the run ends, so that no key
    /// can unpause the game behind the end screen. Leaves the pause as it is.
    /// </summary>
    public void ShutDown()
    {
        _shutDown = true;
        if (IsChoosing)
        {
            _offered.Clear();
            EmitSignal(SignalName.ChoiceClosed);
        }
    }

    /// <summary>Applies option <paramref name="index"/> (0-based) and resumes the game. Ignored when out of range.</summary>
    public void Choose(int index)
    {
        if (!IsChoosing || index < 0 || index >= _offered.Count)
        {
            return;
        }

        UpgradeOption option = _offered[index];
        switch (option.Kind)
        {
            case UpgradeKind.WeaponLevel:
                option.Weapon.LevelUp();
                break;
            case UpgradeKind.WeaponUltimate:
                option.Weapon.ApplyUltimate();
                break;
            case UpgradeKind.NewWeapon:
                _inventory.TryAddWeapon(option.Scene);
                break;
            case UpgradeKind.Break:
                var stats = GetNode<PlayerStats>("../PlayerStats");
                stats.Heal(BreakHeal);
                stats.RestoreShield(stats.MaxShield);
                break;
            case UpgradeKind.SideJob:
                SideJobCreditsEarned += SideJobCredits;
                break;
        }

        GD.Print($"Gewählt: {option.Label}");
        _offered.Clear();
        GetTree().Paused = false;
        EmitSignal(SignalName.ChoiceClosed);
    }

    private List<UpgradeOption> BuildOptions()
    {
        var candidates = new List<UpgradeOption>();
        var ownedScenes = new HashSet<string>();

        foreach (Weapon weapon in _inventory.Weapons)
        {
            ownedScenes.Add(weapon.SceneFilePath);

            if (!weapon.IsMaxLevel)
            {
                candidates.Add(new UpgradeOption
                {
                    Kind = UpgradeKind.WeaponLevel,
                    Weapon = weapon,
                    Icon = weapon.Icon,
                    Label = $"{weapon.WeaponName}: Level {weapon.Level} -> {weapon.Level + 1}",
                });
            }
            else if (!weapon.HasUltimate && weapon.IsUltimateUnlocked)
            {
                candidates.Add(new UpgradeOption
                {
                    Kind = UpgradeKind.WeaponUltimate,
                    Weapon = weapon,
                    Icon = weapon.Icon,
                    Label = $"{weapon.WeaponName}: ULTIMATIVES Upgrade",
                });
            }
        }

        if (!_inventory.IsFull)
        {
            foreach (PackedScene scene in WeaponPool)
            {
                if (scene == null || ownedScenes.Contains(scene.ResourcePath))
                {
                    continue;
                }

                (string name, Texture2D icon) = Describe(scene);
                candidates.Add(new UpgradeOption
                {
                    Kind = UpgradeKind.NewWeapon,
                    Scene = scene,
                    Icon = icon,
                    Label = $"Neue Waffe: {name}",
                });
            }
        }

        if (candidates.Count == 0)
        {
            return new List<UpgradeOption>
            {
                new() { Kind = UpgradeKind.Break, Label = "Pause machen" },
                new() { Kind = UpgradeKind.SideJob, Label = "Nebenjob" },
            };
        }

        Shuffle(candidates);
        int count = Mathf.Min(OptionCount, candidates.Count);
        return candidates.GetRange(0, count);
    }

    private static (string Name, Texture2D Icon) Describe(PackedScene scene)
    {
        var instance = scene.Instantiate<Weapon>();
        var result = (instance.WeaponName, instance.Icon);
        instance.Free();
        return result;
    }

    private void Shuffle(List<UpgradeOption> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = _rng.RandiRange(0, i);
            (list[i], list[j]) = (list[j], list[i]);
        }
    }

    /// <inheritdoc/>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (IsChoosing)
        {
            if (@event.IsActionPressed("upgrade_pick_1")) Choose(0);
            else if (@event.IsActionPressed("upgrade_pick_2")) Choose(1);
            else if (@event.IsActionPressed("upgrade_pick_3")) Choose(2);

            // Consume the input so the weapon slots do not also switch (e.g. key 2 -> slot 2).
            // Choose() unpauses the tree, so without this the WeaponInventory would receive the same key.
            GetViewport().SetInputAsHandled();
        }
        else if (@event.IsActionPressed("debug_level_up"))
        {
            // TEMPORARY test trigger (key 9) until a real XP/level system exists.
            TriggerLevelUp();
        }
    }
}
