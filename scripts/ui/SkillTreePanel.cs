using System.Collections.Generic;
using Godot;

/// <summary>
/// The shop page with the weapon skill trees (story 029, design/upgrade-konzept.md, section 2): a list of the weapons,
/// the tree of the chosen one and the reset with a yes/no question. The tree grows from the weapon at the bottom to the
/// ultimate at the top; its nodes show icons only, and a box beside the hovered or focused node tells name, effect and
/// price. Buying takes two presses on the same node. All data and rules come from <see cref="MetaProgress"/>.
/// Like the rest of the shop every button stays focusable; a press that can do nothing only makes the professor say why.
/// Esc closes the question, then the page.
/// </summary>
public partial class SkillTreePanel : Control
{
    /// <summary>Raised when the page was left. The shop shows its first page again.</summary>
    [Signal]
    public delegate void ClosedEventHandler();

    /// <summary>Largest width of the weapon icon in the weapon list, in pixels.</summary>
    [Export]
    public int IconSize { get; set; } = 36;

    /// <summary>Edge length of a tree node, in pixels.</summary>
    [Export]
    public int NodeSize { get; set; } = 72;

    /// <summary>Largest distance between the centres of two levels; less when the screen is not high enough.</summary>
    [Export]
    public int LevelSpacing { get; set; } = 100;

    /// <summary>Distance between the centres of the two choices of a node.</summary>
    [Export]
    public int SideSpacing { get; set; } = 150;

    /// <summary>Width of the box with the description.</summary>
    [Export]
    public int InfoWidth { get; set; } = 260;

    /// <summary>Opacity of the icon of a node that cannot be bought now.</summary>
    [Export(PropertyHint.Range, "0,1,0.05")]
    public float LockedIconAlpha { get; set; } = 0.5f;

    /// <summary>Opacity of the icon of the side that was not chosen.</summary>
    [Export(PropertyHint.Range, "0,1,0.05")]
    public float UnchosenIconAlpha { get; set; } = 0.25f;

    /// <summary>Small badge on locked nodes.</summary>
    [Export]
    public Texture2D LockIcon { get; set; }

    private const float LinkWidth = 6.0f;
    private const float InfoGap = 14.0f;
    private const int LockSize = 28;
    private const string ThemeType = "SkillTreePanel";

    private static readonly string[] IconColors =
    {
        "icon_normal_color", "icon_hover_color", "icon_pressed_color", "icon_focus_color", "icon_hover_pressed_color",
    };

    private sealed record Card(int Node, SkillSide Side, Button Button, TextureRect Lock);

    private readonly List<Button> _weaponButtons = new();
    private readonly List<string> _weaponNames = new();
    private readonly List<Card> _cards = new();
    private Label _credits;
    private Label _speech;
    private Button _reset;
    private Control _confirm;
    private Label _confirmText;
    private int _selected;
    private Control _view;
    private TextureRect _root;
    private PanelContainer _info;
    private Label _infoLevel;
    private Label _infoName;
    private Label _infoText;
    private Label _infoState;
    private Card _shown;
    private Card _armed;

    private static MetaProgress Meta => MetaProgress.Instance;

    // The colours of the links, the root frame and the info box come from the theme (type SkillTreePanel).
    private Color Gold => GetThemeColor("gold", ThemeType);

    private Color Cream => GetThemeColor("cream", ThemeType);

    private Color Grey => GetThemeColor("grey", ThemeType);

    private Color Dark => GetThemeColor("dark", ThemeType);

    private WeaponSkillTree Tree => Meta.SkillTree.Weapons[_selected];

    private string WeaponPath => Tree.Weapon.ResourcePath;

    /// <inheritdoc/>
    public override void _Ready()
    {
        _credits = GetNode<Label>("%TreeCredits");
        _speech = GetNode<Label>("%TreeSpeech");
        _reset = GetNode<Button>("%ResetButton");
        _confirm = GetNode<Control>("%Confirm");
        _confirmText = GetNode<Label>("%ConfirmText");

        BuildWeaponList(GetNode<VBoxContainer>("%WeaponList"));
        _view = GetNode<Control>("%Nodes");
        BuildTree();

        var back = GetNode<Button>("%TreeBackButton");
        var yes = GetNode<Button>("%YesButton");
        var no = GetNode<Button>("%NoButton");
        back.Pressed += Close;
        _reset.Pressed += AskReset;
        yes.Pressed += Reset;
        no.Pressed += CloseQuestion;
        foreach (Button button in new[] { back, _reset, yes, no })
        {
            HoverFocus.Follow(button);
        }
    }

    /// <summary>Shows the page with the weapon last looked at.</summary>
    public void Open()
    {
        _confirm.Visible = false;
        Visible = true;
        _armed = null;
        HideInfo();
        _speech.Text = "Professor: Wofür möchten Sie sich einschreiben?";
        Refresh();
        _weaponButtons[_selected].GrabFocus();
    }

    /// <inheritdoc/>
    public override void _UnhandledInput(InputEvent @event)
    {
        if (!Visible || !@event.IsActionPressed("ui_cancel"))
        {
            return;
        }

        // The shop itself would leave for the main menu.
        GetViewport().SetInputAsHandled();
        if (_confirm.Visible)
        {
            CloseQuestion();
        }
        else
        {
            Close();
        }
    }

    private void Close()
    {
        Visible = false;
        EmitSignal(SignalName.Closed);
    }

    private void BuildWeaponList(VBoxContainer list)
    {
        for (int i = 0; i < Meta.SkillTree.Weapons.Length; i++)
        {
            var weapon = Meta.SkillTree.Weapons[i].Weapon.Instantiate<Weapon>();
            _weaponNames.Add(weapon.WeaponName);
            var button = new Button
            {
                Icon = weapon.Icon,
                ExpandIcon = true,
                Alignment = HorizontalAlignment.Left,
                TextureFilter = WeaponArt.Filter,
                CustomMinimumSize = new Vector2(0, IconSize + 16),
            };
            weapon.Free();
            button.AddThemeConstantOverride("icon_max_width", IconSize);

            int index = i;
            button.Pressed += () => Select(index);
            HoverFocus.Follow(button);
            list.AddChild(button);
            _weaponButtons.Add(button);
        }
    }

    private void BuildTree()
    {
        _root = new TextureRect
        {
            ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
            StretchMode = TextureRect.StretchModeEnum.KeepAspectCentered,
            TextureFilter = WeaponArt.Filter,
            MouseFilter = MouseFilterEnum.Ignore,
        };
        _view.AddChild(_root);

        for (int node = 1; node <= SkillTree.NodeCount; node++)
        {
            for (int side = 0; side < SkillTree.SideCount(node); side++)
            {
                var button = new Button
                {
                    ExpandIcon = true,
                    IconAlignment = HorizontalAlignment.Center,
                    TextureFilter = WeaponArt.Filter,
                };
                button.AddThemeConstantOverride("icon_max_width", NodeSize - 20);
                var padlock = new TextureRect
                {
                    Texture = LockIcon,
                    ExpandMode = TextureRect.ExpandModeEnum.IgnoreSize,
                    Size = new Vector2(LockSize, LockSize),
                    Position = new Vector2(NodeSize - LockSize + 6, NodeSize - LockSize + 6),
                    MouseFilter = MouseFilterEnum.Ignore,
                };
                button.AddChild(padlock);

                var card = new Card(node, (SkillSide)side, button, padlock);
                button.Pressed += () => Press(card);
                button.FocusEntered += () => ShowInfo(card);
                button.MouseEntered += () => ShowInfo(card);
                button.FocusExited += () => Leave(card);
                // A node with the keyboard focus keeps its box and its started purchase.
                button.MouseExited += () =>
                {
                    if (!button.HasFocus())
                    {
                        Leave(card);
                    }
                };
                HoverFocus.Follow(button);
                _view.AddChild(button);
                _cards.Add(card);
            }
        }

        BuildInfo();
        _view.Resized += Arrange;
        _view.Draw += DrawTree;
        Arrange();
    }

    private void BuildInfo()
    {
        // Added last so the box lies over the nodes; it never takes the mouse.
        _info = new PanelContainer { Visible = false, MouseFilter = MouseFilterEnum.Ignore, ZIndex = 1 };
        var lines = new VBoxContainer { MouseFilter = MouseFilterEnum.Ignore };
        _info.AddChild(lines);
        _infoLevel = InfoLine(lines, Grey.Lightened(0.4f));
        _infoName = InfoLine(lines, Gold);
        _infoText = InfoLine(lines, Cream);
        _infoState = InfoLine(lines, Gold);
        _view.AddChild(_info);
        _info.MinimumSizeChanged += _info.ResetSize;
        _info.Resized += PlaceInfo;
    }

    private Label InfoLine(VBoxContainer parent, Color color)
    {
        var label = new Label
        {
            ThemeTypeVariation = "SmallLabel",
            AutowrapMode = TextServer.AutowrapMode.WordSmart,
            CustomMinimumSize = new Vector2(InfoWidth - 24, 0),
        };
        label.AddThemeColorOverride("font_color", color);
        parent.AddChild(label);
        return label;
    }

    // Level 0 is the weapon at the bottom, level 4 the ultimate at the top.
    private Vector2 NodeCentre(int level, SkillSide side)
    {
        float spacing = Mathf.Min(LevelSpacing, (_view.Size.Y - NodeSize) / SkillTree.NodeCount);
        float bottom = (_view.Size.Y + spacing * SkillTree.NodeCount) / 2.0f;
        bool pair = level > 0 && SkillTree.SideCount(level) == 2;
        float offset = pair ? (side == SkillSide.A ? -0.5f : 0.5f) * SideSpacing : 0.0f;
        return new Vector2(_view.Size.X / 2.0f + offset, bottom - level * spacing).Round();
    }

    private void Arrange()
    {
        var size = new Vector2(NodeSize, NodeSize);
        _root.Size = size - new Vector2(16, 16);
        _root.Position = NodeCentre(0, SkillSide.A) - _root.Size / 2.0f;
        foreach (Card card in _cards)
        {
            card.Button.Size = size;
            card.Button.Position = NodeCentre(card.Node, card.Side) - size / 2.0f;
        }

        PlaceInfo();
        _view.QueueRedraw();
    }

    private void DrawTree()
    {
        int bought = Meta.GetSkills(WeaponPath).Count;
        // Grey first, so an open or taken path lies on top.
        foreach (Color pass in new[] { Grey, Cream, Gold })
        {
            for (int level = 0; level < SkillTree.NodeCount; level++)
            {
                var junction = new Vector2(
                    _view.Size.X / 2.0f,
                    (NodeCentre(level, SkillSide.A).Y + NodeCentre(level + 1, SkillSide.A).Y) / 2.0f).Round();

                for (int side = 0; side < (level == 0 ? 1 : SkillTree.SideCount(level)); side++)
                {
                    bool taken = level == 0 || Owns(level, (SkillSide)side);
                    Color color = !taken ? Grey : bought > level ? Gold : Cream;
                    if (color == pass)
                    {
                        _view.DrawLine(NodeCentre(level, (SkillSide)side), junction, color, LinkWidth);
                    }
                }

                for (int side = 0; side < SkillTree.SideCount(level + 1); side++)
                {
                    Color color = Owns(level + 1, (SkillSide)side) ? Gold : bought == level ? Cream : Grey;
                    if (color == pass)
                    {
                        _view.DrawLine(junction, NodeCentre(level + 1, (SkillSide)side), color, LinkWidth);
                    }
                }
            }
        }

        var box = new Rect2(NodeCentre(0, SkillSide.A) - new Vector2(NodeSize, NodeSize) / 2.0f, new Vector2(NodeSize, NodeSize));
        _view.DrawRect(box, Dark);
        _view.DrawRect(box, Gold, false, 3.0f);
    }

    private bool Owns(int node, SkillSide side)
    {
        IReadOnlyList<SkillSide> bought = Meta.GetSkills(WeaponPath);
        return node <= bought.Count && bought[node - 1] == side;
    }

    private void ShowInfo(Card card)
    {
        _shown = card;
        SkillChoice choice = Tree.GetChoice(card.Node, card.Side);
        _infoLevel.Text = $"Stufe {card.Node}: {Meta.SkillTree.NodeTitles[card.Node - 1]}";
        _infoName.Text = KeepPercent(choice.Name);
        _infoText.Text = KeepPercent(choice.Description);
        _infoState.Text = StateText(card);
        _info.Visible = true;
        _info.ResetSize();
        PlaceInfo();
    }

    // A non-breaking space, so a line never ends between a number and its percent sign.
    private static string KeepPercent(string text) => text.Replace(" %", " %");

    private string StateText(Card card)
    {
        int price = Meta.SkillTree.Prices[card.Node - 1];
        return Meta.GetNodeState(WeaponPath, card.Node, card.Side) switch
        {
            SkillNodeState.Owned => "Gekauft",
            SkillNodeState.NotChosen => "Nicht gewählt",
            SkillNodeState.Locked => $"Gesperrt. Preis: {price}",
            SkillNodeState.TooExpensive => $"Preis: {price} (zu teuer)",
            _ => card == _armed ? $"Nochmal klicken: kaufen für {price}" : $"Preis: {price}",
        };
    }

    // Beside the whole column of nodes, level with the node, so no node is covered: left for a left choice.
    private void PlaceInfo()
    {
        if (_shown == null)
        {
            return;
        }

        Button node = _shown.Button;
        bool left = _shown.Node != SkillTree.UltimateNode && _shown.Side == SkillSide.A;
        float reach = (SideSpacing + NodeSize) / 2.0f + InfoGap;
        float x = _view.Size.X / 2.0f + (left ? -reach - _info.Size.X : reach);
        float y = node.Position.Y + (NodeSize - _info.Size.Y) / 2.0f;
        _info.Position = new Vector2(x, Mathf.Clamp(y, 0.0f, Mathf.Max(0.0f, _view.Size.Y - _info.Size.Y))).Round();
    }

    private void HideInfo()
    {
        _shown = null;
        _info.Visible = false;
    }

    // The mouse or the focus left a node: its box closes and a started purchase is dropped.
    private void Leave(Card card)
    {
        if (_armed == card)
        {
            _armed = null;
            Refresh();
        }

        if (_shown == card)
        {
            HideInfo();
        }
    }

    private void Select(int index)
    {
        _selected = index;
        _armed = null;
        HideInfo();
        _speech.Text = $"Professor: {_weaponNames[index]}. Was soll es werden?";
        Refresh();
    }

    private void Press(Card card)
    {
        string line;
        switch (Meta.GetNodeState(WeaponPath, card.Node, card.Side))
        {
            case SkillNodeState.Owned:
                line = "Das können Sie schon.";
                break;
            case SkillNodeState.NotChosen:
                line = "Sie haben sich anders entschieden. Dafür müssten Sie zurücksetzen.";
                break;
            case SkillNodeState.Locked:
                line = "Der Reihe nach. Erst die Stufe davor.";
                break;
            case SkillNodeState.TooExpensive:
                line = "Dafür reichen Ihre Credits nicht.";
                break;
            case SkillNodeState.Buyable when _armed != card:
                _armed = card;
                line = "Sicher? Noch einmal klicken.";
                break;
            default:
                // The state said buyable, so this can only fail if the data changed under the page.
                _armed = null;
                line = !Meta.TryBuyNode(WeaponPath, card.Side)
                    ? "Das hat nicht geklappt."
                    : card.Node == SkillTree.UltimateNode ? "Meisterklasse. Ab Level 4 gehört sie Ihnen." : "Eine gute Wahl.";
                break;
        }

        _speech.Text = $"Professor: {line}";
        Refresh();
        ShowInfo(card);
    }

    private void AskReset()
    {
        if (Meta.GetSkills(WeaponPath).Count == 0)
        {
            _speech.Text = "Professor: Hier gibt es noch nichts zurückzusetzen.";
            return;
        }

        if (!Meta.CanResetTree(WeaponPath))
        {
            _speech.Text = "Professor: Für das Zurücksetzen reicht es nicht.";
            return;
        }

        int refund = Meta.GetResetRefund(WeaponPath);
        int fee = Meta.SkillTree.ResetFee;
        _confirmText.Text = $"{_weaponNames[_selected]} wirklich zurücksetzen?\nAlle gekauften Stufen gehen verloren.\n"
            + $"Zurück: {refund}, Gebühr: {fee}\nCredits danach: {Meta.Credits + refund - fee}";
        _confirm.Visible = true;
        GetNode<Button>("%NoButton").GrabFocus();
    }

    private void Reset()
    {
        if (Meta.TryResetTree(WeaponPath))
        {
            _speech.Text = "Professor: Dann fangen wir von vorn an.";
        }

        Refresh();
        CloseQuestion();
    }

    private void CloseQuestion()
    {
        _confirm.Visible = false;
        _reset.GrabFocus();
    }

    private void Refresh()
    {
        _credits.Text = $"{Meta.Credits} Credits";

        for (int i = 0; i < _weaponButtons.Count; i++)
        {
            int count = Meta.GetSkills(Meta.SkillTree.Weapons[i].Weapon.ResourcePath).Count;
            _weaponButtons[i].Text = $"{_weaponNames[i]}  {count}/{SkillTree.NodeCount}";
            _weaponButtons[i].ThemeTypeVariation = i == _selected ? "TreeSelected" : "TreeButton";
        }

        _root.Texture = _weaponButtons[_selected].Icon;
        foreach (Card card in _cards)
        {
            SkillNodeState state = Meta.GetNodeState(WeaponPath, card.Node, card.Side);
            string look = state switch
            {
                SkillNodeState.Owned => "SkillNodeOwned",
                SkillNodeState.Buyable => card == _armed ? "SkillNodeArmed" : "SkillNode",
                _ => "SkillNodeLocked",
            };
            float alpha = state switch
            {
                SkillNodeState.Owned or SkillNodeState.Buyable => 1.0f,
                SkillNodeState.NotChosen => UnchosenIconAlpha,
                _ => LockedIconAlpha,
            };

            card.Button.ThemeTypeVariation = look;
            card.Button.Icon = Tree.GetChoice(card.Node, card.Side).Symbol;
            card.Lock.Visible = state == SkillNodeState.Locked;
            var tint = new Color(1.0f, 1.0f, 1.0f, alpha);
            foreach (string name in IconColors)
            {
                card.Button.AddThemeColorOverride(name, tint);
            }
        }

        _view.QueueRedraw();

        _reset.Text = $"Zurücksetzen: {Meta.SkillTree.ResetFee}";
        _reset.ThemeTypeVariation = Meta.CanResetTree(WeaponPath) ? "ShopButton" : "ShopButtonLocked";
    }
}
