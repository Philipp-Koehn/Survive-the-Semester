using Godot;

// Ein Gegnertyp im Semester: ab welcher Woche (bis welche) und wie häufig er vorkommt.
// Mehrere Einträge für denselben Typ addieren sich (z. B. Deadline ab Woche 3 und nochmal ab Woche 9).
[GlobalClass]
public partial class EnemySpawnEntry : Resource
{
	[Export] public PackedScene Scene;
	[Export] public int FromWeek = 1;
	[Export] public int UntilWeek = 0;   // 0 = bis zum Ende, gilt auch in der Prüfungsphase
	[Export] public int Weight = 1;      // relative Häufigkeit

	public bool IsActive(int week) => Scene != null && week >= FromWeek && (UntilWeek <= 0 || week <= UntilWeek);
}
