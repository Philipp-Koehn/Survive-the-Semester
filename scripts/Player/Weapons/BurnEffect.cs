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
    private const float FlameScalePerRadius = 0.1f;
    private const float FlameAlpha = 0.85f;
    private const double FlameFrameSeconds = 0.09;
    private const float LickSpeed = 6.0f;
    private const float LickHeight = 0.18f;
    private const float FlickerAmount = 0.15f;
    private const int SparkCount = 4;
    private const float SparkSize = 2.0f;
    private const float SparkSpeed = 0.9f;
    private const float SparkRise = 1.6f;
    private static readonly Color SparkColor = new(1.0f, 0.75f, 0.2f);
    // Lage der Flammen als Anteil des Gegnerradius ab der Körpermitte: die untere Hälfte dichter, eine bis oben.
    private static readonly Vector2[] FlameSpots =
    {
        new(-0.55f, 0.6f), new(0.0f, 0.75f), new(0.55f, 0.6f), new(-0.3f, 0.25f),
        new(0.35f, 0.2f), new(-0.5f, -0.2f), new(0.45f, -0.3f), new(0.0f, -0.65f),
    };

    // Nur Aussehen der tropfenden Tinte (Tintenklecks des Stifts, Story 033).
    private const int DripCount = 3;
    private const float DripSpread = 0.55f;
    private const float DripSize = 4.2f;
    private const float DripSpeed = 0.7f;
    private const float BlotRadius = 7.0f;
    private const int BlotPoints = 10;
    // Unregelmäßiger Spritzer: Zacken unterschiedlicher Länge um die Mitte (Anteil des BlotRadius).
    private static readonly float[] BlotSpikes = { 1.0f, 0.5f, 0.9f, 0.45f, 1.3f, 0.55f, 0.85f, 0.4f, 1.15f, 0.6f };
    private const float BlotAlpha = 0.8f;
    private static readonly StringName InkKind = "tinte";
    private static readonly Color InkColor = new(0.08f, 0.42f, 0.95f);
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
        float radius = GetParent() is Enemy enemy ? enemy.BodyRadiusCached : 0.0f;
        if (_kind == InkKind)
        {
            DrawInkDrips(radius);
            return;
        }

        if (_flames == null || _flames.Count == 0)
        {
            return;
        }

        // Flammen über den ganzen Körper, jede mit versetzter Bildfolge, züngelnd und leicht flackernd.
        float time = (float)_age;
        for (int i = 0; i < FlameSpots.Length; i++)
        {
            float lick = Mathf.Sin(time * LickSpeed + i * 1.9f);
            Vector2 center = FlameSpots[i] * radius + Vector2.Up * (lick * LickHeight * radius);
            float scale = radius * FlameScalePerRadius * (1.0f + FlickerAmount * lick);
            Texture2D frame = WeaponArt.LoopFrame(_flames, _age, FlameFrameSeconds, i);
            WeaponArt.DrawCentered(this, frame, center, FlameAlpha, scale);
        }

        // Wenige Funken steigen über dem Gegner auf und verglühen.
        var size = new Vector2(SparkSize, SparkSize);
        for (int i = 0; i < SparkCount; i++)
        {
            float rise = Mathf.PosMod(time * SparkSpeed + (float)i / SparkCount, 1.0f);
            var spot = new Vector2(Mathf.Sin(i * 7.3f) * radius * 0.7f, -radius * 0.3f - rise * radius * SparkRise);
            DrawRect(new Rect2(spot - size / 2.0f, size), new Color(SparkColor, 1.0f - rise));
        }
    }

    // Ein Klecks oben auf dem Gegner, von dem Tropfen nach unten laufen und dabei verblassen.
    private void DrawInkDrips(float radius)
    {
        var blot = new Vector2(0.0f, -radius * 0.6f);
        var splat = new Vector2[BlotPoints];
        for (int i = 0; i < BlotPoints; i++)
        {
            splat[i] = blot + Vector2.FromAngle(Mathf.Tau * i / BlotPoints) * (BlotRadius * BlotSpikes[i]);
        }

        DrawColoredPolygon(splat, new Color(InkColor, BlotAlpha));
        // Zwei Spritzer daneben.
        DrawRect(new Rect2(blot + new Vector2(BlotRadius * 1.5f, -BlotRadius * 0.8f), Vector2.One * 3.0f), new Color(InkColor, BlotAlpha));
        DrawRect(new Rect2(blot + new Vector2(-BlotRadius * 1.7f, BlotRadius * 0.3f), Vector2.One * 2.0f), new Color(InkColor, BlotAlpha));
        for (int i = 0; i < DripCount; i++)
        {
            float fall = Mathf.PosMod((float)_age * DripSpeed + (float)i / DripCount, 1.0f);
            var center = new Vector2((i - (DripCount - 1) / 2.0f) * radius * DripSpread,
                Mathf.Lerp(-radius * 0.6f, radius, fall));
            var color = new Color(InkColor, Mathf.Min(1.0f, (1.0f - fall) * 2.0f));
            DrawRect(new Rect2(center - Vector2.One * DripSize / 2.0f, Vector2.One * DripSize), color);
            DrawColoredPolygon(new[]
            {
                center + new Vector2(-DripSize, 0.0f), center + new Vector2(0.0f, -DripSize * 3.0f),
                center + new Vector2(DripSize, 0.0f),
            }, color);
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
