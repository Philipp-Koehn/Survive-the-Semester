using Godot;
using System.Collections.Generic;

// Schwierigkeitskurve des Semesters als Daten (data/Enemies/semester_balance.tres).
// Der WaveManager liest daraus zu Beginn jeder Woche Spawn-Intervall, Gruppengröße, Obergrenze,
// Leben-Faktor und Gegnermix. Balancing geht damit komplett im Inspektor, ohne Code.
[GlobalClass]
public partial class SemesterBalance : Resource
{
	// Eintrag 0 = Woche 1. Fehlen Wochen, gilt der letzte Eintrag weiter.
	[Export] public Godot.Collections.Array<WeekBalance> Weeks = new();

	// Werte während der Prüfungsphase (nach der letzten Woche)
	[Export] public WeekBalance ExamPhase;

	// Gegnertypen mit "ab Woche" und Gewicht
	[Export] public Godot.Collections.Array<EnemySpawnEntry> Enemies = new();

	public WeekBalance ForWeek(int week)
	{
		if (Weeks.Count == 0) return null;
		return Weeks[Mathf.Clamp(week - 1, 0, Weeks.Count - 1)];
	}

	// Liste für den Spawner: jeder Typ so oft, wie sein Gewicht in dieser Woche zusammen ergibt
	public PackedScene[] BuildEnemyList(int week)
	{
		var list = new List<PackedScene>();
		foreach (EnemySpawnEntry entry in Enemies)
		{
			if (entry == null || !entry.IsActive(week)) continue;
			for (int i = 0; i < entry.Weight; i++)
				list.Add(entry.Scene);
		}
		return list.ToArray();
	}

	// Gibt Hinweise auf unvollständige Daten zurück (leer = alles in Ordnung)
	public List<string> Validate(int totalWeeks)
	{
		var problems = new List<string>();
		if (Weeks.Count < totalWeeks) problems.Add($"nur {Weeks.Count} von {totalWeeks} Wochen eingetragen");
		if (ExamPhase == null) problems.Add("keine Werte für die Prüfungsphase");
		for (int w = 1; w <= totalWeeks; w++)
			if (BuildEnemyList(w).Length == 0) problems.Add($"Woche {w}: kein Gegnertyp aktiv");
		return problems;
	}
}
