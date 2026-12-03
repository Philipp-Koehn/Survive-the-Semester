using Godot;

/// <summary>
/// Story 018: Brandschaden der Locher-Ultimate auf einem Gegner. Hängt als Kind am Gegner und ruft in festen
/// Abständen <c>TakeDamage(int)</c> auf. Weil der Effekt am Gegner hängt, läuft er auch nach einem
/// Waffenwechsel weiter, verschwindet mit dem Gegner und steht in der Level-Up-Pause still.
/// Er stapelt nicht: ein neuer Treffer setzt nur die Anzahl der Ticks zurück.
/// </summary>
/// <example>
/// <c>BurnEffect.Apply(enemy, 5, 0.5, 3.0);</c>
/// </example>
public partial class BurnEffect : Node2D
{
    // Nur Aussehen.
    private const int FlameZ = 1;
    private const int FlameCount = 3;
    private const float FlameWidth = 12.0f;
    private const float FlameHeight = 20.0f;
    private const float FlickerSpeed = 14.0f;
    private static readonly Color OuterColor = new(1.0f, 0.45f, 0.05f);
    private static readonly Color InnerColor = new(1.0f, 0.85f, 0.2f);
    private static readonly StringName EnemyGroup = "enemies";

    private int _damage;
    private double _interval;
    private int _ticksLeft;
    private double _nextTickIn;
    private double _age;

    /// <summary>
    /// Setzt den Gegner in Brand. Brennt er schon, gelten der neue Schaden und die volle Dauer; der laufende
    /// Takt bleibt, damit häufiges Treffen den nächsten Tick nicht aufschiebt.
    /// </summary>
    /// <param name="enemy">Gegner mit <c>TakeDamage(int)</c>.</param>
    /// <param name="damage">Schaden je Tick.</param>
    /// <param name="interval">Sekunden zwischen zwei Ticks.</param>
    /// <param name="duration">Brenndauer in Sekunden.</param>
    public static void Apply(Node2D enemy, int damage, double interval, double duration)
    {
        BurnEffect effect = Find(enemy);
        if (effect == null)
        {
            effect = new BurnEffect { _nextTickIn = interval, ZIndex = FlameZ };
            enemy.AddChild(effect);
        }

        effect._damage = damage;
        effect._interval = interval;
        effect._ticksLeft = Mathf.RoundToInt(duration / interval);
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        var enemy = GetParent<Node2D>();
        // Ein auflösender Gegner verlässt die Gruppe und nimmt keinen Schaden mehr.
        if (_ticksLeft <= 0 || !enemy.IsInGroup(EnemyGroup))
        {
            QueueFree();
            return;
        }

        _age += delta;
        _nextTickIn -= delta;
        if (_nextTickIn <= 0)
        {
            _nextTickIn += _interval;
            _ticksLeft--;
            enemy.Call("TakeDamage", _damage);
        }

        QueueRedraw();
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        float radius = GetParent() is Enemy enemy ? enemy.BodyRadiusCached : 0.0f;

        // Flammen nebeneinander am unteren Rand des Gegners, sie flackern versetzt.
        for (int i = 0; i < FlameCount; i++)
        {
            float flicker = 0.75f + 0.25f * Mathf.Sin((float)_age * FlickerSpeed + i * 2.1f);
            var foot = new Vector2((i - (FlameCount - 1) / 2.0f) * FlameWidth * 1.2f, radius * 0.7f);
            DrawFlame(foot, FlameWidth, FlameHeight * flicker, OuterColor);
            DrawFlame(foot, FlameWidth * 0.5f, FlameHeight * flicker * 0.55f, InnerColor);
        }
    }

    private void DrawFlame(Vector2 foot, float width, float height, Color color)
    {
        DrawColoredPolygon(
            new[]
            {
                foot + new Vector2(-width / 2.0f, 0.0f),
                foot + new Vector2(0.0f, -height),
                foot + new Vector2(width / 2.0f, 0.0f),
            },
            color);
    }

    private static BurnEffect Find(Node enemy)
    {
        foreach (Node child in enemy.GetChildren())
        {
            if (child is BurnEffect effect && !effect.IsQueuedForDeletion())
            {
                return effect;
            }
        }

        return null;
    }
}
