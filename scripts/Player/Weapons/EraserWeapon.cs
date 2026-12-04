using System.Collections.Generic;
using Godot;

/// <summary>
/// Radiergummi (Story 018, design/waffen-konzept.md, 3.5): wirft ein <see cref="EraserProjectile"/> auf den
/// am weitesten entfernten Gegner in Reichweite, das dann von Gegner zu Gegner springt.
/// Ultimate "Krümel-Teilung": beim ersten Treffer teilt es sich. Der Schadensfaktor der Ultimate steht in der
/// Szene (<see cref="Weapon.UltimateDamageMultiplier"/>).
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

    /// <summary>Höchstens so viele Treffer pro Wurf ohne Ultimate.</summary>
    [Export]
    public int MaxHits { get; set; } = 4;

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

    /// <inheritdoc/>
    protected override bool TryFire()
    {
        Node2D target = FindFarthestEnemy();
        if (target == null)
        {
            return false;
        }

        // Ein Schadenswurf pro Wurf, er gilt auch für die Teilstücke.
        var projectile = new EraserProjectile
        {
            TopLevel = true,
            Position = GlobalPosition,
            Damage = RollHitDamage(),
            Speed = FlightSpeed,
            SearchRadius = SearchRadius,
            Lifetime = Lifetime,
            HitRadius = HitRadius,
            HitsLeft = HasUltimate ? 1 : MaxHits,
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
        SoundManager.PlayWennDa("radiergummi");
        return true;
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
