using Godot;

/// <summary>
/// Story 029: zeigt kurz das Symbol einer Skilltree-Wahl und entfernt sich dann selbst. Reine Anzeige.
/// Je Elternknoten und Schlüssel gibt es höchstens eines, ein neuer Aufruf frischt es nur auf; insgesamt sind
/// es höchstens <c>MaxVisible</c>. So erzeugen häufig auslösende Effekte nicht beliebig viele Knoten.
/// Als Kind einer Waffe oder eines Gegners steht es in der Level-Up-Pause still.
/// </summary>
/// <example>
/// <c>SkillSymbol.Show(enemy, "stift3", symbol, new Vector2(0, -30), 0.5, 0.75f);</c>
/// </example>
public partial class SkillSymbol : Node2D
{
    // Nur Aussehen.
    private const int SymbolZ = 4;
    private const int MaxVisible = 16;
    private const double FadeSeconds = 0.2;
    private const float Opacity = 0.9f;
    private static readonly StringName Group = "skill_symbols";

    private StringName _key;
    private Texture2D _texture;
    private double _left;
    private float _drawScale;

    /// <summary>Zeigt <paramref name="texture"/> an <paramref name="parent"/>. Ohne Bild passiert nichts.</summary>
    /// <param name="parent">Knoten, der das Symbol trägt und dem es folgt.</param>
    /// <param name="key">Name der Anzeige, je Elternknoten eindeutig.</param>
    /// <param name="texture">Das Symbol.</param>
    /// <param name="position">Position relativ zum Elternknoten, mit <paramref name="isTopLevel"/> in der Welt.</param>
    /// <param name="seconds">Sichtbare Zeit.</param>
    /// <param name="drawScale">Größe, 1 = 32 Pixel.</param>
    /// <param name="isTopLevel">True: bleibt an der Weltposition stehen.</param>
    public static void Show(Node2D parent, StringName key, Texture2D texture, Vector2 position, double seconds,
        float drawScale = 1.0f, bool isTopLevel = false)
    {
        if (texture == null || parent.IsQueuedForDeletion() || (parent is Enemy enemy && enemy.IsDissolving))
        {
            return;
        }

        SkillSymbol symbol = Find(parent, key);
        if (symbol == null)
        {
            if (parent.GetTree().GetNodeCountInGroup(Group) >= MaxVisible)
            {
                return;
            }

            symbol = new SkillSymbol
            {
                _key = key,
                TopLevel = isTopLevel,
                ZIndex = SymbolZ,
                TextureFilter = WeaponArt.Filter,
            };
            symbol.AddToGroup(Group);
            parent.AddChild(symbol);
        }

        symbol._texture = texture;
        symbol._left = seconds;
        symbol._drawScale = drawScale;
        symbol.Position = position;
        symbol.QueueRedraw();
    }

    /// <inheritdoc/>
    public override void _PhysicsProcess(double delta)
    {
        _left -= delta;
        if (_left <= 0)
        {
            QueueFree();
            return;
        }

        if (_left < FadeSeconds)
        {
            QueueRedraw();
        }
    }

    /// <inheritdoc/>
    public override void _Draw()
    {
        float alpha = Opacity * Mathf.Clamp((float)(_left / FadeSeconds), 0.0f, 1.0f);
        WeaponArt.DrawCentered(this, _texture, Vector2.Zero, alpha, _drawScale);
    }

    private static SkillSymbol Find(Node parent, StringName key)
    {
        foreach (Node child in parent.GetChildren())
        {
            if (child is SkillSymbol symbol && symbol._key == key && !symbol.IsQueuedForDeletion())
            {
                return symbol;
            }
        }

        return null;
    }
}
