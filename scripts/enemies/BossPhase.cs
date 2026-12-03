using Godot;

// Werte einer Boss-Phase (z. B. Endboss "Der Professor"). Beim Phasenwechsel übernimmt ExamBoss diese Werte
// in seine eigenen Angriffs-Einstellungen; die Angriffslogik (Fächer, Ring, Boden, Sturm, Helfer) bleibt dieselbe.
// Jeder Angriff ist aus, solange sein Intervall 0 ist.
[GlobalClass]
public partial class BossPhase : Resource
{
	[Export] public string PhaseName = "";
	[Export] public Color Tint = new(1, 1, 1);          // Platzhalter-Farbe des Bosses in dieser Phase

	[ExportGroup("Bewegung")]
	[Export] public float Speed = 65f;
	[Export] public float PreferredDistance = 350f;

	[ExportGroup("Geschosse")]
	[Export] public float ProjectileSpeed = 300f;
	[Export] public int ProjectileDamage = 8;
	[Export] public Color ProjectileColor = new(1f, 0.85f, 0.2f);
	[Export] public double AimedInterval = 0;
	[Export] public int AimedShots = 3;
	[Export] public float AimedSpreadDegrees = 20f;
	[Export] public double RingInterval = 0;
	[Export] public int RingCount = 12;

	[ExportGroup("Bodenangriff")]
	[Export] public double GroundInterval = 0;
	[Export] public bool GroundAtPlayer = true;
	[Export] public int GroundScatterCount = 0;
	[Export] public float GroundScatterRadius = 220f;
	[Export] public int GroundLineCount = 0;
	[Export] public double GroundLineStagger = 0.15;
	[Export] public float GroundRadius = 80f;
	[Export] public double GroundWarningTime = 1.0;
	[Export] public int GroundDamage = 15;
	[Export] public Color GroundColor = new(1f, 0.25f, 0.15f);

	[ExportGroup("Sturmangriff")]
	[Export] public double DashInterval = 0;
	[Export] public double DashWindup = 0.8;
	[Export] public float DashSpeed = 520f;
	[Export] public double DashDuration = 0.6;

	[ExportGroup("Helfer")]
	[Export] public PackedScene MinionScene;              // leer = keine Helfer in dieser Phase
	[Export] public double SummonInterval = 6.0;
	[Export] public int MinionsPerSummon = 3;
	[Export] public int MinionMaxAlive = 12;              // höchstens so viele kleine Gegner gleichzeitig, wenn Helfer kommen
	[Export] public int MinionTotal = 0;                  // Helfer insgesamt in dieser Phase (inkl. Eintritt), 0 = unbegrenzt
	[Export] public int EntryMinionCount = 0;             // Helfer am Ende der Wechselpause in diese Phase

	[ExportGroup("Nachschub")]
	// Kontingent der Phase: so viele Gegner kommen insgesamt über den Spawner (außerhalb des Bildes) nach,
	// danach nichts mehr. Nur solange weniger als ReinforcementMaxAlive kleine Gegner leben
	// (alle außer Bossen, Helfer mitgezählt). Typ zufällig nach Gewicht aus ReinforcementMix (FromWeek/UntilWeek egal).
	[Export] public int ReinforcementQuota = 0;           // 0 = kein Nachschub
	[Export] public int ReinforcementMaxAlive = 3;
	[Export] public double ReinforcementInterval = 3.0;
	[Export] public int ReinforcementCount = 1;
	[Export] public double ReinforcementFirstDelay = -1;  // erster Nachschub nach so vielen Sekunden (-1 = ein Intervall)
	[Export] public Godot.Collections.Array<EnemySpawnEntry> ReinforcementMix = new(); // leer = Standard-Gegner
	[Export] public bool DissolveSmallEnemiesOnEnter;     // beim Wechsel in diese Phase lösen sich alle kleinen Gegner auf

	[ExportGroup("Leben")]
	// > 0: Beim Wechsel in diese Phase wird das Leben auf diesen Wert aufgefüllt (neues Maximum), sichtbar
	// während der Wechselpause. 0 = Leben bleibt, wie es ist.
	[Export] public int EnterHealth = 0;
}
