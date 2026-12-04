using Godot;
using System.Collections.Generic;

// Schwierigkeitskurve des Endlos-Modus ab der ersten Woche nach dem Semester (data/Enemies/endless_balance.tres).
// Woche 1-14 kommen weiter unverändert aus SemesterBalance. Danach rechnet diese Resource jeden Wert aus
// Startwert, Zuwachs pro Woche und Grenze, mit n = Woche - letzte Semesterwoche (Woche 15 = n 1).
// Alle Zahlen sind im Inspektor einstellbar, nichts davon steht fest im Code.
[GlobalClass]
public partial class EndlessBalance : Resource
{
	[ExportGroup("Gegner pro Woche")]
	[Export] public int EnemyCountStart = 135;       // Wert bei n = 0 (so viele hatte Woche 14)
	[Export] public float EnemyCountPerWeek = 6f;
	[Export] public int EnemyCountMax = 250;         // 0 = ohne Grenze

	[ExportGroup("Spawn-Intervall")]
	[Export] public double SpawnIntervalStart = 0.85;
	[Export] public double SpawnIntervalPerWeek = -0.015;
	[Export] public double SpawnIntervalMin = 0.5;

	[ExportGroup("Gegner pro Spawn")]
	[Export] public int EnemiesPerSpawnStart = 3;
	[Export] public int WeeksPerExtraEnemyPerSpawn = 10; // alle so viele Wochen einer mehr (0 = nie)
	[Export] public int EnemiesPerSpawnMax = 5;

	[ExportGroup("Gleichzeitig lebende Gegner")]
	[Export] public int MaxEnemiesStart = 74;
	[Export] public float MaxEnemiesPerWeek = 2f;
	[Export] public int MaxEnemiesMax = 100;

	[ExportGroup("Leben normaler Gegner")]
	[Export] public float HealthStart = 2.08f;
	[Export] public float HealthGrowthPerWeek = 0.06f; // pro Woche × (1 + Wert), also +6 %
	[Export] public float HealthMax = 0f;              // 0 = ohne Grenze

	[ExportGroup("Kontaktschaden normaler Gegner")]
	[Export] public float DamageStart = 1.4f;               // = Woche 14 des Semesters
	[Export] public float DamagePerWeek = 0.02f;
	[Export] public float DamageMax = 2f;

	[ExportGroup("Gegnermix")]
	// Zusätzlich zum Semester-Mix (dessen Einträge ohne UntilWeek gelten weiter). FromWeek/UntilWeek = fortlaufende Woche.
	[Export] public Godot.Collections.Array<EnemySpawnEntry> Enemies = new();

	[ExportGroup("Runden")]
	[Export] public int RoundWeeks = 10;                // Wochen pro Runde ab Runde 2 (Runde 1 = das Semester)
	[Export] public int WeeksPerLocation = 2;           // Orte im Kreis: so viele Wochen je Ort
	[Export] public int[] MidtermRoundWeeks = { 4, 8 }; // Woche der Runde mit Zwischenprüfung i (WaveManager.MidtermBosses[i])
	[Export] public double MaxWeekDuration = 300.0;     // Notbremse ab Woche 15 (Semesterwochen: WaveManager.MaxWeekDuration)

	[ExportGroup("Semesterferien")]
	[Export] public double BreakDuration = 8.0;         // Pause nach dem Professor einer Runde
	[Export] public float BreakHealFraction = 0.25f;    // so viel der Max-Leben kommt zurück
	[Export] public bool BreakRefillShield = true;      // Schild ganz auffüllen

	[ExportGroup("Bosse pro Runde")]
	// k = Runde - 1 (Runde 1 = Semester, unverändert). Gilt für Zwischenprüfungen und Professor (alle Phasen).
	[Export] public float BossHealthPerRound = 0.6f;          // Leben × (1 + Wert·k), auch das Auffüllen in Phase 3
	[Export] public float BossIntervalFactorPerRound = 0.9f;  // Angriffs- und Beschwörungs-Intervalle × Wert^k ...
	[Export] public float BossIntervalFactorMin = 0.65f;      // ... aber nie kleiner als dieser Faktor
	[Export] public float BossDamagePerRound = 0.15f;         // Geschoss-, Boden- und Kontaktschaden × (1 + Wert·k) ...
	[Export] public float BossDamageMax = 2f;                 // ... höchstens dieser Faktor (0 = ohne Grenze)
	[Export] public float BossSpeedPerRound = 0.05f;          // Tempo (auch Sturm) + Wert·k ...
	[Export] public float BossSpeedMax = 0.2f;                // ... höchstens so viel mehr
	[Export] public float BossReinforcementPerRound = 0.25f;  // Nachschub-Kontingent je Phase × (1 + Wert·k)
	[Export] public int BossMinionsAlivePerRound = 2;         // gleichzeitige Helfer + Wert·k ...
	[Export] public int BossMinionsAliveMax = 20;             // ... höchstens so viele

	// n für eine Woche: 1 in der ersten Woche nach dem Semester
	public static int WeeksAfter(int week, int semesterWeeks) => Mathf.Max(1, week - semesterWeeks);

	// Werte einer Endlos-Woche (week > semesterWeeks). Liefert jedes Mal ein neues Objekt.
	public WeekBalance ForWeek(int week, int semesterWeeks)
	{
		int n = WeeksAfter(week, semesterWeeks);

		int count = Mathf.RoundToInt(EnemyCountStart + EnemyCountPerWeek * n);
		if (EnemyCountMax > 0) count = Mathf.Min(count, EnemyCountMax);

		int perSpawn = EnemiesPerSpawnStart + (WeeksPerExtraEnemyPerSpawn > 0 ? n / WeeksPerExtraEnemyPerSpawn : 0);
		if (EnemiesPerSpawnMax > 0) perSpawn = Mathf.Min(perSpawn, EnemiesPerSpawnMax);

		int maxEnemies = Mathf.RoundToInt(MaxEnemiesStart + MaxEnemiesPerWeek * n);
		if (MaxEnemiesMax > 0) maxEnemies = Mathf.Min(maxEnemies, MaxEnemiesMax);

		float health = HealthStart * Mathf.Pow(1f + HealthGrowthPerWeek, n);
		if (HealthMax > 0) health = Mathf.Min(health, HealthMax);

		float damage = DamageStart + DamagePerWeek * n;
		if (DamageMax > 0) damage = Mathf.Min(damage, DamageMax);

		return new WeekBalance
		{
			EnemyCount = Mathf.Max(1, count),
			SpawnInterval = Mathf.Max(SpawnIntervalMin, SpawnIntervalStart + SpawnIntervalPerWeek * n),
			EnemiesPerSpawn = Mathf.Max(1, perSpawn),
			MaxEnemies = Mathf.Max(1, maxEnemies),
			HealthMultiplier = health,
			DamageMultiplier = damage,
		};
	}

	// Gegnertypen einer Endlos-Woche: Semester-Mix dieser Woche plus die eigenen Einträge
	public PackedScene[] BuildEnemyList(int week, SemesterBalance semester)
	{
		var list = new List<PackedScene>();
		if (semester != null) list.AddRange(semester.BuildEnemyList(week));
		foreach (EnemySpawnEntry entry in Enemies)
		{
			if (entry == null || !entry.IsActive(week)) continue;
			for (int i = 0; i < entry.Weight; i++)
				list.Add(entry.Scene);
		}
		return list.ToArray();
	}

	// Hinweise auf unsinnige Werte (leer = alles in Ordnung)
	public string[] Validate()
	{
		var problems = new List<string>();
		if (EnemyCountStart <= 0) problems.Add("EnemyCountStart muss größer als 0 sein");
		if (SpawnIntervalMin <= 0) problems.Add("SpawnIntervalMin muss größer als 0 sein");
		if (EnemiesPerSpawnStart <= 0) problems.Add("EnemiesPerSpawnStart muss größer als 0 sein");
		if (MaxEnemiesStart <= 0) problems.Add("MaxEnemiesStart muss größer als 0 sein");
		if (HealthStart <= 0) problems.Add("HealthStart muss größer als 0 sein");
		if (HealthGrowthPerWeek < 0) problems.Add("HealthGrowthPerWeek darf nicht negativ sein");
		if (RoundWeeks <= 0) problems.Add("RoundWeeks muss größer als 0 sein");
		if (WeeksPerLocation <= 0) problems.Add("WeeksPerLocation muss größer als 0 sein");
		if (BreakDuration < 0) problems.Add("BreakDuration darf nicht negativ sein");
		return problems.ToArray();
	}
}
