using Godot;

/// <summary>
/// Lets mouse and keyboard share one selection: a button takes the focus when the mouse moves over it.
/// Real motion is required, so a resting cursor, or buttons still being laid out under it,
/// cannot steal the focus that was set for the keyboard.
/// </summary>
public static class HoverFocus
{
    /// <summary>Makes <paramref name="button"/> take the focus on mouse motion over it.</summary>
    public static void Follow(Button button)
    {
        button.GuiInput += @event =>
        {
            if (@event is InputEventMouseMotion motion && motion.Relative != Vector2.Zero && !button.HasFocus())
            {
                button.GrabFocus();
            }
        };
    }
}
