using Godot;

/// <summary>
/// Story 029: eine befristete Bremse auf einem Gegner (design/upgrade-konzept.md, 2.4). Hängt als Kind am
/// Gegner und ist selbst die Quelle für <c>Enemy.SetSpeedModifier</c>: mehrere Bremsen addieren sich nicht,
/// der Gegner nimmt die stärkste. Je <c>id</c> gibt es höchstens eine, ein neuer Treffer setzt die Dauer zurück.
/// Verschwindet mit dem Gegner und steht in der Level-Up-Pause still.
/// </summary>
/// <example>
/// <c>TimedSlow.Apply(enemy, "wurzelziehen", 0.7f, 1.0, Colors.Cyan);</c>
/// </example>
public partial class TimedSlow : Node2D
{
    // Nur Aussehen.
    private const int SlowZ = 1;
    private const float Margin = 5.0f;
    private const float RingWidth = 3.0f;
    private const float FillAlpha = 0.3f;
    private const int Segments = 32;

    private StringName _id;
    private double _left;
    private Color _color;

    /// <summary>Bremst den Gegner. Sterbende und sich auflösende Gegner werden übergangen.</summary>
    /// <param name="enemy">Der Gegner.</param>
    /// <param name="id">Name des Effekts.</param>
    /// <param name="factor">Tempo-Faktor, 1 = ungebremst.</param>
    /// <param name="duration">Sekunden.</param>
    /// <param name="color">Farbe der Markierung am Gegner.</param>
    public static void Apply(Enemy enemy, StringName id, float factor, double duration, Color color)
    {
        if (enemy.IsQueuedForDeletion() || enemy.IsDissolving)
        {
            return;
        }

        TimedSlow slow = Find(enemy, id);
        if (slow == null)
        {
            slow = new TimedSlow { _id = id, _color = color, ZIndex = SlowZ };
            enemy.AddChild(slow);
        }

        slow._left = duration;
        enemy.SetSpeedModifier(slow, factor);
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        _left -= delta;
        if (_left <= 0)
        {
            // Die Bremse löst _ExitTree.
            QueueFree();
        }
    }

    /// <inheritdoc/>
    public override void _ExitTree()
    {
        GetParent<Enemy>().ClearSpeedModifier(this);
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        float radius = GetParent<Enemy>().BodyRadiusCached + Margin;
        DrawCircle(Vector2.Zero, radius, new Color(_color, FillAlpha));
        DrawArc(Vector2.Zero, radius, 0.0f, Mathf.Tau, Segments, _color, RingWidth);
    }

    private static TimedSlow Find(Node enemy, StringName id)
    {
        foreach (Node child in enemy.GetChildren())
        {
            if (child is TimedSlow slow && slow._id == id && !slow.IsQueuedForDeletion())
            {
                return slow;
            }
        }

        return null;
    }
}
