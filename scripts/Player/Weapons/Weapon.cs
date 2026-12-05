using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Base weapon: fires automatically while it is the active weapon, and respects its cooldown.
/// The cooldown runs even while the weapon is inactive, so switching never resets it.
/// All values are exported so balancing needs no code change.
/// Story 017: jedes Verhalten ist eine eigene Unterklasse (design/waffen-konzept.md, Abschnitt 3),
/// sie überschreibt <see cref="TryFire"/> und zeichnet sich in <c>_Draw</c> selbst.
/// Story 029: die gekauften Skilltree-Knoten (design/upgrade-konzept.md, 2) kommen über <see cref="ApplySkills"/>,
/// Effekte einzelner Wahlen fragen <see cref="HasSkill"/>.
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

    /// <summary>
    /// Pixels of <see cref="Range"/> gained per upgrade level (Story 028). The range choice of the skill tree
    /// multiplies it, like it multiplies the base range.
    /// </summary>
    [Export]
    public float RangePerLevel { get; set; }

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

    /// <summary>True when the ultimate node of this weapon's skill tree is bought, so a level-up may offer the ultimate.</summary>
    public bool IsUltimateUnlocked => _skills.Length >= SkillTree.UltimateNode;

    /// <summary>
    /// The seconds between two attacks with the cooldown choice of the skill tree, never below
    /// <see cref="MinCooldown"/>. A running buff shortens it further.
    /// </summary>
    public double EffectiveCooldown => Mathf.Max(MinCooldown, Cooldown * _skillCooldownFactor);

    /// <summary>Seconds the skill tree adds to a lasting effect (laptop zone, coffee buff).</summary>
    protected double SkillDurationBonus { get; private set; }

    /// <summary>
    /// True when node <paramref name="node"/> (1 to <see cref="SkillTree.NodeCount"/>) was bought with this side.
    /// </summary>
    /// <example><c>bool secondPen = HasSkill(2, SkillSide.A);</c></example>
    public bool HasSkill(int node, SkillSide side)
    {
        return node >= 1 && node <= _skills.Length && _skills[node - 1] == side;
    }

    /// <summary>
    /// Takes over the bought skill tree nodes and applies their plain values. The <see cref="WeaponInventory"/>
    /// calls this exactly once, when the weapon enters it.
    /// </summary>
    /// <param name="tree">Tree of this weapon. May be null when nothing is bought.</param>
    /// <param name="bought">Bought sides in node order.</param>
    public void ApplySkills(WeaponSkillTree tree, IReadOnlyList<SkillSide> bought)
    {
        _skills = bought.ToArray();
        _symbols = new Texture2D[_skills.Length];
        for (int node = 1; node <= _skills.Length; node++)
        {
            SkillChoice choice = tree.GetChoice(node, _skills[node - 1]);
            _symbols[node - 1] = choice.Symbol;
            switch (choice.Stat)
            {
                case SkillStat.Damage:
                    _skillDamageFactor += choice.Value;
                    break;
                case SkillStat.Cooldown:
                    _skillCooldownFactor -= choice.Value;
                    break;
                case SkillStat.Range:
                    Range *= 1.0f + choice.Value;
                    _skillRangeFactor *= 1.0f + choice.Value;
                    break;
                case SkillStat.Duration:
                    SkillDurationBonus += choice.Value;
                    break;
            }
        }
    }

    /// <summary>Raises the level by one: more damage, shorter cooldown, more range. Does nothing on the maximum level.</summary>
    public void LevelUp()
    {
        if (IsMaxLevel)
        {
            return;
        }

        Level++;
        Damage += DamagePerLevel;
        Range += RangePerLevel * _skillRangeFactor;
        Cooldown = Mathf.Max(MinCooldown, Cooldown - CooldownReductionPerLevel);
    }

    /// <summary>
    /// Applies the ultimate upgrade once the weapon is on its maximum level and its skill tree unlocked the ultimate
    /// (<see cref="IsUltimateUnlocked"/>). Does nothing otherwise.
    /// </summary>
    public void ApplyUltimate()
    {
        if (!IsMaxLevel || !IsUltimateUnlocked || HasUltimate)
        {
            return;
        }

        HasUltimate = true;
        Damage = Mathf.RoundToInt(Damage * UltimateDamageMultiplier);
        Range *= UltimateRangeMultiplier;
    }

    // Nur Aussehen der Skill-Symbole.
    private const double PlayerSymbolSeconds = 0.7;
    private const double EnemySymbolSeconds = 0.5;
    private const float EnemySymbolScale = 0.75f;
    private const float EnemySymbolGap = 10.0f;
    private const float SymbolSideOffset = 18.0f;

    /// <summary>Symbol der gekauften Wahl dieses Knotens, oder null.</summary>
    protected Texture2D GetSkillSymbol(int node) => node >= 1 && node <= _symbols.Length ? _symbols[node - 1] : null;

    /// <summary>
    /// Zeigt kurz das Symbol der Wahl über dem Spieler, Knoten 2 links und Knoten 3 rechts. Nur Anzeige.
    /// </summary>
    protected void ShowSkillAbovePlayer(int node, float lift = 76.0f, double seconds = PlayerSymbolSeconds)
    {
        var position = new Vector2(node == 2 ? -SymbolSideOffset : SymbolSideOffset, -lift);
        SkillSymbol.Show(this, $"{WeaponName}{node}", GetSkillSymbol(node), position, seconds);
    }

    /// <summary>Zeigt kurz das kleine Symbol der Wahl über einem getroffenen Gegner. Nur Anzeige.</summary>
    protected void ShowSkillOnEnemy(Node2D enemy, int node)
    {
        float radius = enemy is Enemy body ? body.BodyRadiusCached : 0.0f;
        var position = new Vector2((node == 2 ? -0.5f : 0.5f) * SymbolSideOffset, -radius - EnemySymbolGap);
        SkillSymbol.Show(enemy, $"{WeaponName}{node}", GetSkillSymbol(node), position, EnemySymbolSeconds,
            EnemySymbolScale);
    }

    private Texture2D[] _symbols = System.Array.Empty<Texture2D>();
    private SkillSide[] _skills = System.Array.Empty<SkillSide>();
    private float _skillDamageFactor = 1.0f;
    private float _skillCooldownFactor = 1.0f;
    private float _skillRangeFactor = 1.0f;
    private PlayerStats _stats;
    private double _cooldownLeft;
    private double _sinceShot;
    private double _flashLeft;

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        _cooldownLeft -= delta;
        _sinceShot += delta;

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
            _cooldownLeft = EffectiveCooldown * factor;
            _sinceShot = 0;
        }
    }

    /// <summary>
    /// Verkürzt den laufenden Cooldown. Zwischen zwei Angriffen bleiben dabei mindestens
    /// <see cref="MinCooldown"/> Sekunden; ohne laufenden Cooldown passiert nichts.
    /// </summary>
    /// <param name="seconds">So viele Sekunden früher ist die Waffe bereit.</param>
    protected void ReduceCooldown(double seconds)
    {
        if (_cooldownLeft <= 0)
        {
            return;
        }

        double shortened = Mathf.Max(_cooldownLeft - seconds, MinCooldown - _sinceShot);
        _cooldownLeft = Mathf.Min(_cooldownLeft, shortened);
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
    /// Hit damage with the skill tree's damage choice, the player's damage multiplier and crit. The result is
    /// rounded once, at the end. Without a player only the damage choice counts.
    /// </summary>
    protected int RollHitDamage()
    {
        return Stats?.RollDamage(Damage, _skillDamageFactor) ?? Mathf.RoundToInt(Damage * _skillDamageFactor);
    }

    /// <summary>Same as <see cref="RollHitDamage()"/> with a sure crit when <paramref name="forceCrit"/> is true.</summary>
    protected int RollHitDamage(bool forceCrit)
    {
        // A roll below every crit chance is always a crit.
        return forceCrit && Stats != null
            ? Stats.ResolveDamage(Damage, float.MinValue, _skillDamageFactor)
            : RollHitDamage();
    }

    /// <summary>The weapon's damage with all factors but never a crit, for effects based on the weapon damage.</summary>
    protected int HitDamageWithoutCrit()
    {
        // A roll above every crit chance is never a crit.
        return Stats?.ResolveDamage(Damage, float.MaxValue, _skillDamageFactor)
            ?? Mathf.RoundToInt(Damage * _skillDamageFactor);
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
