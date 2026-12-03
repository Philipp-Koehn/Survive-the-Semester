using System;
using Godot;

/// <summary>
/// Story 024: ein Projektil, das seinem Ziel folgt und beim Einschlag <see cref="Impact"/> aufruft.
/// Stirbt das Ziel unterwegs, fliegt es zur letzten Position. Die Unterklasse zeichnet sich selbst.
/// Als Kind der Waffe steht es in der Level-Up-Pause still und fliegt nach einem Waffenwechsel weiter.
/// </summary>
public abstract partial class HomingProjectile : Node2D
{
    // Über Gegnern, damit das Projektil zu sehen ist.
    private const int ProjectileZ = 5;

    /// <summary>Flugtempo in Pixeln pro Sekunde.</summary>
    public float Speed { get; init; }

    /// <summary>Abstand zum Zielpunkt, ab dem das Projektil einschlägt.</summary>
    public float HitRadius { get; init; }

    /// <summary>Das verfolgte Ziel.</summary>
    public Node2D Target { get; init; }

    /// <summary>
    /// Wird beim Einschlag aufgerufen: mit dem Ziel, oder null, wenn es nicht mehr da ist, und mit der
    /// Weltposition des Einschlags.
    /// </summary>
    public Action<Node2D, Vector2> Impact { get; init; }

    /// <summary>Flugrichtung, Länge 1.</summary>
    protected Vector2 Direction { get; set; } = Vector2.Right;

    /// <summary>Sekunden seit dem Abschuss.</summary>
    protected double Age { get; private set; }

    private Vector2 _aimPoint;

    /// <inheritdoc/>
    public override void _Ready()
    {
        ZIndex = ProjectileZ;
        if (Target != null)
        {
            _aimPoint = Target.GlobalPosition;
            Turn(_aimPoint);
        }
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        Age += delta;
        Advance(Speed * (float)delta);
        QueueRedraw();
    }

    /// <summary>Bewegt das Projektil um <paramref name="step"/> Pixel und lässt es gegebenenfalls einschlagen.</summary>
    protected virtual void Advance(float step)
    {
        bool alive = IsInstanceValid(Target) && !Target.IsQueuedForDeletion();
        if (alive)
        {
            _aimPoint = Target.GlobalPosition;
        }

        Turn(_aimPoint);

        if (GlobalPosition.DistanceTo(_aimPoint) > step + HitRadius)
        {
            GlobalPosition += Direction * step;
            return;
        }

        GlobalPosition = _aimPoint;
        Impact?.Invoke(alive ? Target : null, _aimPoint);
        QueueFree();
    }

    // Steht der Punkt genau auf dem Projektil, bleibt die alte Richtung.
    private void Turn(Vector2 point)
    {
        Vector2 toPoint = GlobalPosition.DirectionTo(point);
        if (!toPoint.IsZeroApprox())
        {
            Direction = toPoint;
        }
    }
}
