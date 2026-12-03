using Godot;

/// <summary>
/// Stift (design/waffen-konzept.md, 3.1): trifft den nächsten Gegner in Reichweite.
/// Ultimate "Durchschlag" (Story 014): trifft alle Gegner auf der Linie bis zur vollen Reichweite.
/// </summary>
public partial class PenWeapon : Weapon
{
    /// <summary>Durchschlag: ein Gegner zählt, wenn er höchstens so viele Pixel neben der Linie steht.</summary>
    [Export]
    public float PierceHalfWidth { get; set; } = 20.0f;

    private Vector2 _lastShotEndGlobal;

    /// <inheritdoc/>
    protected override bool TryFire()
    {
        Node2D target = FindNearestEnemy();
        if (target == null)
        {
            return false;
        }

        if (HasUltimate)
        {
            FirePierce(target);
        }
        else
        {
            if (target.HasMethod("TakeDamage"))
            {
                target.Call("TakeDamage", RollHitDamage());
            }

            _lastShotEndGlobal = target.GlobalPosition;
        }

        ShowFlash();
        return true;
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        if (IsFlashing)
        {
            DrawLine(Vector2.Zero, ToLocal(_lastShotEndGlobal), Colors.Yellow, 3.0f);
        }
    }

    // Ein Schadenswurf pro Schuss. Gegner hinter dem Spieler werden nicht getroffen.
    private void FirePierce(Node2D target)
    {
        Vector2 origin = GlobalPosition;
        Vector2 direction = origin.DirectionTo(target.GlobalPosition);

        DamageEnemies(
            GetTree(),
            position =>
            {
                Vector2 offset = position - origin;
                float along = offset.Dot(direction);
                return along >= 0
                    && origin.DistanceTo(position) <= Range
                    && (offset - direction * along).Length() <= PierceHalfWidth;
            },
            RollHitDamage());

        _lastShotEndGlobal = origin + direction * Range;
    }
}
