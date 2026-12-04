using Godot;

/// <summary>The side of an either-or node of a weapon skill tree.</summary>
public enum SkillSide
{
    /// <summary>The first choice, and the only one of the ultimate node.</summary>
    A,

    /// <summary>The second choice.</summary>
    B,
}

/// <summary>The weapon value a skill choice changes (design/upgrade-konzept.md, 2.3, node 1).</summary>
public enum SkillStat
{
    /// <summary>No plain value: a special effect or the ultimate.</summary>
    None,

    /// <summary>More damage: <see cref="SkillChoice.Value"/> is the share added at every hit (0.2 = +20 %).</summary>
    Damage,

    /// <summary>Shorter cooldown: <see cref="SkillChoice.Value"/> is the share taken off (0.15 = -15 %).</summary>
    Cooldown,

    /// <summary>More range or radius: <see cref="SkillChoice.Value"/> is the share added.</summary>
    Range,

    /// <summary>Longer effect (laptop zone, coffee buff): <see cref="SkillChoice.Value"/> is in seconds.</summary>
    Duration,
}

/// <summary>
/// One choice of a weapon skill tree (story 029): what the shop shows and, for the value choices, what it changes.
/// The description is plain text, so keep it in step with <see cref="Value"/>.
/// </summary>
[GlobalClass]
public partial class SkillChoice : Resource
{
    /// <summary>Display name.</summary>
    [Export]
    public string Name { get; set; } = "";

    /// <summary>What the choice does, shown in the shop.</summary>
    [Export(PropertyHint.MultilineText)]
    public string Description { get; set; } = "";

    /// <summary>The weapon value this choice changes.</summary>
    [Export]
    public SkillStat Stat { get; set; } = SkillStat.None;

    /// <summary>Size of the change, see <see cref="SkillStat"/>.</summary>
    [Export]
    public float Value { get; set; }

    /// <summary>Icon of the choice in the shop. The two special nodes also show it in the game.</summary>
    [Export]
    public Texture2D Symbol { get; set; }
}
