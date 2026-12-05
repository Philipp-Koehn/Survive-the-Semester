using System.Collections.Generic;
using Godot;

/// <summary>
/// Radiergummi (Story 018, design/waffen-konzept.md, 3.5): wirft ein <see cref="EraserProjectile"/> auf den
/// am weitesten entfernten Gegner in Reichweite, das dann von Gegner zu Gegner springt.
/// Waffen-Level (Story 028): 2 / 3 / 4 / 5 Treffer pro Wurf (<see cref="MaxHits"/>, <see cref="MaxHitsPerLevel"/>).
/// Ultimate "Krümel-Teilung": beim ersten Treffer teilt es sich. Der Schadensfaktor der Ultimate steht in der
/// Szene (<see cref="Weapon.UltimateDamageMultiplier"/>).
/// Skilltree (Story 029, design/upgrade-konzept.md, 2.4): Knoten 2 Bumerang (A) oder Krümelspur (B),
/// Knoten 3 Radierschwung (A) oder Übereifer (B).
/// </summary>
public partial class EraserWeapon : Weapon
{
    /// <summary>Flugtempo in Pixeln pro Sekunde.</summary>
    [Export]
    public float FlightSpeed { get; set; } = 450.0f;

    /// <summary>Im Umkreis von so vielen Pixeln sucht das Gummi sein nächstes Ziel.</summary>
    [Export]
    public float SearchRadius { get; set; } = 200.0f;

    /// <summary>So viele Sekunden fliegt ein Gummi höchstens.</summary>
    [Export]
    public double Lifetime { get; set; } = 2.5;

    /// <summary>So nah (Pixel zur Gegnermitte) muss das Gummi für einen Treffer kommen.</summary>
    [Export]
    public float HitRadius { get; set; } = 16.0f;

    /// <summary>Höchstens so viele Treffer pro Wurf ohne Ultimate auf Level 1.</summary>
    [Export]
    public int MaxHits { get; set; } = 2;

    /// <summary>Story 028: so viele Treffer pro Wurf mehr je weiterem Level.</summary>
    [Export]
    public int MaxHitsPerLevel { get; set; } = 1;

    /// <summary>Krümel-Teilung: in so viele Gummis teilt es sich beim ersten Treffer.</summary>
    [Export]
    public int SplitCount { get; set; } = 3;

    /// <summary>Krümel-Teilung: so viele weitere Gegner trifft jedes Teilstück höchstens.</summary>
    [Export]
    public int SplitHits { get; set; } = 3;

    /// <summary>Krümel-Teilung: Winkel in Grad zwischen den Flugrichtungen der Teilstücke.</summary>
    [Export]
    public float SplitSpreadDegrees { get; set; } = 40.0f;

    /// <summary>
    /// Physik-Ebenen, von denen das Gummi im Geradeausflug abprallt. Ebene 1 ist die Welt (Wände, Hindernisse).
    /// Der Spieler wird immer ausgenommen.
    /// </summary>
    [Export(PropertyHint.Layers2DPhysics)]
    public uint ObstacleLayers { get; set; } = 1;

    /// <summary>Grafik des fliegenden Gummis. Leer = Platzhalter.</summary>
    [Export]
    public Texture2D ProjectileTexture { get; set; }

    /// <summary>
    /// Krümel-Bildfolge, vom dichten Haufen zu wenigen Krümeln: für die Spur und den Ausbruch beim Teilen.
    /// Leer = keine Krümel.
    /// </summary>
    [Export]
    public Godot.Collections.Array<Texture2D> CrumbTextures { get; set; } = new();

    /// <summary>Bumerang: nach so vielen Sekunden Rückflug verschwindet das Gummi spätestens.</summary>
    [ExportGroup("Skilltree")]
    [Export]
    public double BoomerangMaxReturnSeconds { get; set; } = 3.0;

    /// <summary>Krümelspur: Sekunden, die eine Stelle der Spur liegen bleibt.</summary>
    [Export]
    public double CrumbTrailDuration { get; set; } = 1.0;

    /// <summary>Krümelspur: Sekunden zwischen zwei Ticks.</summary>
    [Export(PropertyHint.Range, "0.05,2,0.05,or_greater")]
    public double CrumbTrailInterval { get; set; } = 0.5;

    /// <summary>Krümelspur: Schaden je Tick als Anteil des Treffers.</summary>
    [Export(PropertyHint.Range, "0,1,0.01")]
    public float CrumbTrailDamageShare { get; set; } = 0.25f;

    /// <summary>Krümelspur: halbe Breite der Spur in Pixeln.</summary>
    [Export]
    public float CrumbTrailRadius { get; set; } = 12.0f;

    /// <summary>Radierschwung: so viel mehr Schaden macht jeder Treffer eines Wurfs als der vorige.</summary>
    [Export(PropertyHint.Range, "0,1,0.01")]
    public float SwingDamageBonus { get; set; } = 0.15f;

    /// <summary>Übereifer: so viele Sekunden kürzt jeder Treffer den laufenden Cooldown.</summary>
    [Export]
    public double EagerCooldownReduction { get; set; } = 0.1;

    // Nur Aussehen.
    // Übereifer: ein kleiner Blitz rechts neben der Figur, kein Ring.
    private const double EagerFlashSeconds = 0.25;
    private const float EagerBoltWidth = 3.0f;
    private const float EagerBoltOutline = 2.0f;
    private static readonly Vector2[] EagerBolt = { new(34, -40), new(27, -27), new(36, -25), new(26, -8) };
    private static readonly Color EagerColor = new(1.0f, 0.9f, 0.15f);
    private static readonly Color EagerEdgeColor = new(0.55f, 0.4f, 0.0f);

    private double _eagerFlashLeft;

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        base._PhysicsProcess(delta);

        if (_eagerFlashLeft > 0)
        {
            _eagerFlashLeft -= delta;
            QueueRedraw();
        }
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        if (_eagerFlashLeft <= 0)
        {
            return;
        }

        float fade = (float)(_eagerFlashLeft / EagerFlashSeconds);
        DrawPolyline(EagerBolt, new Color(EagerEdgeColor, fade), EagerBoltWidth + EagerBoltOutline);
        DrawPolyline(EagerBolt, new Color(EagerColor, fade), EagerBoltWidth);
    }

    private void OnEagerHit()
    {
        ReduceCooldown(EagerCooldownReduction);
        _eagerFlashLeft = EagerFlashSeconds;
    }

    /// <inheritdoc/>
    protected override bool TryFire()
    {
        Node2D target = FindFarthestEnemy();
        if (target == null)
        {
            return false;
        }

        // Ein Schadenswurf pro Wurf, er gilt auch für die Teilstücke.
        int damage = RollHitDamage();
        var thrown = new EraserThrow
        {
            Returns = HasSkill(2, SkillSide.A),
            MaxReturnSeconds = BoomerangMaxReturnSeconds,
            SwingBonus = HasSkill(3, SkillSide.A) ? SwingDamageBonus : 0.0f,
            OnHit = HasSkill(3, SkillSide.B) ? OnEagerHit : null,
            Trail = HasSkill(2, SkillSide.B) ? LayTrail(damage) : null,
        };

        var projectile = new EraserProjectile
        {
            Throw = thrown,
            TopLevel = true,
            Position = GlobalPosition,
            Damage = damage,
            Speed = FlightSpeed,
            SearchRadius = SearchRadius,
            Lifetime = Lifetime,
            HitRadius = HitRadius,
            HitsLeft = HasUltimate ? 1 : MaxHits + MaxHitsPerLevel * (Level - 1),
            SplitCount = HasUltimate ? SplitCount : 0,
            SplitHits = SplitHits,
            SplitSpreadDegrees = SplitSpreadDegrees,
            ObstacleLayers = ObstacleLayers,
            Claimed = new HashSet<ulong>(),
            Texture = ProjectileTexture,
            CrumbTextures = CrumbTextures,
        };
        projectile.Aim(target, GlobalPosition.DirectionTo(target.GlobalPosition));
        AddChild(projectile);
        if (HasSkill(2, SkillSide.B))
        {
            ShowSkillAbovePlayer(2);
        }

        SoundManager.PlayWennDa("radiergummi");
        return true;
    }

    // Die Spur liegt in Weltkoordinaten und wird vor den Gummis angelegt, damit sie darunter gezeichnet wird.
    private CrumbTrail LayTrail(int hitDamage)
    {
        var trail = new CrumbTrail
        {
            TopLevel = true,
            Damage = Mathf.RoundToInt(hitDamage * CrumbTrailDamageShare),
            TickInterval = CrumbTrailInterval,
            Duration = CrumbTrailDuration,
            Radius = CrumbTrailRadius,
            Textures = CrumbTextures,
        };
        AddChild(trail);
        return trail;
    }

    private Node2D FindFarthestEnemy()
    {
        Node2D farthest = null;
        float farthestDistance = -1.0f;

        foreach (Node node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node is not Node2D enemy || enemy.IsQueuedForDeletion())
            {
                continue;
            }

            float distance = GlobalPosition.DistanceTo(enemy.GlobalPosition);
            if (distance <= Range && distance > farthestDistance)
            {
                farthest = enemy;
                farthestDistance = distance;
            }
        }

        return farthest;
    }
}
