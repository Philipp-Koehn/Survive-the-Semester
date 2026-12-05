using System.Collections.Generic;
using Godot;

/// <summary>
/// Story 029, Konfettiregen (design/upgrade-konzept.md, 2.4): das liegen gebliebene Konfetti einer
/// Locher-Salve. In festen Abständen nimmt jeder Gegner im Kegel Schaden. Als Kind der Waffe steht es in der
/// Level-Up-Pause still und liegt nach einem Waffenwechsel weiter.
/// </summary>
public partial class ConfettiField : Node2D
{
    // Nur Aussehen.
    private const float PieceSize = 6.0f;
    private const float FillAlpha = 0.14f;
    private const int ArcSteps = 12;
    private static readonly Color FillColor = new(1.0f, 0.55f, 0.08f);

    private static readonly Color[] PieceColors =
    {
        new(1.0f, 0.3f, 0.5f), new(0.3f, 0.9f, 0.4f), new(1.0f, 0.85f, 0.2f), new(0.4f, 0.7f, 1.0f), Colors.White,
    };

    /// <summary>Richtung der Kegelmitte (Länge 1).</summary>
    public Vector2 Direction { get; init; }

    /// <summary>Länge des Kegels in Pixeln.</summary>
    public float Radius { get; init; }

    /// <summary>Halber Öffnungswinkel im Bogenmaß.</summary>
    public float HalfAngle { get; init; }

    /// <summary>Schaden je Tick.</summary>
    public int Damage { get; init; }

    /// <summary>Sekunden zwischen zwei Ticks.</summary>
    public double TickInterval { get; init; }

    /// <summary>Sekunden, die das Konfetti liegt.</summary>
    public double Duration { get; init; }

    /// <summary>Anzahl der Schnipsel.</summary>
    public int PieceCount { get; init; }

    /// <summary>Bilder der Schnipsel. Leer = bunte Quadrate.</summary>
    public IReadOnlyList<Texture2D> PieceTextures { get; init; }

    /// <summary>True für Gegner, die im Kegel stehen.</summary>
    public System.Predicate<Node2D> Covers { get; init; }

    // Konfettiregen (Aussehen): die Schnipsel rieseln kurz von oben auf ihren Platz, danach liegen sie still.
    private const float FallHeight = 60.0f;
    private const double FallSeconds = 0.4;
    private const double MaxFallDelay = 0.6;

    private Vector2[] _pieces;
    private double[] _delays;
    private double _age;
    private int _ticksLeft;
    private double _nextTickIn;

    /// <inheritdoc/>
    public override void _Ready()
    {
        TextureFilter = WeaponArt.Filter;
        _ticksLeft = Mathf.RoundToInt(Duration / TickInterval);
        _nextTickIn = TickInterval;
        _pieces = new Vector2[Mathf.Max(0, PieceCount)];
        _delays = new double[_pieces.Length];
        for (int i = 0; i < _pieces.Length; i++)
        {
            _delays[i] = GD.RandRange(0.0, MaxFallDelay);
            float angle = (float)GD.RandRange(-HalfAngle, HalfAngle);
            _pieces[i] = Direction.Rotated(angle) * (Radius * (float)GD.RandRange(0.2, 1.0));
        }
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        if (_age < MaxFallDelay + FallSeconds)
        {
            _age += delta;
            QueueRedraw();
        }

        _nextTickIn -= delta;
        if (_nextTickIn > 0)
        {
            return;
        }

        _nextTickIn += TickInterval;
        foreach (Node node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node is Node2D enemy && !enemy.IsQueuedForDeletion() && enemy.HasMethod("TakeDamage") && Covers(enemy))
            {
                enemy.Call("TakeDamage", Damage);
            }
        }

        if (--_ticksLeft <= 0)
        {
            QueueFree();
        }
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        var cone = new Vector2[ArcSteps + 2];
        for (int i = 0; i <= ArcSteps; i++)
        {
            float angle = Mathf.Lerp(-HalfAngle, HalfAngle, (float)i / ArcSteps);
            cone[i + 1] = Direction.Rotated(angle) * Radius;
        }

        DrawColoredPolygon(cone, new Color(FillColor, FillAlpha));
        for (int i = 0; i < _pieces.Length; i++)
        {
            // Vor dem Start unsichtbar, dann von oben herab (schneller werdend), dann am Platz.
            float fall = Mathf.Clamp((float)((_age - _delays[i]) / FallSeconds), 0.0f, 1.0f);
            if (_age < _delays[i])
            {
                continue;
            }

            Vector2 spot = _pieces[i] + Vector2.Up * (FallHeight * (1.0f - fall * fall));
            if (PieceTextures != null && PieceTextures.Count > 0)
            {
                WeaponArt.DrawCentered(this, PieceTextures[i % PieceTextures.Count], spot);
                continue;
            }

            var size = new Vector2(PieceSize, PieceSize);
            DrawRect(new Rect2(spot - size / 2.0f, size), PieceColors[i % PieceColors.Length]);
        }
    }
}
