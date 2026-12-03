using System.Collections.Generic;
using Godot;

/// <summary>
/// Laptop, "Absturz" (Story 017, design/waffen-konzept.md, 3.3): schießt auf einen Gegner in Reichweite
/// und friert ihn ein. Gegner, die noch nicht eingefroren sind, kommen zuerst, der nächste zuerst.
/// Der Absturz springt vom Ziel auf alle Gegner im Umkreis, der mit jedem Level wächst.
/// Die übersprungenen Gegner werden eingefroren, Schaden nimmt nur das Ziel.
/// Bosse (Group "bosses") werden nur gebremst.
/// Ultimate "Netzwerk-Absturz": der Umkreis wird deutlich größer.
/// </summary>
public partial class LaptopWeapon : Weapon
{
    // "Eingefroren" heißt Stillstand, das ist keine Balance-Stellschraube.
    private const float FrozenSpeedFactor = 0.0f;

    /// <summary>So viele Sekunden hält der Absturz. Erneutes Treffen verlängert wieder auf diese Zeit.</summary>
    [Export]
    public double FreezeDuration { get; set; } = 1.5;

    /// <summary>Tempo-Faktor für Bosse während des Absturzes.</summary>
    [Export(PropertyHint.Range, "0,1,0.05")]
    public float BossSpeedFactor { get; set; } = 0.5f;

    /// <summary>Umkreis um das Ziel in Pixeln auf Level 1.</summary>
    [Export]
    public float CrashRadius { get; set; } = 80.0f;

    /// <summary>So viele Pixel wächst der Umkreis je weiterem Level.</summary>
    [Export]
    public float CrashRadiusPerLevel { get; set; } = 20.0f;

    /// <summary>Netzwerk-Absturz: Umkreis mit Ultimate in Pixeln. Wächst nicht mit der Reichweite.</summary>
    [Export]
    public float NetworkCrashRadius { get; set; } = 250.0f;

    /// <summary>So viele Sekunden sind Umkreis und Verbindungen zu sehen.</summary>
    [Export]
    public double NetworkCrashVisualDuration { get; set; } = 0.35;

    private Vector2 _lastShotEndGlobal;

    /// <inheritdoc/>
    protected override bool TryFire()
    {
        Node2D target = FindNearestEnemy(enemy => !FreezeEffect.IsOn(enemy)) ?? FindNearestEnemy();
        if (target == null)
        {
            return false;
        }

        Vector2 hitPosition = target.GlobalPosition;
        if (target.HasMethod("TakeDamage"))
        {
            target.Call("TakeDamage", RollHitDamage());
        }

        Crash(target);
        SpreadCrash(target, hitPosition);

        _lastShotEndGlobal = hitPosition;
        ShowFlash();
        return true;
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        if (IsFlashing)
        {
            DrawLine(Vector2.Zero, ToLocal(_lastShotEndGlobal), FreezeEffect.CrashColor, 5.0f);
        }
    }

    // Friert einen Gegner ein. Ein durch den Treffer besiegter Gegner wird übersprungen.
    private void Crash(Node node)
    {
        if (node is not Enemy enemy || enemy.IsQueuedForDeletion())
        {
            return;
        }

        float speedFactor = enemy.IsInGroup("bosses") ? BossSpeedFactor : FrozenSpeedFactor;
        FreezeEffect.Apply(enemy, speedFactor, FreezeDuration);
    }

    // Ein Sprung vom Ziel aus, keine Kette. Gilt auch, wenn das Ziel am Treffer gestorben ist.
    private void SpreadCrash(Node2D target, Vector2 hitPosition)
    {
        float radius = HasUltimate ? NetworkCrashRadius : CrashRadius + CrashRadiusPerLevel * (Level - 1);
        var linked = new List<Vector2>();
        foreach (Node node in GetTree().GetNodesInGroup("enemies"))
        {
            if (node != target
                && node is Enemy enemy
                && !enemy.IsQueuedForDeletion()
                && hitPosition.DistanceTo(enemy.GlobalPosition) <= radius)
            {
                Crash(enemy);
                linked.Add(enemy.GlobalPosition);
            }
        }

        AddChild(new NetworkCrashVisual
        {
            TopLevel = true,
            Position = hitPosition,
            Radius = radius,
            Duration = NetworkCrashVisualDuration,
            LinkedPositions = linked,
        });
    }
}
