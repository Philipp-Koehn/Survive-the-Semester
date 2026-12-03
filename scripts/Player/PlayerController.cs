using Godot;

/// <summary>
/// Top-down player body. Moves in 8 directions from the move_* input actions at a constant speed,
/// reduced while a slow is active (<see cref="ApplySlow"/>). A buff (<see cref="PlayerStats.ApplyBuff"/>)
/// can raise the speed and block slows.
/// Diagonal input is normalized, and the body stops the same frame no key is held.
/// </summary>
/// <example>
/// Instance PlayerController.tscn in a scene; tune <see cref="MoveSpeed"/> in the Inspector.
/// </example>
public partial class PlayerController : CharacterBody2D
{
    /// <summary>Movement speed in pixels per second.</summary>
    [Export]
    public float MoveSpeed { get; set; } = 300.0f;

    /// <summary>Health, shield, damage and crit values of the player.</summary>
    public PlayerStats Stats { get; private set; }

    private float _slowFactor = 1f;
    private double _slowLeft;

    /// <inheritdoc/>
    public override void _Ready()
    {
        // Gegner finden den Spieler über diese Group (siehe docs/gegner-ki.md).
        AddToGroup("player");
        Stats = GetNode<PlayerStats>("PlayerStats");
    }

    /// <summary>Enemies call this on contact (see docs/gegner-ki.md). Forwards to <see cref="PlayerStats.TakeDamage"/>.</summary>
    /// <param name="amount">Damage the enemy deals.</param>
    public void TakeDamage(int amount)
    {
        Stats.TakeDamage(amount);
    }

    /// <summary>
    /// Slows the player for a while (the tiredness enemy). Slows do not stack: the strongest factor wins
    /// and the duration starts again. <see cref="MoveSpeed"/> stays unchanged.
    /// While <see cref="PlayerStats.IsSlowImmune"/> is true, slows have no effect and are dropped.
    /// </summary>
    /// <param name="factor">Share of the normal speed, 0.5 means half as fast.</param>
    /// <param name="duration">Seconds. Time paused does not count.</param>
    public void ApplySlow(float factor, double duration)
    {
        if (duration <= 0 || Stats.IsDead)
        {
            return;
        }

        factor = Mathf.Clamp(factor, 0f, 1f);
        _slowFactor = _slowLeft > 0 ? Mathf.Min(_slowFactor, factor) : factor;
        _slowLeft = duration;
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        // Immunity (coffee ultimate) also ends a slow that was already running.
        if (Stats.IsSlowImmune)
        {
            _slowLeft = 0;
        }

        float speedFactor = 1f;
        if (_slowLeft > 0)
        {
            speedFactor = _slowFactor;
            _slowLeft -= delta;
        }

        // GetVector returns a vector of length <= 1, so diagonals are not faster.
        Vector2 direction = Input.GetVector("move_left", "move_right", "move_up", "move_down");
        Velocity = direction * MoveSpeed * speedFactor * Stats.BuffMoveSpeedFactor;
        MoveAndSlide();
    }
}
