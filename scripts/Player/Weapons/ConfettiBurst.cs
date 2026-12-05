using System.Collections.Generic;
using Godot;

/// <summary>
/// Story 018/025: Anzeige einer Locher-Salve. Der orange Kegel leuchtet kurz auf und bunte Schnipsel
/// fliegen nach außen; die zweite Salve der Ultimate ist heller. Macht selbst nichts, den Schaden hat die Waffe schon ausgeteilt. Als Kind der
/// Waffe steht sie in der Level-Up-Pause still.
/// </summary>
public partial class ConfettiBurst : Node2D
{
    // Über Gegnern, damit die Schnipsel zu sehen sind.
    private const int ConfettiZ = 5;
    private const int ArcSteps = 12;
    private const float PieceSize = 7.0f;
    private const float ConeAlpha = 0.28f;
    private const float BrightConeAlpha = 0.5f;
    private const float BrightEdgeWidth = 5.0f;
    private const float BrightPieceScale = 1.4f;
    private static readonly Color ConeColor = new(1.0f, 0.55f, 0.08f);
    private static readonly Color BrightConeColor = new(1.0f, 0.78f, 0.22f);
    private static readonly Color BrightEdgeColor = new(1.0f, 0.95f, 0.7f);
    // Großauftrag: deutlich größere Schnipsel, sonst wie eine normale Salve (Rot bleibt Gefahren vorbehalten).
    private const float BulkPieceScale = 2.4f;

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

    /// <summary>So viele Sekunden bleibt die Anzeige.</summary>
    public double Duration { get; init; }

    /// <summary>Anzahl der Schnipsel.</summary>
    public int PieceCount { get; init; }

    /// <summary>Bilder der Schnipsel, reihum verwendet. Leer = bunte Quadrate.</summary>
    public IReadOnlyList<Texture2D> PieceTextures { get; init; }

    /// <summary>Hellere Salve mit Rand und größeren Schnipseln (zweite Salve der Doppellochung).</summary>
    public bool IsBright { get; init; }

    /// <summary>Deutlich größere Schnipsel: verstärkte Salve des Großauftrags (Story 029).</summary>
    public bool IsBulkOrder { get; init; }

    // Ziel jedes Schnipsels, relativ zur Salve.
    private Vector2[] _targets;
    private double _elapsed;

    /// <inheritdoc/>
    public override void _Ready()
    {
        ZIndex = ConfettiZ;
        TextureFilter = WeaponArt.Filter;
        _targets = new Vector2[Mathf.Max(0, PieceCount)];
        for (int i = 0; i < _targets.Length; i++)
        {
            float angle = (float)GD.RandRange(-HalfAngle, HalfAngle);
            _targets[i] = Direction.Rotated(angle) * (Radius * (float)GD.RandRange(0.35, 1.0));
        }
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        _elapsed += delta;
        if (_elapsed >= Duration)
        {
            QueueFree();
            return;
        }

        QueueRedraw();
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        float progress = (float)(_elapsed / Duration);

        var cone = new Vector2[ArcSteps + 2];
        for (int i = 0; i <= ArcSteps; i++)
        {
            float angle = Mathf.Lerp(-HalfAngle, HalfAngle, (float)i / ArcSteps);
            cone[i + 1] = Direction.Rotated(angle) * Radius;
        }

        float fade = 1.0f - progress;
        Color fill = IsBright ? BrightConeColor : ConeColor;
        DrawColoredPolygon(cone, new Color(fill, (IsBright ? BrightConeAlpha : ConeAlpha) * fade));
        if (IsBright)
        {
            var edge = new Color(BrightEdgeColor, fade);
            float angle = Direction.Angle();
            DrawArc(Vector2.Zero, Radius - BrightEdgeWidth / 2.0f, angle - HalfAngle, angle + HalfAngle, ArcSteps * 2,
                edge, BrightEdgeWidth);
            DrawLine(Vector2.Zero, cone[1], edge, BrightEdgeWidth / 2.0f);
            DrawLine(Vector2.Zero, cone[^1], edge, BrightEdgeWidth / 2.0f);
        }

        // Schnell raus, dann langsamer.
        float travel = 1.0f - (1.0f - progress) * (1.0f - progress);
        float pieceScale = IsBulkOrder ? BulkPieceScale : IsBright ? BrightPieceScale : 1.0f;
        for (int i = 0; i < _targets.Length; i++)
        {
            if (PieceTextures != null && PieceTextures.Count > 0)
            {
                WeaponArt.DrawCentered(this, PieceTextures[i % PieceTextures.Count], _targets[i] * travel,
                    scale: pieceScale);
                continue;
            }

            var size = new Vector2(PieceSize, PieceSize) * pieceScale;
            DrawRect(new Rect2(_targets[i] * travel - size / 2.0f, size), PieceColors[i % PieceColors.Length]);
        }
    }
}
