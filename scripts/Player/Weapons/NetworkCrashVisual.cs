using System.Collections.Generic;
using Godot;

/// <summary>
/// Story 017: Platzhalter-Anzeige für den Sprung des Absturzes. Zeigt kurz den Umkreis um das Ziel und
/// eine Linie zu jedem übersprungenen Gegner. Macht selbst nichts, die Wirkung hat die Waffe schon
/// ausgelöst. Als Kind der Waffe steht sie in der Level-Up-Pause still.
/// </summary>
public partial class NetworkCrashVisual : Node2D
{
    /// <summary>Radius des Umkreises in Pixeln.</summary>
    public float Radius { get; init; }

    /// <summary>So viele Sekunden bleibt die Anzeige.</summary>
    public double Duration { get; init; }

    /// <summary>Weltpositionen der übersprungenen Gegner im Moment des Treffers.</summary>
    public IReadOnlyList<Vector2> LinkedPositions { get; init; }

    private double _elapsed;

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        _elapsed += delta;
        if (_elapsed >= Duration)
        {
            QueueFree();
        }
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        DrawArc(Vector2.Zero, Radius, 0.0f, Mathf.Tau, 64, FreezeEffect.CrashColor, 3.0f);
        foreach (Vector2 linked in LinkedPositions)
        {
            DrawLine(Vector2.Zero, linked - Position, FreezeEffect.CrashColor, 3.0f);
        }
    }
}
