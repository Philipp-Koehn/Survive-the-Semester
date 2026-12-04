using Godot;

// Erzeugt in regelmäßigen Abständen Gegner auf einem Kreis um den Spieler,
// außerhalb des sichtbaren Bereichs, aber immer innerhalb der Arena, nicht in Hindernissen
// und nicht in Bereichen mit NoSpawnZone (z. B. Nebenräume). Geprüft wird der ganze Körper
// des Gegners (Radius seiner Kollisionsform), siehe SpawnPlacement.
// Der Gegnertyp wird zufällig aus einer Liste gewählt. Pro Spawn können mehrere Gegner als Gruppe kommen.
// Intervall, Gruppengröße, Obergrenze und Leben-Faktor setzt der WaveManager aus SemesterBalance.
public partial class EnemySpawner : Node2D
{
	// Jeder Gegner aus dem normalen Spawn (nicht Bosse, nicht Boss-Helfer), z. B. zum Zählen der Woche
	[Signal] public delegate void EnemySpawnedEventHandler(Node2D enemy);
	// Ein Gegner ist aus einem anderen entstanden (Teilung des Hausaufgabenstapels). Kommt sofort beim Tod
	// von "parent", der neue Gegner wird erst am Ende des Frames eingefügt. Zählt nicht zum Kontingent.
	[Signal] public delegate void OffspringSpawnedEventHandler(Node2D child, Node2D parent);

	[Export] public PackedScene[] EnemyScenes = new PackedScene[0]; // mögliche Gegnertypen
	[Export] public double SpawnInterval = 1.5;   // Sekunden zwischen zwei Spawns
	[Export] public float SpawnDistance = 700f;   // Abstand zum Spieler (außerhalb des Bildschirms)
	[Export] public int MaxEnemies = 50;          // Obergrenze gleichzeitig lebender Gegner
	[Export] public int EnemiesPerSpawn = 1;      // so viele Gegner pro Spawn

	// Kontingent der laufenden Woche: so viele Gegner werden insgesamt gespawnt. -1 = ohne Ende (Prüfungsphase).
	public int SpawnQuota { get; private set; } = -1;
	public int SpawnedCount { get; private set; }
	public bool QuotaReached => SpawnQuota >= 0 && SpawnedCount >= SpawnQuota;

	// Faktor auf die Leben normaler Gegner, wird vom WaveManager pro Woche gesetzt (Bosse ausgenommen)
	public float HealthMultiplier { get; set; } = 1f;
	// Faktor auf den Kontaktschaden normaler Gegner (Endlos-Modus), ebenfalls vom WaveManager gesetzt
	public float DamageMultiplier { get; set; } = 1f;

	private double _timeLeft;
	private Node2D _player;
	private readonly RandomNumberGenerator _rng = new();

	public override void _Ready()
	{
		_rng.Randomize();
		_timeLeft = SpawnInterval;
		AddToGroup("enemy_spawner"); // Gegner lesen hier den HealthMultiplier
	}

	public override void _Process(double delta)
	{
		if (!EnsurePlayer()) return;

		_timeLeft -= delta;
		if (_timeLeft > 0) return;
		_timeLeft = SpawnInterval;

		if (QuotaReached) return;
		int room = MaxEnemies - GetTree().GetNodesInGroup("enemies").Count;
		if (room <= 0) return;   // Obergrenze erreicht: später nachholen, nichts geht verloren

		if (EnemyScenes.Length == 0)
		{
			GD.PushWarning("EnemySpawner: Keine Gegnertypen in EnemyScenes eingetragen!");
			return;
		}

		// Gruppe: jeder Gegner mit eigenem Typ und eigener Position, nie über die Obergrenze
		int count = Mathf.Min(EnemiesPerSpawn, room);
		if (SpawnQuota >= 0)
			count = Mathf.Min(count, SpawnQuota - SpawnedCount);
		for (int i = 0; i < count; i++)
		{
			Node2D enemy = SpawnScene(EnemyScenes[_rng.RandiRange(0, EnemyScenes.Length - 1)]);
			if (enemy == null) continue; // nicht gezählt, wird beim nächsten Spawn nachgeholt
			SpawnedCount++;
			EmitSignal(SignalName.EnemySpawned, enemy);
		}
	}

	// Startet ein neues Kontingent (Woche): count Gegner, -1 = ohne Ende
	public void StartQuota(int count)
	{
		SpawnQuota = count;
		SpawnedCount = 0;
	}

	// Beendet das laufende Kontingent: Es wird nichts mehr nachgespawnt, der Zähler bleibt erhalten
	public void StopQuota()
	{
		SpawnQuota = SpawnedCount;
	}

	// Freie Stelle im Spawn-Abstand um den Spieler für einen vorhandenen Körper (z. B. Nachzügler holen)
	public Vector2 FindPositionNearPlayer(Node2D body)
	{
		if (!EnsurePlayer()) return body.GlobalPosition;
		return FindSpawnPosition(SpawnPlacement.BodyRadius(body));
	}

	// Stelle für einen Boss nahe "desired": ganzer Körper frei und mindestens minPlayerDistance vom Spieler.
	// Ist die Stelle blockiert, die nächste freie; ist sie zu nah am Spieler, wird sie vom Spieler weg verschoben.
	public Vector2 FindBossPosition(Vector2 desired, float radius, float minPlayerDistance)
	{
		var arena = GetTree().GetFirstNodeInGroup("arena") as ArenaFloor;
		if (arena != null) desired = arena.ClampInside(desired, radius);
		Vector2 pos = SpawnPlacement.FindFreeNear(GetTree(), desired, radius);
		if (!EnsurePlayer() || pos.DistanceTo(_player.GlobalPosition) >= minPlayerDistance) return pos;

		// zu nah: auf dem Kreis um den Spieler die freie Stelle suchen, die "desired" am nächsten liegt
		Vector2 best = pos;
		float bestDistance = float.MaxValue;
		for (int i = 0; i < 36; i++)
		{
			Vector2 candidate = _player.GlobalPosition + Vector2.FromAngle(Mathf.Tau * i / 36) * minPlayerDistance;
			if (!SpawnPlacement.IsFree(GetTree(), candidate, radius)) continue;
			float d = candidate.DistanceTo(desired);
			if (d < bestDistance) { bestDistance = d; best = candidate; }
		}
		return best;
	}

	// Neuer Gegner aus einem sterbenden (Teilung): sofort melden (WaveManager zählt ihn zur Woche, solange der
	// Elternteil noch da ist), einfügen erst am Ende des Frames. Der Tod passiert oft mitten in der
	// Treffer-Erkennung der Physik, dort darf kein neuer Körper dazukommen.
	public void AddOffspring(Node2D child, Vector2 position, Node2D parent)
	{
		if (child == null) return;
		EmitSignal(SignalName.OffspringSpawned, child, parent);
		Callable.From(() =>
		{
			if (!IsInstanceValid(child)) return;
			if (!IsInsideTree()) { child.Free(); return; }
			PlaceAt(child, position);
		}).CallDeferred();
	}

	// Erzeugt einen Gegner der Szene genau an einer Stelle (z. B. Boss am Ort des vorherigen)
	public Node2D SpawnSceneAt(PackedScene scene, Vector2 position) =>
		scene == null ? null : PlaceAt(scene.Instantiate<Node2D>(), position);

	// Fügt einen schon erzeugten, noch nicht eingefügten Gegner genau an einer Stelle ein
	// (der WaveManager passt Bosse im Endlos-Modus vorher an)
	public Node2D PlaceAt(Node2D enemy, Vector2 position)
	{
		if (enemy == null) return null;
		GetParent().AddChild(enemy);
		enemy.GlobalPosition = position;
		return enemy;
	}

	// Normale Spawn-Stelle (Abstand SpawnDistance um den Spieler) für einen Körper mit diesem Radius
	public Vector2 FindSpawnPositionForRadius(float radius) => EnsurePlayer() ? FindSpawnPosition(radius) : Vector2.Zero;

	// Erzeugt einen Gegner der angegebenen Szene außerhalb des Bildschirms, an einer Stelle,
	// an der sein ganzer Körper frei steht. Wird auch vom WaveManager für Bosse genutzt
	// (ohne MaxEnemies-Grenze).
	public Node2D SpawnScene(PackedScene scene)
	{
		if (scene == null || !EnsurePlayer()) return null;
		return Place(scene.Instantiate<Node2D>());
	}

	// Wie SpawnScene, aber für einen schon erzeugten, noch nicht eingefügten Gegner
	public Node2D Place(Node2D enemy)
	{
		if (enemy == null) return null;
		if (!EnsurePlayer())
		{
			enemy.Free();
			return null;
		}
		Vector2 pos = FindSpawnPosition(SpawnPlacement.BodyRadius(enemy));
		GetParent().AddChild(enemy);
		enemy.GlobalPosition = pos;
		return enemy;
	}

	// Sucht einen Punkt im Abstand SpawnDistance zum Spieler, an dem der ganze Körper (radius)
	// in der Arena liegt, mindestens WallMargin von der Wand, und kein Hindernis oder keine
	// NoSpawnZone berührt. Findet sich so keiner (Spieler in einer Ecke oder im Nebenraum),
	// wird ab einem in die Arena geschobenen Punkt die nächste freie Stelle gesucht.
	private Vector2 FindSpawnPosition(float radius)
	{
		var arena = GetTree().GetFirstNodeInGroup("arena") as ArenaFloor;
		const float wallDistance = 100f;                        // Mittelpunkt mindestens so weit von der Wand
		float extraMargin = Mathf.Max(0f, wallDistance - radius); // zusätzlich zum Radius

		for (int i = 0; i < 20; i++)
		{
			float angle = _rng.RandfRange(0f, Mathf.Tau);
			Vector2 pos = _player.GlobalPosition + Vector2.FromAngle(angle) * SpawnDistance;
			if (SpawnPlacement.IsFree(GetTree(), pos, radius, extraMargin))
				return pos;
		}

		// Notlösung: Punkt in die Arena schieben und von dort die nächste freie Stelle suchen
		Vector2 fallback = _player.GlobalPosition
						 + Vector2.FromAngle(_rng.RandfRange(0f, Mathf.Tau)) * SpawnDistance;
		if (arena != null)
			fallback = arena.ClampInside(fallback, radius + extraMargin);
		return SpawnPlacement.FindFreeNear(GetTree(), fallback, radius, extraMargin);
	}

	// Sucht den Spieler, falls er noch nicht bekannt ist
	private bool EnsurePlayer()
	{
		if (_player == null || !IsInstanceValid(_player))
			_player = GetTree().GetFirstNodeInGroup("player") as Node2D;
		return _player != null;
	}
}
