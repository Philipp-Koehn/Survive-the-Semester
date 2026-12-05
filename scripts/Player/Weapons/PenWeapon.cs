using System.Collections.Generic;
using System.Linq;
using Godot;

/// <summary>
/// Stift (design/waffen-konzept.md, 3.1): schießt auf den nächsten Gegner in Reichweite, der Schaden kommt
/// beim Einschlag (Story 024).
/// Ultimate "Durchschlag" (Story 014): das Projektil trifft alle Gegner auf der Linie bis zur vollen Reichweite.
/// Skilltree (Story 029, design/upgrade-konzept.md, 2.4): Knoten 2 Zweitstift (A) oder Rotstift (B),
/// Knoten 3 Prüfungsfüller (A) oder Tintenklecks (B).
/// Waffen-Level (Story 028, design/upgrade-konzept.md, 3): Level 1 dünnes, langsames Geschoss, ab Level 2 größer und
/// schneller, Level 3 durchschlägt 1 Gegner, Level 4 durchschlägt 2.
/// </summary>
public partial class PenWeapon : Weapon
{
    /// <summary>Durchschlag: ein Gegner zählt, wenn er höchstens so viele Pixel neben der Linie steht.</summary>
    [Export]
    public float PierceHalfWidth { get; set; } = 20.0f;

    /// <summary>Flugtempo des Stifts in Pixeln pro Sekunde auf Level 1.</summary>
    [Export]
    public float ProjectileSpeed { get; set; } = 600.0f;

    /// <summary>Größe des Stifts auf Level 1 (dünn), 1 = Grafik in Originalgröße. Nur Anzeige.</summary>
    [Export]
    public float ProjectileScale { get; set; } = 0.7f;

    /// <summary>Story 028: ab diesem Level fliegt der Stift mit den "Grown"-Werten (größer, schneller).</summary>
    [Export(PropertyHint.Range, "1,10,1,or_greater")]
    public int GrownFromLevel { get; set; } = 2;

    /// <summary>Flugtempo des Stifts ab <see cref="GrownFromLevel"/> in Pixeln pro Sekunde.</summary>
    [Export]
    public float GrownProjectileSpeed { get; set; } = 700.0f;

    /// <summary>Größe des Stifts ab <see cref="GrownFromLevel"/>. Nur Anzeige.</summary>
    [Export]
    public float GrownProjectileScale { get; set; } = 1.0f;

    /// <summary>
    /// Story 028: ab diesem Level durchschlägt der Stift einen Gegner hinter dem Ziel, mit jedem weiteren Level
    /// einen mehr. Die Ultimate trifft ohnehin alle auf der Linie.
    /// </summary>
    [Export(PropertyHint.Range, "1,10,1,or_greater")]
    public int FirstPierceLevel { get; set; } = 3;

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
    private const float SplatBurstScale = 2.2f;
    private const float HitSplatScale = 1.6f;
    private static readonly Color RedPenGlow = new(1.0f, 0.15f, 0.15f);

    // Nur Aussehen: Anzeige "jeder 4. Schuss", eine Punktreihe rechts neben der Figur.
    private const float DotsX = 26.0f;
    private const float DotSize = 5.0f;
    private const float DotGap = 3.0f;
    private const float DotEmptyAlpha = 0.3f;
    private const float DotEdgeAlpha = 0.8f;
    private const double DotsGlowSeconds = 0.45;
    private static readonly Color DotFillColor = new(0.08f, 0.42f, 0.95f);
    private static readonly Color DotGlowColor = new(1.0f, 0.85f, 0.2f);
    private static readonly Color DotEdgeColor = new(0.03f, 0.08f, 0.32f);

    private int _shots;
    private double _glowLeft;
    private bool _dotsShown;

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);
        if (_glowLeft > 0)
        {
            _glowLeft -= delta;
            if (_glowLeft <= 0)
            {
                QueueRedraw();
            }
        }

        bool show = IsActive && HasSkill(3, SkillSide.A);
        if (show != _dotsShown)
        {
            _dotsShown = show;
            QueueRedraw();
        }
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        if (!_dotsShown)
        {
            return;
        }

        // Die Punkte füllen sich je Schuss, beim sicheren Krit leuchten alle kurz golden.
        int count = ExamPenCritEvery;
        int filled = _shots % count;
        float top = -(count * (DotSize + DotGap) - DotGap) / 2.0f;
        for (int i = 0; i < count; i++)
        {
            var dot = new Rect2(DotsX, top + i * (DotSize + DotGap), DotSize, DotSize);
            Color color = _glowLeft > 0 ? DotGlowColor : DotFillColor;
            DrawRect(dot.Grow(1.0f), new Color(DotEdgeColor, DotEdgeAlpha));
            DrawRect(dot, _glowLeft > 0 || i < filled ? color : new Color(color, DotEmptyAlpha));
        }
    }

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
        if (sureCrit)
        {
            _glowLeft = DotsGlowSeconds;
        }

        QueueRedraw();
        var hitBosses = new HashSet<ulong>();
        Throw(target, sureCrit, hitBosses);

        if (HasSkill(2, SkillSide.A) && FindNearestEnemy(enemy => enemy != target) is Node2D other)
        {
            Throw(other, sureCrit, hitBosses, true);
        }

        SoundManager.PlayWennDa("stift");
        return true;
    }

    // Ein Stift auf ein Ziel. Ein Schadenswurf pro Stift, beim Abschuss.
    private void Throw(Node2D target, bool sureCrit, HashSet<ulong> hitBosses, bool second = false)
    {
        int damage = RollHitDamage(sureCrit);
        // Der sichere Krit zieht eine goldene Spur statt eines Leuchtrings.
        Color? glow = !sureCrit && HasSkill(2, SkillSide.B) ? RedPenGlow : null;
        bool grown = Level >= GrownFromLevel;
        Vector2 origin = GlobalPosition;
        AddChild(new PenProjectile
        {
            Glow = glow,
            GoldTrail = sureCrit,
            Lighter = second,
            Scale = Vector2.One * (grown ? GrownProjectileScale : ProjectileScale) * (sureCrit ? ExamPenScale : 1.0f),
            TopLevel = true,
            Position = origin,
            Speed = grown ? GrownProjectileSpeed : ProjectileSpeed,
            HitRadius = ProjectileHitRadius,
            Texture = ProjectileTexture,
            Target = target,
            Impact = (hit, position) =>
            {
                if (hit != null && hit.HasMethod("TakeDamage"))
                {
                    // Ein Boss, den der Durchschlag des anderen Stifts schon traf, zählt nicht doppelt.
                    if (hit.IsInGroup("bosses") && !hitBosses.Add(hit.GetInstanceId()))
                    {
                        return;
                    }

                    Strike(hit, damage);
                    SpriteBurst.Spawn(this, position, SplatTextures, HitSplatScale);
                    PierceBehind(hit, origin, position, damage, hitBosses);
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

    // Story 028: ab FirstPierceLevel trifft der Stift zusätzlich die nächsten Gegner hinter dem Ziel auf der
    // Linie Abschuss -> Einschlag, bis zur Reichweite, mit demselben Schadenswurf. Ein Boss zählt nur einmal je Schuss.
    private void PierceBehind(Node2D first, Vector2 origin, Vector2 hitPosition, int damage, HashSet<ulong> hitBosses)
    {
        int count = Level - FirstPierceLevel + 1;
        if (count <= 0)
        {
            return;
        }

        Vector2 direction = origin.DirectionTo(hitPosition);
        float reached = origin.DistanceTo(hitPosition);
        float Along(Node2D enemy) => (enemy.GlobalPosition - origin).Dot(direction);

        var behind = GetTree().GetNodesInGroup("enemies").OfType<Node2D>()
            .Where(enemy => enemy != first
                && IsInstanceValid(enemy)
                && !enemy.IsQueuedForDeletion()
                && enemy.HasMethod("TakeDamage")
                && Along(enemy) > reached
                && Along(enemy) <= Range
                && (enemy.GlobalPosition - origin - direction * Along(enemy)).Length() <= PierceHalfWidth
                && !(enemy.IsInGroup("bosses") && hitBosses.Contains(enemy.GetInstanceId())))
            .OrderBy(Along)
            .Take(count)
            .ToList();

        foreach (Node2D enemy in behind)
        {
            if (enemy.IsInGroup("bosses"))
            {
                hitBosses.Add(enemy.GetInstanceId());
            }

            // Ort vor dem Treffer merken: der Gegner kann daran sterben.
            Vector2 enemyPosition = enemy.GlobalPosition;
            Strike(enemy, damage);
            SpriteBurst.Spawn(this, enemyPosition, SplatTextures, SplatBurstScale);
        }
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
                InkDuration, kind: "tinte");
        }
    }
}
