using System.Collections.Generic;
using Godot;

/// <summary>
/// Story 014: the field a <see cref="CalculatorWeapon"/> with its ultimate leaves behind after a pulse.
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

    // Look only.
    private const float FillAlpha = 0.14f;
    private const float OutlineAlpha = 0.85f;
    private const float OutlineWidth = 3.0f;
    private const int OutlineSegments = 64;
    private const int SymbolCount = 14;
    private const float SymbolScale = 1.6f;
    private const float SymbolSpread = 0.85f;
    private const float SymbolRise = 20.0f;
    private const float SymbolCyclesPerSecond = 1.1f;
    // Irrational steps spread the symbols evenly without random numbers.
    private const float GoldenAngle = 2.39996f;
    private const float PhaseStep = 0.618f;

    /// <summary>Radius in pixels.</summary>
    public float Radius { get; init; }

    /// <summary>Seconds the field stays.</summary>
    public double Duration { get; init; }

    /// <summary>Seconds between two damage ticks. Must be above 0. The first tick comes after one interval.</summary>
    public double TickInterval { get; init; }

    /// <summary>Damage of one tick to each enemy inside the field.</summary>
    public int TickDamage { get; init; }

    /// <summary>Math symbols floating in the field, used in turn. Null or empty = none.</summary>
    public IReadOnlyList<Texture2D> SymbolTextures { get; init; }

    private double _elapsed;
    private int _ticksDone;

    /// <inheritdoc/>
    public override void _Ready()
    {
        ZIndex = FieldZ;
        TextureFilter = WeaponArt.Filter;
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

        // The symbols float.
        QueueRedraw();
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        // Filled, to tell it apart from the pulse ring.
        DrawCircle(Vector2.Zero, Radius, new Color(CalculatorWeapon.PulseColor, FillAlpha));
        DrawArc(Vector2.Zero, Radius, 0.0f, Mathf.Tau, OutlineSegments,
            new Color(CalculatorWeapon.PulseColor, OutlineAlpha), OutlineWidth);

        if (SymbolTextures == null || SymbolTextures.Count == 0)
        {
            return;
        }

        // Each symbol rises, fades in and out, and starts again.
        for (int i = 0; i < SymbolCount; i++)
        {
            float distance = Radius * SymbolSpread * Mathf.Sqrt((i + 0.5f) / SymbolCount);
            float rise = Mathf.PosMod((float)_elapsed * SymbolCyclesPerSecond + i * PhaseStep, 1.0f);
            Vector2 center = Vector2.FromAngle(i * GoldenAngle) * distance + new Vector2(0.0f, (0.5f - rise) * SymbolRise);
            WeaponArt.DrawCentered(this, SymbolTextures[i % SymbolTextures.Count], center,
                Mathf.Sin(rise * Mathf.Pi), SymbolScale);
        }
    }
}
