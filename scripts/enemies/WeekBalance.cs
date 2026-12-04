using Godot;

// Werte einer Semesterwoche (bzw. der Prüfungsphase) für den Spawner.
// Liegt als Teil von SemesterBalance in data/Enemies/semester_balance.tres und ist im Inspektor einstellbar.
[GlobalClass]
public partial class WeekBalance : Resource
{
	[Export] public int EnemyCount = 30;          // Gegner dieser Woche; sind alle erledigt, ist die Woche geschafft
	                                              // (in der Prüfungsphase ohne Bedeutung: dort spawnen Gegner bis zum Endboss)
	[Export] public double SpawnInterval = 1.5;   // Sekunden zwischen zwei Spawns
	[Export] public int EnemiesPerSpawn = 1;      // so viele Gegner pro Spawn (als Gruppe)
	[Export] public int MaxEnemies = 50;          // Obergrenze gleichzeitig lebender Gegner (inkl. Bosse und Helfer)
	[Export] public float HealthMultiplier = 1f;  // Faktor auf die Leben normaler Gegner
	[Export] public float DamageMultiplier = 1f;  // Faktor auf den Kontaktschaden normaler Gegner (Endlos-Modus, im Semester 1)

	// Gegner pro Sekunde (für Vergleiche und die Doku)
	public double SpawnRate => SpawnInterval > 0 ? EnemiesPerSpawn / SpawnInterval : 0;
}
