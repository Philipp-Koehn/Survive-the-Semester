using System.Collections.Generic;
using Godot;

/// <summary>
/// Stift (design/waffen-konzept.md, 3.1): schießt auf den nächsten Gegner in Reichweite, der Schaden kommt
/// beim Einschlag (Story 024).
/// Ultimate "Durchschlag" (Story 014): das Projektil trifft alle Gegner auf der Linie bis zur vollen Reichweite.
/// Skilltree (Story 029, design/upgrade-konzept.md, 2.4): Knoten 2 Zweitstift (A) oder Rotstift (B),
/// Knoten 3 Prüfungsfüller (A) oder Tintenklecks (B).
/// </summary>
public partial class PenWeapon : Weapon
{
    /// <summary>Durchschlag: ein Gegner zählt, wenn er höchstens so viele Pixel neben der Linie steht.</summary>
    [Export]
    public float PierceHalfWidth { get; set; } = 20.0f;

    /// <summary>Flugtempo des Stifts in Pixeln pro Sekunde.</summary>
    [Export]
    public float ProjectileSpeed { get; set; } = 700.0f;

    /// <summary>Abstand zur Gegnermitte, ab dem der Stift trifft.</summary>
    [Export]
    public float ProjectileHitRadius { get; set; } = 16.0f;

    /// <summary>Grafik des Stifts, Spitze nach rechts. Leer = Platzhalter.</summary>
    [Export]
    public Texture2D ProjectileTexture { get; set; }

    /// <summary>Durchschlag: Bildfolge des Tintenklecks bei jedem Treffer. Leer = kein Klecks.</summary>
    [Export]
    public Godot.Collections.Array<Texture2D> SplatTextures { get; set; } = new();

    /// <summary>Rotstift: zusätzlicher Anteil Schaden gegen Bosse.</summary>
    [ExportGroup("Skilltree")]
    [Export]
    public float RedPenBossBonus { get; set; } = 0.5f;

    /// <summary>Prüfungsfüller: jeder so vielte Schuss ist sicher ein Krit.</summary>
    [Export(PropertyHint.Range, "1,20,1,or_greater")]
    public int ExamPenCritEvery { get; set; } = 4;

    /// <summary>Tintenklecks: so viele Sekunden verliert ein Getroffener Leben.</summary>
    [Export]
    public double InkDuration { get; set; } = 3.0;

    /// <summary>Tintenklecks: Sekunden zwischen zwei Ticks.</summary>
    [Export(PropertyHint.Range, "0.05,5,0.05,or_greater")]
    public double InkTickInterval { get; set; } = 0.5;

    /// <summary>Tintenklecks: Anteil des Treffers je Tick, mindestens 1 Schaden.</summary>
    [Export(PropertyHint.Range, "0,1,0.05,or_greater")]
    public float InkDamageFraction { get; set; } = 0.2f;

    // Nur Aussehen: Rotstift und der sichere Krit des Prüfungsfüllers.
    private const float ExamPenScale = 1.5f;
    private static readonly Color RedPenGlow = new(1.0f, 0.15f, 0.15f);
    private static readonly Color ExamPenGlow = new(1.0f, 0.85f, 0.2f);

    private int _shots;

    /// <inheritdoc/>
    protected override bool TryFire()
    {
        Node2D target = FindNearestEnemy();
        if (target == null)
        {
            return false;
        }

        _shots++;
        bool sureCrit = HasSkill(3, SkillSide.A) && _shots % ExamPenCritEvery == 0;
        var hitBosses = new HashSet<ulong>();
        Throw(target, sureCrit, hitBosses);
        if (sureCrit)
        {
            ShowSkillAbovePlayer(3);
        }

        if (HasSkill(2, SkillSide.A) && FindNearestEnemy(enemy => enemy != target) is Node2D other)
        {
            Throw(other, sureCrit, hitBosses);
        }

        SoundManager.PlayWennDa("stift");
        return true;
    }

    // Ein Stift auf ein Ziel. Ein Schadenswurf pro Stift, beim Abschuss.
    private void Throw(Node2D target, bool sureCrit, HashSet<ulong> hitBosses)
    {
        int damage = RollHitDamage(sureCrit);
        Color? glow = sureCrit ? ExamPenGlow : HasSkill(2, SkillSide.B) ? RedPenGlow : null;
        AddChild(new PenProjectile
        {
            Glow = glow,
            Scale = Vector2.One * (sureCrit ? ExamPenScale : 1.0f),
            TopLevel = true,
            Position = GlobalPosition,
            Speed = ProjectileSpeed,
            HitRadius = ProjectileHitRadius,
            Texture = ProjectileTexture,
            Target = target,
            Impact = (hit, _) =>
            {
                if (hit != null && hit.HasMethod("TakeDamage"))
                {
                    Strike(hit, damage);
                }
            },
            PierceRange = HasUltimate ? Range : 0.0f,
            PierceHalfWidth = PierceHalfWidth,
            PierceDirection = GlobalPosition.DirectionTo(target.GlobalPosition),
            PierceHit = enemy => Strike(enemy, damage),
            HitBosses = hitBosses,
            SplatTextures = SplatTextures,
        });
    }

    // Ein Treffer eines Stifts, normal und beim Durchschlag.
    private void Strike(Node2D enemy, int damage)
    {
        if (HasSkill(2, SkillSide.B) && enemy.IsInGroup("bosses"))
        {
            damage = Mathf.RoundToInt(damage * (1.0f + RedPenBossBonus));
            ShowSkillOnEnemy(enemy, 2);
        }

        enemy.Call("TakeDamage", damage);
        if (HasSkill(3, SkillSide.B) && !enemy.IsQueuedForDeletion())
        {
            BurnEffect.Apply(enemy, Mathf.Max(1, Mathf.RoundToInt(damage * InkDamageFraction)), InkTickInterval,
                InkDuration, SplatTextures, "tinte");
            ShowSkillOnEnemy(enemy, 3);
        }
    }
}
