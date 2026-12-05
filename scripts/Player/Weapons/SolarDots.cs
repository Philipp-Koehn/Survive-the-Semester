using Godot;

/// <summary>
/// Story 033 (Solarzelle, Taschenrechner 3B): beim Nachladen des Schilds fliegen gelbe Punkte zum Spieler. Reine
/// Anzeige. Als Kind der Waffe folgt sie dem Spieler und steht in der Level-Up-Pause still. Es sind höchstens
/// <c>MaxVisible</c> Schwärme gleichzeitig da, weitere entfallen.
/// </summary>
/// <example>
/// <c>SolarDots.Spawn(weapon);</c>
/// </example>
public partial class SolarDots : Node2D
{
    // Nur Aussehen. Über Gegnern, damit die Punkte zu sehen sind.
    private const int DotsZ = 5;
    private const int MaxVisible = 3;
    private const double Seconds = 0.55;
    private const int DotCount = 8;
    private const float StartDistance = 80.0f;
    private const float DotSize = 4.0f;
    private const float Opacity = 0.85f;
    private const float FadeFraction = 0.3f;
    private const float AngleStep = 0.4f;
    private static readonly StringName Group = "solar_dots";
    private static readonly Color DotColor = new(1.0f, 0.9f, 0.2f);
    private static readonly Color DotEdgeColor = new(0.55f, 0.4f, 0.0f);

    private double _age;

    /// <summary>Lässt gelbe Punkte von außen zur Mitte von <paramref name="parent"/> fliegen. Über der Obergrenze passiert nichts.</summary>
    /// <param name="parent">Knoten (die Waffe), dessen Ursprung der Spieler ist.</param>
    public static void Spawn(Node parent)
    {
        if (parent.GetTree().GetNodeCountInGroup(Group) >= MaxVisible)
        {
            return;
        }

        var dots = new SolarDots { ZIndex = DotsZ };
        dots.AddToGroup(Group);
        parent.AddChild(dots);
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        _age += delta;
        if (_age >= Seconds)
        {
            QueueFree();
            return;
        }

        QueueRedraw();
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        float t = Mathf.Clamp((float)(_age / Seconds), 0.0f, 1.0f);
        // Langsam los, dann schneller; die Punkte blenden am Ziel aus.
        float distance = StartDistance * (1.0f - t * t);
        float alpha = Opacity * Mathf.Clamp((1.0f - t) / FadeFraction, 0.0f, 1.0f);
        var size = Vector2.One * DotSize;
        for (int i = 0; i < DotCount; i++)
        {
            Vector2 center = Vector2.FromAngle(Mathf.Tau * i / DotCount + AngleStep * (i % 2)) * distance;
            DrawRect(new Rect2(center - size / 2.0f - Vector2.One, size + Vector2.One * 2.0f),
                new Color(DotEdgeColor, alpha));
            DrawRect(new Rect2(center - size / 2.0f, size), new Color(DotColor, alpha));
        }
    }
}
