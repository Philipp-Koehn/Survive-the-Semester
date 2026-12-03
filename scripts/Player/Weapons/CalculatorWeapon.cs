using Godot;

/// <summary>
/// Taschenrechner (design/waffen-konzept.md, 3.2): ein Puls trifft alle Gegner im Radius um den Spieler.
/// Ultimate "Nachleuchten" (Story 014): jeder Puls lässt ein <see cref="AfterglowField"/> liegen.
/// </summary>
public partial class CalculatorWeapon : Weapon
{
    /// <summary>Nachleuchten: so viele Sekunden bleibt ein Feld.</summary>
    [Export]
    public double AfterglowDuration { get; set; } = 1.0;

    /// <summary>Nachleuchten: Sekunden zwischen zwei Schadens-Ticks eines Felds.</summary>
    [Export(PropertyHint.Range, "0.05,5,0.05,or_greater")]
    public double AfterglowTickInterval { get; set; } = 0.5;

    /// <summary>Nachleuchten: Anteil des Pulsschadens je Tick, mindestens 1 Schaden.</summary>
    [Export(PropertyHint.Range, "0,1,0.05,or_greater")]
    public float AfterglowDamageFraction { get; set; } = 0.25f;

    /// <inheritdoc/>
    protected override bool TryFire()
    {
        if (FindNearestEnemy() == null)
        {
            return false;
        }

        int hitDamage = RollHitDamage();
        DamageEnemies(GetTree(), position => GlobalPosition.DistanceTo(position) <= Range, hitDamage);

        if (HasUltimate)
        {
            LeaveAfterglow(hitDamage);
        }

        SoundManager.PlayWennDa("taschenrechner");
        ShowFlash();
        return true;
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        if (IsFlashing)
        {
            DrawCircle(Vector2.Zero, Range, new Color(1.0f, 1.0f, 0.0f, 0.2f));
        }
    }

    // Das Feld ist "top level", bleibt also an der Pulsstelle. Als Kind der Waffe steht es in der Pause
    // still und läuft weiter, wenn eine andere Waffe gewählt ist.
    private void LeaveAfterglow(int pulseDamage)
    {
        AddChild(new AfterglowField
        {
            TopLevel = true,
            Position = GlobalPosition,
            Radius = Range,
            Duration = AfterglowDuration,
            TickInterval = AfterglowTickInterval,
            TickDamage = Mathf.Max(1, Mathf.RoundToInt(pulseDamage * AfterglowDamageFraction)),
        });
    }
}
