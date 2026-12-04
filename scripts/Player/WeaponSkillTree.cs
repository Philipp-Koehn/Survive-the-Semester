using System;
using Godot;

/// <summary>The skill tree of one weapon (story 029, design/upgrade-konzept.md, 2.3).</summary>
[GlobalClass]
public partial class WeaponSkillTree : Resource
{
    /// <summary>The weapon the tree belongs to. Its scene path is the key in the save file.</summary>
    [Export]
    public PackedScene Weapon { get; set; }

    /// <summary>The seven choices in this order: 1A, 1B, 2A, 2B, 3A, 3B, ultimate.</summary>
    [Export]
    public SkillChoice[] Choices { get; set; } = Array.Empty<SkillChoice>();

    /// <summary>The choice of node <paramref name="node"/> (1 to <see cref="SkillTree.NodeCount"/>) on one side.</summary>
    public SkillChoice GetChoice(int node, SkillSide side)
    {
        return Choices[(node - 1) * 2 + (int)side];
    }
}
