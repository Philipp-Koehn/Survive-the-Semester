using System.Collections.Generic;
using Godot;

/// <summary>
/// The credit shop (story 022): an old professor sells permanent upgrades and starter weapons between runs.
/// A second page, <see cref="SkillTreePanel"/>, sells the weapon skill trees (story 029).
/// All prices, names and states come from <see cref="MetaProgress"/>; this screen only shows them and forwards clicks.
/// Every button stays focusable, so keyboard navigation never jumps; a click that cannot buy anything only
/// makes the professor say why.
/// </summary>
public partial class Shop : Control
{
    /// <summary>Scene "Zurück" and Esc lead to.</summary>
    [Export(PropertyHint.File, "*.tscn")]
    public string MenuScenePath { get; set; } = "res://scenes/ui/hauptmenue.tscn";

    /// <summary>Edge length of the weapon icon in a row, in pixels.</summary>
    [Export]
    public int IconSize { get; set; } = 32;

    private sealed record Row(PurchaseEntry Entry, Label State, Button Action);

    private readonly List<Row> _rows = new();
    private Label _credits;
    private Label _speech;

    /// <inheritdoc/>
    public override void _Ready()
    {
        _credits = GetNode<Label>("%Credits");
        _speech = GetNode<Label>("%Speech");
        var passives = GetNode<VBoxContainer>("%Passives");
        var starters = GetNode<VBoxContainer>("%Starters");

        List<PurchaseEntry> entries = MetaProgress.Instance.GetPurchaseList();
        // Passive upgrades first on screen, so they are also first for the keyboard.
        foreach (PurchaseEntry entry in entries)
        {
            if (!entry.IsStarterWeapon)
            {
                AddRow(passives, entry);
            }
        }

        foreach (PurchaseEntry entry in entries)
        {
            if (entry.IsStarterWeapon)
            {
                AddRow(starters, entry);
            }
        }

        var back = GetNode<Button>("%BackButton");
        back.Pressed += Leave;
        HoverFocus.Follow(back);

        var wares = GetNode<Control>("%Margin");
        var trees = GetNode<SkillTreePanel>("%SkillTreePanel");
        var openTrees = GetNode<Button>("%SkillTreeButton");

        // Without tree data (MetaProgress warns) the page would have nothing to show.
        openTrees.Disabled = MetaProgress.Instance.SkillTree.Weapons.Length == 0;
        openTrees.Pressed += () =>
        {
            wares.Visible = false;
            trees.Open();
        };
        trees.Closed += () =>
        {
            wares.Visible = true;
            // The trees spend the same credits.
            Refresh();
            openTrees.GrabFocus();
        };
        HoverFocus.Follow(openTrees);

        Refresh();
        Say("Ah, die Sprechstunde. Was darf es sein?");
        if (_rows.Count > 0)
        {
            _rows[0].Action.GrabFocus();
        }
    }

    /// <inheritdoc/>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
        {
            GetViewport().SetInputAsHandled();
            Leave();
        }
    }

    /// <summary>Back to the main menu.</summary>
    public void Leave()
    {
        Error error = GetTree().ChangeSceneToFile(MenuScenePath);
        if (error != Error.Ok)
        {
            GD.PushError($"Shop: '{MenuScenePath}' konnte nicht geladen werden ({error}).");
        }
    }

    private void AddRow(VBoxContainer list, PurchaseEntry entry)
    {
        var line = new HBoxContainer();
        line.AddThemeConstantOverride("separation", 16);

        // Icon and name share one box, so state and button stay the second and third column.
        var name = new HBoxContainer { SizeFlagsHorizontal = SizeFlags.ExpandFill };
        name.AddThemeConstantOverride("separation", 10);
        if (entry.Icon != null)
        {
            name.AddChild(WeaponIcon.Create(entry.Icon, IconSize));
        }

        name.AddChild(new Label
        {
            Text = entry.IsStarterWeapon ? entry.Name : $"{entry.Name} ({Effect((PassiveKind)entry.Index)})",
            ThemeTypeVariation = "SmallLabel",
        });
        var state = new Label
        {
            ThemeTypeVariation = "SmallLabel",
            CustomMinimumSize = new Vector2(150, 0),
        };
        var action = new Button
        {
            ThemeTypeVariation = "ShopButton",
            CustomMinimumSize = new Vector2(220, 0),
        };

        line.AddChild(name);
        line.AddChild(state);
        line.AddChild(action);
        list.AddChild(line);

        int row = _rows.Count;
        _rows.Add(new Row(entry, state, action));
        action.Pressed += () => Press(row);
        HoverFocus.Follow(action);
    }

    private static string Effect(PassiveKind kind)
    {
        float value = MetaProgress.Instance.Catalog.ValuePerLevel[(int)kind];
        return kind == PassiveKind.Health ? $"+{value:0}" : $"+{value * 100:0} %";
    }

    private void Press(int row)
    {
        MetaProgress meta = MetaProgress.Instance;
        PurchaseEntry entry = _rows[row].Entry;

        if (entry.IsStarterWeapon)
        {
            if (entry.IsSelected)
            {
                Say("Das haben Sie bereits in der Hand.");
            }
            else if (entry.Owned)
            {
                meta.SelectStarter(entry.Index);
                Say("Damit gehen Sie ins nächste Semester.");
            }
            else if (meta.TryUnlockStarter(entry.Index))
            {
                meta.SelectStarter(entry.Index);
                Say("Neues Werkzeug. Behandeln Sie es gut.");
            }
            else
            {
                Say("Dafür reichen Ihre Credits nicht.");
            }
        }
        else if (entry.Owned)
        {
            Say("Mehr kann ich Ihnen da nicht beibringen.");
        }
        else if (meta.TryBuyPassive((PassiveKind)entry.Index))
        {
            Say("Eine gute Investition.");
        }
        else
        {
            Say("Dafür reichen Ihre Credits nicht.");
        }

        Refresh();
    }

    private void Say(string line) => _speech.Text = line;

    /// <summary>Reads the shop contents again and updates every row in place.</summary>
    private void Refresh()
    {
        MetaProgress meta = MetaProgress.Instance;
        _credits.Text = $"{meta.Credits} Credits";

        List<PurchaseEntry> entries = meta.GetPurchaseList();
        for (int i = 0; i < _rows.Count; i++)
        {
            Row old = _rows[i];
            PurchaseEntry entry = entries.Find(e => e.IsStarterWeapon == old.Entry.IsStarterWeapon && e.Index == old.Entry.Index);
            _rows[i] = old with { Entry = entry };

            bool buyable;
            if (entry.IsStarterWeapon)
            {
                old.State.Text = entry.IsSelected ? "gewählt" : entry.Owned ? "frei" : "gesperrt";
                old.Action.Text = entry.IsSelected ? "In der Hand" : entry.Owned ? "Wählen" : $"Kaufen: {entry.Price}";
                buyable = entry.Owned ? !entry.IsSelected : entry.CanBuy;
            }
            else
            {
                old.State.Text = $"Stufe {entry.Level}/{entry.MaxLevel}";
                old.Action.Text = entry.Owned ? "Maximal" : $"Kaufen: {entry.Price}";
                buyable = entry.CanBuy;
            }

            old.Action.ThemeTypeVariation = buyable ? "ShopButton" : "ShopButtonLocked";
        }
    }
}
