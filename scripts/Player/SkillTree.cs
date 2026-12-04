using System;
using Godot;

/// <summary>
/// Data of all weapon skill trees (story 029, design/upgrade-konzept.md, section 2): prices, reset fee and the
/// choices of every weapon. Stored as <c>data/Player/SkillTree.tres</c> so balancing needs no code change.
/// Each tree has the nodes value choice, special choice 1, special choice 2 and ultimate, bought in that order.
/// </summary>
/// <example>
/// <c>SkillChoice choice = tree.Find(weapon.SceneFilePath).GetChoice(1, SkillSide.B);</c>
/// </example>
[GlobalClass]
public partial class SkillTree : Resource
{
    /// <summary>Nodes per weapon.</summary>
    public const int NodeCount = 4;

    /// <summary>The node that unlocks the ultimate. It has one choice only.</summary>
    public const int UltimateNode = NodeCount;

    /// <summary>Title of nodes 1 to 4 in the shop.</summary>
    [Export]
    public string[] NodeTitles { get; set; } = { "Werte", "Spezial 1", "Spezial 2", "Ultimate" };

    /// <summary>Credit price of nodes 1 to 4, the same for every weapon.</summary>
    [Export]
    public int[] Prices { get; set; } = { 70, 120, 160, 220 };

    /// <summary>Credits for resetting the tree of one weapon.</summary>
    [Export]
    public int ResetFee { get; set; } = 150;

    /// <summary>One tree per weapon, in the order the shop shows them.</summary>
    [Export]
    public WeaponSkillTree[] Weapons { get; set; } = Array.Empty<WeaponSkillTree>();

    /// <summary>The number of choices of a node: 2, or 1 for the ultimate.</summary>
    public static int SideCount(int node) => node == UltimateNode ? 1 : 2;

    /// <summary>The tree of the weapon with this scene path, or null when there is none.</summary>
    public WeaponSkillTree Find(string weaponPath)
    {
        foreach (WeaponSkillTree tree in Weapons)
        {
            if (tree.Weapon.ResourcePath == weaponPath)
            {
                return tree;
            }
        }

        return null;
    }
}
