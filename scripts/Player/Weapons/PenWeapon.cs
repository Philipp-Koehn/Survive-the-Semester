using Godot;

/// <summary>
/// Stift (design/waffen-konzept.md, 3.1): schießt auf den nächsten Gegner in Reichweite, der Schaden kommt
/// beim Einschlag (Story 024).
/// Ultimate "Durchschlag" (Story 014): das Projektil trifft alle Gegner auf der Linie bis zur vollen Reichweite.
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

    /// <inheritdoc/>
    protected override bool TryFire()
    {
        Node2D target = FindNearestEnemy();
        if (target == null)
        {
            return false;
        }

        // Ein Schadenswurf pro Schuss, beim Abschuss.
        int damage = RollHitDamage();
        AddChild(new PenProjectile
        {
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
                    hit.Call("TakeDamage", damage);
                }
            },
            PierceRange = HasUltimate ? Range : 0.0f,
            PierceHalfWidth = PierceHalfWidth,
            PierceDirection = GlobalPosition.DirectionTo(target.GlobalPosition),
            PierceDamage = damage,
            SplatTextures = SplatTextures,
        });
        SoundManager.PlayWennDa("stift");
        return true;
    }
}
