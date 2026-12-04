using Godot;

/// <summary>
/// Base weapon: fires automatically while it is the active weapon, and respects its cooldown.
/// The cooldown runs even while the weapon is inactive, so switching never resets it.
/// All values are exported so balancing needs no code change.
/// Story 017: jedes Verhalten ist eine eigene Unterklasse (design/waffen-konzept.md, Abschnitt 3),
/// sie überschreibt <see cref="TryFire"/> und zeichnet sich in <c>_Draw</c> selbst.
/// </summary>
/// <example>
/// Add a weapon scene under <see cref="WeaponInventory"/>; the inventory sets <see cref="IsActive"/>.
/// </example>
public abstract partial class Weapon : Node2D
{
    private const double ShotFlashSeconds = 0.08;

    /// <summary>Display name of the weapon.</summary>
    [Export]
    public string WeaponName { get; set; } = "Stift";

    /// <summary>Icon shown in the HUD, the level-up choice and the shop (story 025).</summary>
    [Export]
    public Texture2D Icon { get; set; }

    /// <summary>Damage dealt per hit.</summary>
    [Export]
    public int Damage { get; set; } = 5;

    /// <summary>Seconds between two shots.</summary>
    [Export]
    public double Cooldown { get; set; } = 0.6;

    /// <summary>Maximum distance to a target in pixels.</summary>
    [Export]
    public float Range { get; set; } = 250.0f;

    /// <summary>Highest upgrade level. A weapon starts on level 1.</summary>
    [Export]
    public int MaxLevel { get; set; } = 4;

    /// <summary>Extra damage gained per upgrade level.</summary>
    [Export]
    public int DamagePerLevel { get; set; } = 2;

    /// <summary>Seconds taken off the cooldown per upgrade level.</summary>
    [Export]
    public double CooldownReductionPerLevel { get; set; } = 0.05;

    /// <summary>The cooldown never drops below this many seconds.</summary>
    [Export]
    public double MinCooldown { get; set; } = 0.15;

    /// <summary>Damage multiplier of the ultimate upgrade.</summary>
    [Export]
    public float UltimateDamageMultiplier { get; set; } = 2.0f;

    /// <summary>Range multiplier of the ultimate upgrade.</summary>
    [Export]
    public float UltimateRangeMultiplier { get; set; } = 1.5f;

    /// <summary>Current upgrade level, from 1 to <see cref="MaxLevel"/>.</summary>
    public int Level { get; private set; } = 1;

    /// <summary>True once the ultimate upgrade has been applied.</summary>
    public bool HasUltimate { get; private set; }

    /// <summary>True when no normal upgrade is left.</summary>
    public bool IsMaxLevel => Level >= MaxLevel;

    /// <summary>True while this weapon is the one the player currently uses. Set by <see cref="WeaponInventory"/>.</summary>
    public bool IsActive { get; set; }

    /// <summary>Seconds until the next attack is possible, 0 when ready (for the HUD).</summary>
    public double CooldownLeft => Mathf.Max(0.0, _cooldownLeft);

    /// <summary>Raises the level by one: more damage, shorter cooldown. Does nothing on the maximum level.</summary>
    public void LevelUp()
    {
        if (IsMaxLevel)
        {
            return;
        }

        Level++;
        Damage += DamagePerLevel;
        Cooldown = Mathf.Max(MinCooldown, Cooldown - CooldownReductionPerLevel);
    }

    /// <summary>Applies the ultimate upgrade once the weapon is on its maximum level.</summary>
    public void ApplyUltimate()
    {
        if (!IsMaxLevel || HasUltimate)
        {
            return;
        }

        HasUltimate = true;
        Damage = Mathf.RoundToInt(Damage * UltimateDamageMultiplier);
        Range *= UltimateRangeMultiplier;
    }

    private PlayerStats _stats;
    private double _cooldownLeft;
    private double _flashLeft;

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        _cooldownLeft -= delta;

        if (_flashLeft > 0)
        {
            _flashLeft -= delta;
            if (_flashLeft <= 0)
            {
                QueueRedraw();
            }
        }

        if (!IsActive || _cooldownLeft > 0)
        {
            return;
        }

        if (TryFire())
        {
            // Der Buff zählt nur für Cooldowns, die während des Buffs beginnen.
            float factor = UsesAttackCooldownBuff ? Stats?.BuffCooldownFactor ?? 1.0f : 1.0f;
            _cooldownLeft = Cooldown * factor;
        }
    }

    /// <summary>False, wenn der Cooldown dieser Waffe kein Angriffs-Cooldown ist und Buffs ihn nicht verkürzen.</summary>
    protected virtual bool UsesAttackCooldownBuff => true;

    /// <summary>Die Werte des Spielers, oder null ohne Spieler.</summary>
    protected PlayerStats Stats
    {
        get
        {
            if (_stats == null || !IsInstanceValid(_stats))
            {
                _stats = (GetTree().GetFirstNodeInGroup("player") as PlayerController)?.Stats;
            }

            return _stats;
        }
    }

    /// <summary>
    /// Ein Angriff der aktiven Waffe, sobald der Cooldown abgelaufen ist. Gibt false zurück, wenn es
    /// nichts zu treffen gibt; dann beginnt kein Cooldown.
    /// </summary>
    protected abstract bool TryFire();

    /// <summary>True, solange der kurze Schussblitz gezeichnet werden soll.</summary>
    protected bool IsFlashing => _flashLeft > 0;

    /// <summary>Startet den Schussblitz und zeichnet neu.</summary>
    protected void ShowFlash()
    {
        _flashLeft = ShotFlashSeconds;
        QueueRedraw();
    }

    /// <summary>
    /// Der nächste Gegner in Reichweite, oder null. Mit <paramref name="filter"/> zählen nur Gegner,
    /// für die er true liefert.
    /// </summary>
    protected Node2D FindNearestEnemy(System.Predicate<Node2D> filter = null)
    {
        Node2D nearest = null;
        float nearestDistance = Range;

        foreach (Node node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node is not Node2D enemy
                || !IsInstanceValid(enemy)
                || enemy.IsQueuedForDeletion()
                || (filter != null && !filter(enemy)))
            {
                continue;
            }

            float distance = GlobalPosition.DistanceTo(enemy.GlobalPosition);
            if (distance <= nearestDistance)
            {
                nearest = enemy;
                nearestDistance = distance;
            }
        }

        return nearest;
    }

    /// <summary>
    /// Hit damage with the player's damage multiplier and crit. Without a player it is the plain damage.
    /// </summary>
    protected int RollHitDamage()
    {
        return Stats?.RollDamage(Damage) ?? Damage;
    }

    // Damages every enemy whose position passes isHit, each one once.
    // Enemies expose TakeDamage(int); see docs/gegner-ki.md.
    internal static void DamageEnemies(SceneTree tree, System.Predicate<Vector2> isHit, int damage)
    {
        foreach (Node node in tree.GetNodesInGroup("enemies"))
        {
            if (node is Node2D enemy
                && IsInstanceValid(enemy)
                && !enemy.IsQueuedForDeletion()
                && isHit(enemy.GlobalPosition)
                && enemy.HasMethod("TakeDamage"))
            {
                enemy.Call("TakeDamage", damage);
            }
        }
    }
}
