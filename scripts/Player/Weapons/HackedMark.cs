using Godot;

/// <summary>
/// Story 033 (Probe): macht einen vom Laptop gebremsten Gegner ohne Text als "gehackt" erkennbar. Drei senkrechte
/// Streifen aus grünen Nullen und Einsen liegen nebeneinander auf dem Gegner, die Ziffern laufen darin wie beim
/// Matrix-Regen nach unten. Reine Anzeige, ändert weder Schaden noch Tempo.
/// Hängt als Kind am Gegner (folgt ihm, verschwindet mit ihm). Je Gegner gibt es höchstens eine Markierung;
/// jeder <see cref="Apply"/>-Aufruf verlängert sie um einen kurzen Nachlauf, sie ist also genau so lange da,
/// wie die Zone bremst. Insgesamt sind höchstens <c>MaxVisible</c> Markierungen sichtbar.
/// Die Zeit läuft in <c>_PhysicsProcess</c>, in der Level-Up-Pause steht sie still.
/// </summary>
/// <example>
/// <c>HackedMark.Apply(enemy, ZeroTexture, OneTexture);</c>
/// </example>
public partial class HackedMark : Node2D
{
    // Nur Aussehen.
    private const int MarkZ = 2;
    private const int MaxVisible = 12;
    private const double LingerSeconds = 0.15;
    private const int Columns = 3;
    private const float RowSpacing = 13.0f;
    private const float DigitScale = 0.6f;
    private const float Opacity = 0.7f;
    private const float BaseFallSpeed = 30.0f;
    private const float FallSpeedStep = 0.35f;
    private const float ColumnShift = 5.0f;
    // Bildstörung: alle ~1,2 s für ~0,1 s rutschen einzelne Ziffernzeilen seitlich weg und zwei helle Scanlinien laufen quer.
    private const double GlitchEverySeconds = 1.2;
    private const double GlitchSeconds = 0.1;
    private const float GlitchShift = 7.0f;
    private const float ScanlineHeight = 2.0f;
    private const float ScanlineAlpha = 0.5f;
    private static readonly Color ScanlineColor = new(0.75f, 1.0f, 0.8f);
    private static readonly StringName Group = "hacked_marks";

    private Texture2D _zero;
    private Texture2D _one;
    private double _left;
    private double _time;
    private double _glitchOffset;

    /// <summary>
    /// Markiert den Gegner als gehackt, solange dieser Aufruf jeden Frame wiederholt wird. Sterbende und sich
    /// auflösende Gegner werden übergangen, ebenso neue Markierungen über der Obergrenze.
    /// </summary>
    /// <param name="enemy">Der gebremste Gegner.</param>
    /// <param name="zero">Grafik der Null. Null = Schrift.</param>
    /// <param name="one">Grafik der Eins. Null = Schrift.</param>
    public static void Apply(Enemy enemy, Texture2D zero, Texture2D one)
    {
        if (enemy.IsQueuedForDeletion() || enemy.IsDissolving)
        {
            return;
        }

        HackedMark mark = Find(enemy);
        if (mark == null)
        {
            if (enemy.GetTree().GetNodeCountInGroup(Group) >= MaxVisible)
            {
                return;
            }

            mark = new HackedMark
            {
                _zero = zero, _one = one, ZIndex = MarkZ, TextureFilter = WeaponArt.Filter,
                // Nicht alle Gegner flackern im selben Takt.
                _glitchOffset = enemy.GetInstanceId() % 12 * 0.1,
            };
            mark.AddToGroup(Group);
            enemy.AddChild(mark);
        }

        mark._left = LingerSeconds;
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        _time += delta;
        _left -= delta;
        if (_left <= 0)
        {
            QueueFree();
            return;
        }

        QueueRedraw();
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        float radius = GetParent<Enemy>().BodyRadiusCached;
        float height = radius * 2.0f;
        float columnSpacing = height / Columns;
        int rows = Mathf.CeilToInt(height / RowSpacing) + 1;
        float fadeOut = Mathf.Clamp((float)(_left / LingerSeconds), 0.0f, 1.0f);
        double glitchTime = _time + _glitchOffset;
        bool glitch = glitchTime % GlitchEverySeconds < GlitchSeconds;
        int glitchStep = (int)(glitchTime / GlitchEverySeconds);

        for (int c = 0; c < Columns; c++)
        {
            float x = (c - (Columns - 1) / 2.0f) * columnSpacing;
            // Jede Spalte läuft etwas anders schnell und beginnt versetzt.
            float scroll = (float)_time * BaseFallSpeed * (1.0f + FallSpeedStep * c) + c * ColumnShift;
            int first = Mathf.FloorToInt(scroll / RowSpacing);
            float fraction = scroll - first * RowSpacing;
            for (int k = 0; k < rows; k++)
            {
                float t = (k * RowSpacing + fraction) / height;
                if (t <= 0.0f || t >= 1.0f)
                {
                    continue;
                }

                // Die Ziffer behält beim Wandern ihre Nummer, so flackert nichts. Oben und unten blendet sie aus.
                float alpha = Opacity * fadeOut * Mathf.Sin(Mathf.Pi * t);
                int row = k - first + c * Columns;
                float shift = glitch && (row + glitchStep) % 3 == 0 ? (row % 2 == 0 ? GlitchShift : -GlitchShift) : 0.0f;
                DigitProjectile.DrawDigit(this, new Vector2(x + shift, t * height - radius), row, 0.0, alpha,
                    _zero, _one, DigitScale);
            }
        }

        if (glitch)
        {
            for (int i = 0; i < 2; i++)
            {
                float y = -radius + height * ((glitchStep * 0.37f + i * 0.45f + 0.1f) % 1.0f);
                DrawRect(new Rect2(-radius, y, height, ScanlineHeight), new Color(ScanlineColor, ScanlineAlpha * fadeOut));
            }
        }
    }

    private static HackedMark Find(Node enemy)
    {
        foreach (Node child in enemy.GetChildren())
        {
            if (child is HackedMark mark && !mark.IsQueuedForDeletion())
            {
                return mark;
            }
        }

        return null;
    }
}
