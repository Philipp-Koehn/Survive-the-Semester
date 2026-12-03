using Godot;

/// <summary>
/// Story 017: der Absturz auf einem Gegner. Hängt als Kind am Gegner, bremst ihn über
/// <c>Enemy.SetSpeedModifier</c> mit sich selbst als Quelle und löst nur diese eigene Bremse wieder.
/// Bremsen anderer Quellen (z. B. Zonen am Campus) bleiben bestehen, der kleinste Faktor gilt.
/// Weil der Effekt am Gegner hängt, läuft er auch ab, wenn die Waffe gewechselt oder entfernt wird,
/// verschwindet mit dem Gegner und steht in der Level-Up-Pause still.
/// </summary>
/// <example>
/// <c>FreezeEffect.Apply(enemy, 0.0f, 1.5);</c>
/// </example>
public partial class FreezeEffect : Node2D
{
    /// <summary>Platzhalterfarbe des Absturzes, bis es Grafik gibt.</summary>
    public static readonly Color CrashColor = new(0.15f, 0.35f, 1.0f);

    // So weit steht die Markierung über den Körperradius hinaus.
    private const float MarkerMargin = 8.0f;

    private double _timeLeft;
    private bool _isStopped;

    /// <summary>True, solange auf diesem Gegner ein Absturz läuft (auch ein nur gebremster Boss).</summary>
    public static bool IsOn(Node enemy) => Find(enemy) != null;

    /// <summary>
    /// Bremst den Gegner für <paramref name="duration"/> Sekunden. Läuft schon ein Absturz, wird er
    /// verlängert, nie verkürzt und nicht gestapelt.
    /// </summary>
    public static void Apply(Enemy enemy, float speedFactor, double duration)
    {
        FreezeEffect effect = Find(enemy);
        if (effect == null)
        {
            effect = new FreezeEffect();
            enemy.AddChild(effect);
        }

        effect._timeLeft = Mathf.Max(effect._timeLeft, duration);
        effect._isStopped = speedFactor <= 0;
        enemy.SetSpeedModifier(effect, speedFactor);
        effect.QueueRedraw();
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        _timeLeft -= delta;
        if (_timeLeft > 0)
        {
            return;
        }

        GetParent<Enemy>().ClearSpeedModifier(this);
        QueueFree();
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        float radius = GetParent<Enemy>().BodyRadiusCached + MarkerMargin;

        // Eingefroren: gefüllte Scheibe. Nur gebremst (Boss): unterbrochener Ring.
        if (_isStopped)
        {
            DrawCircle(Vector2.Zero, radius, new Color(CrashColor, 0.4f));
            DrawArc(Vector2.Zero, radius, 0.0f, Mathf.Tau, 48, CrashColor, 4.0f);
            return;
        }

        for (int i = 0; i < 8; i++)
        {
            float start = Mathf.Tau * i / 8;
            DrawArc(Vector2.Zero, radius, start, start + Mathf.Tau / 16, 8, CrashColor, 6.0f);
        }
    }

    private static FreezeEffect Find(Node enemy)
    {
        foreach (Node child in enemy.GetChildren())
        {
            if (child is FreezeEffect effect && !effect.IsQueuedForDeletion())
            {
                return effect;
            }
        }

        return null;
    }
}
