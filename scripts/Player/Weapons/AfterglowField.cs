using Godot;

/// <summary>
/// Story 014: the field an area weapon with <see cref="UltimateEffect.Afterglow"/> leaves behind after a pulse.
/// It damages every enemy inside its radius once per tick and removes itself when its duration is over.
/// The weapon sets all values; they are exported there.
/// </summary>
/// <example>
/// <c>AddChild(new AfterglowField { TopLevel = true, Position = GlobalPosition, Radius = 180, Duration = 1.0,
/// TickInterval = 0.5, TickDamage = 6 });</c>
/// </example>
public partial class AfterglowField : Node2D
{
    // Absorbs the rounding error of summed frame deltas, so the tick at the very end is not lost.
    private const double TimeTolerance = 1e-6;

    // Above the arena floor, below the player and the enemies.
    private const int FieldZ = -5;

    /// <summary>Radius in pixels.</summary>
    public float Radius { get; init; }

    /// <summary>Seconds the field stays.</summary>
    public double Duration { get; init; }

    /// <summary>Seconds between two damage ticks. Must be above 0. The first tick comes after one interval.</summary>
    public double TickInterval { get; init; }

    /// <summary>Damage of one tick to each enemy inside the field.</summary>
    public int TickDamage { get; init; }

    private double _elapsed;
    private int _ticksDone;

    /// <inheritdoc/>
    public override void _Ready()
    {
        ZIndex = FieldZ;
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        _elapsed += delta;

        int ticksDue = (int)((Mathf.Min(_elapsed, Duration) + TimeTolerance) / TickInterval);
        for (; _ticksDone < ticksDue; _ticksDone++)
        {
            Weapon.DamageEnemies(GetTree(), position => GlobalPosition.DistanceTo(position) <= Radius, TickDamage);
        }

        if (_elapsed + TimeTolerance >= Duration)
        {
            QueueFree();
        }
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        // Cyan with an outline, to tell it apart from the yellow pulse.
        DrawCircle(Vector2.Zero, Radius, new Color(0.2f, 0.9f, 1.0f, 0.15f));
        DrawArc(Vector2.Zero, Radius, 0.0f, Mathf.Tau, 64, new Color(0.2f, 0.9f, 1.0f, 0.8f), 3.0f);
    }
}
