using Godot;

/// <summary>
/// Story 033 (Durchschlag, Stift-Ultimate): die Tintenlinie, die der durchschlagende Stift hinterlässt. Sie wächst
/// bis zur Spitze des Stifts und bleibt nach dessen Ende kurz stehen. Reine Anzeige. Als Kind der Waffe steht sie in
/// der Level-Up-Pause still. Es sind höchstens <c>MaxVisible</c> Linien gleichzeitig da, weitere entfallen.
/// </summary>
public partial class InkLine : Node2D
{
    // Nur Aussehen. Unter Gegnern, über dem Boden, damit Gegner erkennbar bleiben.
    private const int LineZ = -4;
    private const int MaxVisible = 4;
    private const double LingerSeconds = 0.6;
    private const float LineWidth = 4.0f;
    private const float OutlineWidth = 2.0f;
    private const float Opacity = 0.6f;
    private const float DropSpacing = 36.0f;
    private const float DropSize = 4.0f;
    private static readonly StringName Group = "ink_lines";
    private static readonly Color InkColor = new(0.08f, 0.42f, 0.95f);
    private static readonly Color InkDarkColor = new(0.03f, 0.08f, 0.32f);

    private Vector2 _from;
    private Vector2 _to;
    private Node2D _tip;
    private double _age;

    /// <summary>Legt eine Linie an <paramref name="parent"/>, die von <paramref name="from"/> bis zu <paramref name="tip"/> reicht.</summary>
    /// <param name="parent">Knoten, der die Linie trägt.</param>
    /// <param name="from">Weltposition des Abschusses.</param>
    /// <param name="tip">Der Stift; die Linie wächst mit ihm und bleibt nach seinem Ende kurz stehen.</param>
    public static void Spawn(Node parent, Vector2 from, Node2D tip)
    {
        if (parent.GetTree().GetNodeCountInGroup(Group) >= MaxVisible)
        {
            return;
        }

        var line = new InkLine { TopLevel = true, ZIndex = LineZ, _from = from, _to = from, _tip = tip };
        line.AddToGroup(Group);
        parent.AddChild(line);
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        if (IsInstanceValid(_tip) && !_tip.IsQueuedForDeletion())
        {
            _to = _tip.GlobalPosition;
        }
        else
        {
            _age += delta;
            if (_age >= LingerSeconds)
            {
                QueueFree();
                return;
            }
        }

        QueueRedraw();
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        // Die Linie liegt in Weltkoordinaten (TopLevel, Position 0).
        float fade = Mathf.Clamp(1.0f - (float)(_age / LingerSeconds), 0.0f, 1.0f);
        DrawLine(_from, _to, new Color(InkDarkColor, Opacity * fade), LineWidth + OutlineWidth);
        DrawLine(_from, _to, new Color(InkColor, Opacity * fade), LineWidth);

        Vector2 direction = _from.DirectionTo(_to);
        float length = _from.DistanceTo(_to);
        for (int i = 0; (i + 0.5f) * DropSpacing < length; i++)
        {
            float side = (i % 2 == 0 ? 1.0f : -1.0f) * (LineWidth + DropSize / 2.0f);
            Vector2 center = _from + direction * ((i + 0.5f) * DropSpacing) + direction.Orthogonal() * side;
            DrawRect(new Rect2(center - Vector2.One * DropSize / 2.0f, Vector2.One * DropSize),
                new Color(InkColor, Opacity * fade));
        }
    }
}
