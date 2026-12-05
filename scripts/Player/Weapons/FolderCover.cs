using Godot;

/// <summary>
/// Story 033 (Aktenordner, Locher 3B): beim Nachladen des Schilds erscheint kurz ein Ordner vor der Figur, klappt auf
/// (der Deckel schwingt an der Rückenkante zur Seite, ein Blatt wird sichtbar) und blendet wieder aus. Reine Anzeige, ohne Kreis. Als Kind der Waffe folgt er dem Spieler und steht in der Level-Up-Pause still.
/// Es ist höchstens ein Ordner gleichzeitig da, ein weiterer Treffer in dieser Zeit startet ihn nicht neu.
/// </summary>
/// <example>
/// <c>FolderCover.Spawn(weapon, texture);</c>
/// </example>
public partial class FolderCover : Node2D
{
    // Nur Aussehen. Über Gegnern und Spieler, damit der Ordner vor der Figur liegt.
    private const int FolderZ = 5;
    private const int MaxVisible = 1;
    private const double Seconds = 0.8;
    private const float CenterY = 6.0f;
    // Anteil der Zeit, in dem der Deckel aufschwingt; danach bleibt der Ordner offen und blendet aus.
    private const float OpenPortion = 0.3f;
    private const float OpenCoverWidth = 0.14f;
    private static readonly Color BackTint = new(0.7f, 0.7f, 0.7f);
    private static readonly Color PaperColor = new(1.0f, 0.97f, 0.88f);
    private const float Opacity = 0.92f;
    private static readonly StringName Group = "folder_shield";

    private Texture2D _texture;
    private double _age;

    /// <summary>Lässt einen Ordner vor der Mitte von <paramref name="parent"/> erscheinen und verschwinden. Läuft schon einer, passiert nichts.</summary>
    /// <param name="parent">Knoten (die Waffe), dessen Ursprung der Spieler ist.</param>
    /// <param name="texture">Bild des geschlossenen Ordners (Higgsfield, vierfache Spielgröße).</param>
    public static void Spawn(Node parent, Texture2D texture)
    {
        if (parent.GetTree().GetNodeCountInGroup(Group) >= MaxVisible)
        {
            return;
        }

        var folder = new FolderCover { ZIndex = FolderZ, TextureFilter = WeaponArt.Filter, _texture = texture };
        folder.AddToGroup(Group);
        parent.AddChild(folder);
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        _age += delta;
        if (_age >= Seconds)
        {
            QueueFree();
            return;
        }

        QueueRedraw();
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        float p = Mathf.Clamp((float)(_age / Seconds), 0.0f, 1.0f);
        float t = Mathf.Min(1.0f, p / OpenPortion);
        float open = 1.0f - (1.0f - t) * (1.0f - t);
        float alpha = Opacity * Mathf.Min(1.0f, Mathf.Min(p * 8.0f, (1.0f - p) * 4.0f));
        Vector2 size = _texture.GetSize() / WeaponArt.PixelsPerUnit;
        var origin = new Vector2(-size.X / 2.0f, CenterY - size.Y / 2.0f);

        // Rückwand und Blatt liegen hinten, der Deckel davor wird zur Rückenkante hin schmaler.
        DrawTextureRect(_texture, new Rect2(origin, size), false, BackTint with { A = alpha });
        DrawRect(new Rect2(origin + size * new Vector2(0.12f, 0.22f), size * new Vector2(0.76f, 0.66f)),
            PaperColor with { A = alpha * open });
        float coverWidth = size.X * Mathf.Lerp(1.0f, OpenCoverWidth, open);
        DrawTextureRect(_texture, new Rect2(origin, new Vector2(coverWidth, size.Y)), false, new Color(1.0f, 1.0f, 1.0f, alpha));
    }
}
