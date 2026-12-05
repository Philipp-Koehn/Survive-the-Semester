using Godot;

/// <summary>Art eines <see cref="StateMark"/>.</summary>
public enum StateMarkKind
{
    /// <summary>Laptop, Virus: kleine grüne Viren kreisen um den Gegner.</summary>
    Virus,

    /// <summary>Laptop, Bluescreen: blauer Fehlerbildschirm über dem Gegner.</summary>
    Bluescreen,

    /// <summary>Taschenrechner, Wurzelziehen: ein Wurzelzeichen über dem Gegner.</summary>
    Root,

    /// <summary>Locher, Tacker: zwei Heftklammern am Gegner.</summary>
    Staple,
}

/// <summary>
/// Story 033: zeigt am Gegner ohne Text, welcher Zustand einer Waffe auf ihm liegt (Virus, Bluescreen,
/// Wurzelziehen, Tacker). Reine Anzeige, ändert weder Schaden noch Tempo.
/// Gleiche Bauweise wie <see cref="HackedMark"/>: Kind des Gegners, je Gegner und Art höchstens ein Knoten,
/// jeder <see cref="Apply"/>-Aufruf setzt die Restzeit neu, die Markierung ist also genau so lange da, wie der
/// Zustand wirkt. Je Art sind höchstens <c>MaxVisible</c> Markierungen sichtbar.
/// Die Zeit läuft in <c>_PhysicsProcess</c>, in der Level-Up-Pause steht sie still.
/// </summary>
/// <example>
/// <c>StateMark.Apply(enemy, StateMarkKind.Root, RootSlowDuration);</c>
/// </example>
public partial class StateMark : Node2D
{
    /// <summary>Nachlauf in Sekunden für Zustände, deren Aufruf jeden Frame wiederholt wird (Virus).</summary>
    public const double Linger = 0.15;

    // Nur Aussehen.
    private const int MarkZ = 3;
    private const int MaxVisible = 10;
    private const double FadeSeconds = 0.15;
    private const float Opacity = 0.75f;
    private const float OutlineExtra = 2.0f;
    private const float Pixel = 2.0f;

    private const int VirusCount = 3;
    private const float VirusOrbit = 0.95f;
    private const float VirusTurnsPerSecond = 0.35f;
    private const float VirusScale = 0.4f;
    private const float VirusBobHeight = 2.0f;

    // Bluescreen, Wurzel und Heftklammern sitzen mittig auf dem Körper. Ihre Größe hängt am Gegnerradius:
    // Die Maße unten gelten in eigenen Einheiten, der Faktor gibt die halbe Breite als Anteil des Radius an.
    private const float BluescreenSize = 1.1f;
    private const float ScreenWidth = 26.0f;
    private const float ScreenHeight = 18.0f;
    private const float ScreenBorder = 2.0f;
    private const double GlitchSeconds = 0.08;
    private const float GlitchShift = 1.0f;
    private static readonly Color ScreenBorderColor = new(0.02f, 0.06f, 0.3f);
    private static readonly Color ScreenColor = new(0.1f, 0.3f, 0.9f);
    private static readonly Color ScreenFaceColor = new(0.9f, 0.95f, 1.0f);
    // Augen und Mund in Zellen zu je Pixel x Pixel um die Mitte des Bildschirms.
    private static readonly Vector2I[] FaceCells =
    {
        new(-3, -2), new(2, -2), new(-2, 2), new(-1, 1), new(0, 1), new(1, 2),
    };

    private const float RootSize = 1.0f;
    private const float RootHalfWidth = 9.0f;
    private const float RootWidth = 3.5f;
    private static readonly Vector2[] RootLine =
    {
        new(-9.0f, 1.0f), new(-6.0f, 6.0f), new(-2.0f, -6.0f), new(9.0f, -6.0f),
    };

    private const float StapleSize = 0.6f;
    private const float StapleWidth = 3.0f;
    private const float StapleHalfWidth = 7.0f;
    private const float StapleHalfHeight = 2.5f;
    private static readonly Color StapleColor = new(0.82f, 0.85f, 0.92f);
    private static readonly Color DarkOutlineColor = new(0.2f, 0.22f, 0.3f);
    // Je Heftklammer: Lage als Anteil des Gegnerradius und Drehung.
    private static readonly (Vector2 Spot, float Angle)[] Staples =
    {
        (new Vector2(-0.35f, -0.3f), -0.35f), (new Vector2(0.35f, 0.3f), 0.45f),
    };

    private static readonly StringName[] Groups =
    {
        "state_marks_virus", "state_marks_bluescreen", "state_marks_root", "state_marks_staple",
    };

    private StateMarkKind _kind;
    private Texture2D _texture;
    private double _left;
    private double _time;

    /// <summary>
    /// Zeigt den Zustand am Gegner, bis <paramref name="seconds"/> nach dem letzten Aufruf vergangen sind.
    /// Sterbende und sich auflösende Gegner werden übergangen, ebenso neue Markierungen über der Obergrenze.
    /// </summary>
    /// <param name="enemy">Der Gegner mit dem Zustand.</param>
    /// <param name="kind">Art des Zustands.</param>
    /// <param name="seconds">Sichtbare Zeit, bei Zuständen mit fester Dauer deren Dauer, sonst <see cref="Linger"/>.</param>
    /// <param name="texture">Nur Virus: das Bild eines Virus.</param>
    public static void Apply(Enemy enemy, StateMarkKind kind, double seconds, Texture2D texture = null)
    {
        if (enemy.IsQueuedForDeletion() || enemy.IsDissolving)
        {
            return;
        }

        StateMark mark = Find(enemy, kind);
        if (mark == null)
        {
            StringName group = Groups[(int)kind];
            if (enemy.GetTree().GetNodeCountInGroup(group) >= MaxVisible)
            {
                return;
            }

            mark = new StateMark { _kind = kind, _texture = texture, ZIndex = MarkZ, TextureFilter = WeaponArt.Filter };
            mark.AddToGroup(group);
            enemy.AddChild(mark);
        }

        mark._left = seconds;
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
        float alpha = Opacity * Mathf.Clamp((float)(_left / FadeSeconds), 0.0f, 1.0f);
        switch (_kind)
        {
            case StateMarkKind.Virus:
                DrawViruses(radius, alpha);
                break;
            case StateMarkKind.Bluescreen:
                DrawBluescreen(radius, alpha);
                break;
            case StateMarkKind.Root:
                DrawRoot(radius, alpha);
                break;
            default:
                DrawStaples(radius, alpha);
                break;
        }
    }

    // Die Viren kreisen um den Gegner und wippen leicht, jeder in anderer Phase.
    private void DrawViruses(float radius, float alpha)
    {
        if (_texture == null)
        {
            return;
        }

        for (int i = 0; i < VirusCount; i++)
        {
            float turn = (float)_time * VirusTurnsPerSecond + (float)i / VirusCount;
            Vector2 spot = Vector2.FromAngle(Mathf.Tau * turn) * (radius * VirusOrbit)
                + Vector2.Down * (Mathf.Sin((float)_time * 5.0f + i) * VirusBobHeight);
            WeaponArt.DrawCentered(this, _texture, spot, alpha, VirusScale);
        }
    }

    // Blauer Bildschirm mit traurigem Gesicht mittig auf dem Gegner, der kurz seitlich zuckt.
    private void DrawBluescreen(float radius, float alpha)
    {
        float scale = radius * BluescreenSize / (ScreenWidth / 2.0f);
        float shift = ((int)(_time / GlitchSeconds) % 3 - 1) * GlitchShift;
        DrawSetTransform(new Vector2(shift * scale, 0.0f), 0.0f, Vector2.One * scale);
        var size = new Vector2(ScreenWidth, ScreenHeight);
        DrawRect(new Rect2(-size / 2.0f, size), new Color(ScreenBorderColor, alpha));
        Vector2 inner = size - Vector2.One * (ScreenBorder * 2.0f);
        DrawRect(new Rect2(-inner / 2.0f, inner), new Color(ScreenColor, alpha));
        foreach (Vector2I cell in FaceCells)
        {
            DrawRect(new Rect2(new Vector2(cell.X, cell.Y) * Pixel, new Vector2(Pixel, Pixel)),
                new Color(ScreenFaceColor, alpha));
        }

        DrawSetTransform(Vector2.Zero, 0.0f, Vector2.One);
    }

    // Wurzelzeichen als Linienzug in der Farbe des Taschenrechners, mittig auf dem Gegner.
    private void DrawRoot(float radius, float alpha)
    {
        DrawSetTransform(Vector2.Zero, 0.0f, Vector2.One * (radius * RootSize / RootHalfWidth));
        DrawPolyline(RootLine, new Color(DarkOutlineColor, alpha), RootWidth + OutlineExtra);
        DrawPolyline(RootLine, new Color(CalculatorWeapon.PulseColor, alpha), RootWidth);
        DrawSetTransform(Vector2.Zero, 0.0f, Vector2.One);
    }

    // Zwei Heftklammern, die schräg auf dem Körper stecken.
    private void DrawStaples(float radius, float alpha)
    {
        Vector2[] staple =
        {
            new(-StapleHalfWidth, StapleHalfHeight), new(-StapleHalfWidth, -StapleHalfHeight),
            new(StapleHalfWidth, -StapleHalfHeight), new(StapleHalfWidth, StapleHalfHeight),
        };
        foreach ((Vector2 spot, float angle) in Staples)
        {
            DrawSetTransform(spot * radius, angle, Vector2.One * (radius * StapleSize / StapleHalfWidth));
            DrawPolyline(staple, new Color(DarkOutlineColor, alpha), StapleWidth + OutlineExtra);
            DrawPolyline(staple, new Color(StapleColor, alpha), StapleWidth);
        }

        DrawSetTransform(Vector2.Zero, 0.0f, Vector2.One);
    }

    private static StateMark Find(Node enemy, StateMarkKind kind)
    {
        foreach (Node child in enemy.GetChildren())
        {
            if (child is StateMark mark && mark._kind == kind && !mark.IsQueuedForDeletion())
            {
                return mark;
            }
        }

        return null;
    }
}
