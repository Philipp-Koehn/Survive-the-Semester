using Godot;

/// <summary>
/// The player's health, shield, damage and crit values.
/// Incoming damage is taken from the shield first, then from the health.
/// All values are exported so balancing needs no code change, and upgrades can change them at runtime.
/// </summary>
/// <example>
/// Enemies call <c>PlayerController.TakeDamage</c>, which forwards to <see cref="TakeDamage"/>.
/// Weapons call <see cref="RollDamage"/> to get their hit damage.
/// </example>
public partial class PlayerStats : Node
{
    /// <summary>Raised once when health reaches 0.</summary>
    [Signal]
    public delegate void DiedEventHandler();

    /// <summary>Raised whenever health, shield or their maximum changed (for the HUD).</summary>
    [Signal]
    public delegate void VitalsChangedEventHandler();

    /// <summary>Health at the start of a run.</summary>
    [Export]
    public int MaxHealth { get; set; } = 100;

    /// <summary>Shield at the start of a run. It absorbs damage before the health does.</summary>
    [Export]
    public int MaxShield { get; set; } = 25;

    /// <summary>Multiplies the damage of every weapon. 1.0 means no change.</summary>
    [Export]
    public float DamageMultiplier { get; set; } = 1.0f;

    /// <summary>Chance of a critical hit, from 0 (never) to 1 (always).</summary>
    [Export(PropertyHint.Range, "0,1,0.01")]
    public float CritChance { get; set; } = 0.1f;

    /// <summary>Damage multiplier of a critical hit.</summary>
    [Export]
    public float CritMultiplier { get; set; } = 2.0f;

    /// <summary>Current health, never below 0.</summary>
    public int Health { get; private set; }

    /// <summary>Current shield, never below 0.</summary>
    public int Shield { get; private set; }

    /// <summary>True once health has reached 0.</summary>
    public bool IsDead => Health <= 0;

    /// <summary>Seconds left of the temporary buff (story 018, coffee), 0 without one. Time paused does not count.</summary>
    public double BuffTimeLeft { get; private set; }

    /// <summary>True while a temporary buff runs.</summary>
    public bool IsBuffActive => BuffTimeLeft > 0;

    /// <summary>Factor on attack cooldowns that begin now. 1.0 without a buff.</summary>
    public float BuffCooldownFactor => IsBuffActive ? _buffCooldownFactor : 1.0f;

    /// <summary>Factor on the movement speed. 1.0 without a buff.</summary>
    public float BuffMoveSpeedFactor => IsBuffActive ? _buffMoveSpeedFactor : 1.0f;

    /// <summary>True while a buff protects against slows.</summary>
    public bool IsSlowImmune => IsBuffActive && _buffSlowImmune;

    private float _buffDamageFactor = 1.0f;
    private float _buffCooldownFactor = 1.0f;
    private float _buffMoveSpeedFactor = 1.0f;
    private bool _buffSlowImmune;
    private float _buffCritBonus;
    private float _buffDamageTakenFactor = 1.0f;

    /// <inheritdoc/>
    public override void _Ready()
    {
        Health = MaxHealth;
        Shield = MaxShield;
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        // Pausable, so the buff stands still during the level-up choice.
        if (BuffTimeLeft > 0)
        {
            BuffTimeLeft = Mathf.Max(0.0, BuffTimeLeft - delta);
        }
    }

    /// <summary>
    /// Starts a temporary buff. It never stacks: a new call replaces the running buff. The permanent values
    /// (<see cref="DamageMultiplier"/> and so on) stay unchanged. Ignored for a dead player.
    /// </summary>
    /// <param name="duration">Seconds.</param>
    /// <param name="damageFactor">Factor on the damage of every hit rolled during the buff.</param>
    /// <param name="cooldownFactor">Factor on attack cooldowns that begin during the buff.</param>
    /// <param name="moveSpeedFactor">Factor on the movement speed.</param>
    /// <param name="slowImmune">True: the player cannot be slowed while the buff runs.</param>
    public void ApplyBuff(double duration, float damageFactor, float cooldownFactor, float moveSpeedFactor, bool slowImmune)
    {
        if (duration <= 0 || IsDead)
        {
            return;
        }

        BuffTimeLeft = duration;
        _buffDamageFactor = damageFactor;
        _buffCooldownFactor = cooldownFactor;
        _buffMoveSpeedFactor = moveSpeedFactor;
        _buffSlowImmune = slowImmune;
        _buffCritBonus = 0.0f;
        _buffDamageTakenFactor = 1.0f;
    }

    /// <summary>
    /// Extra effects of the running buff (story 029, coffee: Wachmacher and Thermobecher). Call after
    /// <see cref="ApplyBuff"/>, which clears them. They end with the buff.
    /// </summary>
    /// <param name="critBonus">Added to <see cref="CritChance"/> while the buff runs.</param>
    /// <param name="damageTakenFactor">Factor on incoming damage while the buff runs.</param>
    public void SetBuffExtras(float critBonus, float damageTakenFactor)
    {
        _buffCritBonus = critBonus;
        _buffDamageTakenFactor = damageTakenFactor;
    }

    /// <summary>
    /// Takes damage from the shield first, then from the health. A buff may reduce it first, a hit still
    /// deals at least 1. Emits <see cref="Died"/> once when the health reaches 0. Zero or negative damage and damage to a dead player are ignored.
    /// </summary>
    /// <param name="amount">Damage to take.</param>
    public void TakeDamage(int amount)
    {
        if (amount <= 0 || IsDead)
        {
            return;
        }

        if (IsBuffActive && _buffDamageTakenFactor < 1.0f)
        {
            amount = Mathf.Max(1, Mathf.RoundToInt(amount * _buffDamageTakenFactor));
        }

        int absorbed = Mathf.Min(Shield, amount);
        Shield -= absorbed;
        Health = Mathf.Max(0, Health - (amount - absorbed));
        EmitSignal(SignalName.VitalsChanged);

        GD.Print($"Spieler getroffen! Schaden: {amount}, Schild: {Shield}/{MaxShield}, Leben: {Health}/{MaxHealth}");

        if (IsDead)
        {
            GD.Print("Spieler ist gestorben.");
            EmitSignal(SignalName.Died);
        }
    }

    /// <summary>
    /// Restores health, at most up to <see cref="MaxHealth"/>. Zero or negative amounts and a dead player are ignored.
    /// </summary>
    /// <param name="amount">Health to restore.</param>
    public void Heal(int amount)
    {
        if (amount <= 0 || IsDead)
        {
            return;
        }

        Health = Mathf.Min(MaxHealth, Health + amount);
        EmitSignal(SignalName.VitalsChanged);
    }

    /// <summary>
    /// Restores shield, at most up to <see cref="MaxShield"/>. Zero or negative amounts and a dead player are ignored.
    /// </summary>
    /// <param name="amount">Shield to restore.</param>
    public void RestoreShield(int amount)
    {
        if (amount <= 0 || IsDead)
        {
            return;
        }

        Shield = Mathf.Min(MaxShield, Shield + amount);
        EmitSignal(SignalName.VitalsChanged);
    }

    /// <summary>
    /// Applies the permanent passive upgrades (story 008). Call once at the start of a run:
    /// raises the max health and refills the health to it.
    /// </summary>
    /// <param name="maxHealthBonus">Added to <see cref="MaxHealth"/>.</param>
    /// <param name="damageBonus">Added to <see cref="DamageMultiplier"/>.</param>
    /// <param name="critBonus">Added to <see cref="CritChance"/>, capped at 1.</param>
    public void ApplyPassiveBonuses(int maxHealthBonus, float damageBonus, float critBonus)
    {
        MaxHealth += maxHealthBonus;
        Health = MaxHealth;
        DamageMultiplier += damageBonus;
        CritChance = Mathf.Min(1f, CritChance + critBonus);
        EmitSignal(SignalName.VitalsChanged);
    }

    /// <summary>
    /// Returns the damage of one hit for <paramref name="baseDamage"/>, with the damage multiplier,
    /// a running buff and a random crit.
    /// </summary>
    /// <param name="baseDamage">Damage of the weapon.</param>
    /// <param name="weaponFactor">Factor of this weapon alone, for example its skill tree. Applied before rounding.</param>
    public int RollDamage(int baseDamage, float weaponFactor = 1.0f)
    {
        return ResolveDamage(baseDamage, GD.Randf(), weaponFactor);
    }

    /// <summary>
    /// Same as <see cref="RollDamage"/> with the crit roll given: a roll below <see cref="CritChance"/> is a crit.
    /// </summary>
    /// <param name="baseDamage">Damage of the weapon.</param>
    /// <param name="critRoll">A random value from 0 to 1.</param>
    /// <param name="weaponFactor">Factor of this weapon alone. Applied before rounding.</param>
    public int ResolveDamage(int baseDamage, float critRoll, float weaponFactor = 1.0f)
    {
        float damage = baseDamage * weaponFactor * DamageMultiplier * (IsBuffActive ? _buffDamageFactor : 1.0f);
        if (critRoll < CritChance + (IsBuffActive ? _buffCritBonus : 0.0f))
        {
            damage *= CritMultiplier;
        }

        return Mathf.RoundToInt(damage);
    }
}
