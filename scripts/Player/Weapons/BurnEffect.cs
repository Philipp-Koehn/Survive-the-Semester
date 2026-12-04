using System.Collections.Generic;
using Godot;

/// <summary>
/// Story 018: Brandschaden der Locher-Ultimate auf einem Gegner. Hängt als Kind am Gegner und ruft in festen
/// Abständen <c>TakeDamage(int)</c> auf. Weil der Effekt am Gegner hängt, läuft er auch nach einem
/// Waffenwechsel weiter, verschwindet mit dem Gegner und steht in der Level-Up-Pause still.
/// Er stapelt nicht: ein neuer Treffer setzt nur die Anzahl der Ticks zurück.
/// Story 029: mit eigenem <c>kind</c> trägt er auch andere Schäden über Zeit (Tintenklecks), die unabhängig
/// vom Brand laufen.
/// </summary>
/// <example>
/// <c>BurnEffect.Apply(enemy, 5, 0.5, 3.0);</c>
/// </example>
public partial class BurnEffect : Node2D
{
    // Nur Aussehen.
    private const int FlameZ = 1;
    private const int FlameCount = 3;
    private const float FlameSpacing = 12.0f;
    private const float FlameScale = 1.8f;
    private const float FlameLift = 7.0f;
    private const double FlameFrameSeconds = 0.09;
    private static readonly StringName EnemyGroup = "enemies";

    private StringName _kind;
    private int _damage;
    private double _interval;
    private int _ticksLeft;
    private double _nextTickIn;
    private double _age;
    private IReadOnlyList<Texture2D> _flames;

    /// <summary>
    /// Setzt den Gegner in Brand. Brennt er schon, gelten der neue Schaden und die volle Dauer; der laufende
    /// Takt bleibt, damit häufiges Treffen den nächsten Tick nicht aufschiebt.
    /// </summary>
    /// <param name="enemy">Gegner mit <c>TakeDamage(int)</c>.</param>
    /// <param name="damage">Schaden je Tick.</param>
    /// <param name="interval">Sekunden zwischen zwei Ticks.</param>
    /// <param name="duration">Brenndauer in Sekunden.</param>
    /// <param name="flames">Bildfolge der Flammen. Null oder leer = keine sichtbaren Flammen.</param>
    /// <param name="kind">Art des Effekts. Je Art stapelt nichts, verschiedene Arten laufen nebeneinander.</param>
    public static void Apply(Node2D enemy, int damage, double interval, double duration,
        IReadOnlyList<Texture2D> flames = null, string kind = "burn")
    {
        BurnEffect effect = Find(enemy, kind);
        if (effect == null)
        {
            effect = new BurnEffect { _kind = kind, _nextTickIn = interval, ZIndex = FlameZ, TextureFilter = WeaponArt.Filter };
            enemy.AddChild(effect);
        }

        effect._damage = damage;
        effect._interval = interval;
        effect._ticksLeft = Mathf.RoundToInt(duration / interval);
        effect._flames = flames;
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
        if (_flames == null || _flames.Count == 0)
        {
            return;
        }

        float radius = GetParent() is Enemy enemy ? enemy.BodyRadiusCached : 0.0f;

        // Flammen nebeneinander am unteren Rand des Gegners, ihre Bildfolgen laufen versetzt.
        for (int i = 0; i < FlameCount; i++)
        {
            var center = new Vector2((i - (FlameCount - 1) / 2.0f) * FlameSpacing, radius * 0.7f - FlameLift);
            Texture2D frame = WeaponArt.LoopFrame(_flames, _age, FlameFrameSeconds, i);
            WeaponArt.DrawCentered(this, frame, center, scale: FlameScale);
        }
    }

    private static BurnEffect Find(Node enemy, StringName kind)
    {
        foreach (Node child in enemy.GetChildren())
        {
            if (child is BurnEffect effect && effect._kind == kind && !effect.IsQueuedForDeletion())
            {
                return effect;
            }
        }

        return null;
    }
}
