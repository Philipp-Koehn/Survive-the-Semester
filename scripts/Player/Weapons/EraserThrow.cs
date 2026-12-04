using System.Collections.Generic;
using Godot;

/// <summary>
/// Was alle Gummis eines Wurfs teilen (nach der Krümel-Teilung sind es mehrere), inklusive der Skilltree-Wahlen
/// aus Story 029 (design/upgrade-konzept.md, 2.4). Die Standardwerte bedeuten: keine Wahl.
/// </summary>
public sealed class EraserThrow
{
    /// <summary>Bumerang: nach dem letzten Treffer fliegt das Gummi zum Spieler zurück.</summary>
    public bool Returns { get; init; }

    /// <summary>Bumerang: nach so vielen Sekunden Rückflug verschwindet das Gummi spätestens.</summary>
    public double MaxReturnSeconds { get; init; }

    /// <summary>Radierschwung: so viel mehr Schaden macht jeder Treffer als der vorige. 0 = ohne.</summary>
    public float SwingBonus { get; init; }

    /// <summary>Übereifer: wird nach jedem Treffer aufgerufen. Null = ohne.</summary>
    public System.Action OnHit { get; init; }

    /// <summary>Krümelspur: die gemeinsame Spur. Null = ohne.</summary>
    public CrumbTrail Trail { get; init; }

    /// <summary>Bumerang: Symbol am Wendepunkt. Null = keins.</summary>
    public Texture2D ReturnSymbol { get; init; }

    /// <summary>Radierschwung: Symbol an jedem verstärkten Treffer. Null = keins.</summary>
    public Texture2D SwingSymbol { get; init; }

    /// <summary>Gegner, die auf einem Rückflug schon getroffen wurden (Instanz-IDs).</summary>
    public HashSet<ulong> ReturnHits { get; } = new();

    /// <summary>Treffer dieses Wurfs bisher.</summary>
    public int HitCount { get; private set; }

    /// <summary>Zählt einen Treffer und gibt seinen Schaden zurück.</summary>
    public int CountHit(int baseDamage)
    {
        int damage = Mathf.RoundToInt(baseDamage * Mathf.Pow(1.0f + SwingBonus, HitCount));
        HitCount++;
        return damage;
    }
}
