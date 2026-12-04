using Godot;

// Basis-Gegner: läuft direkt auf den Spieler zu und macht Kontaktschaden.
// Alle Gegnertypen (Deadline, Hausaufgaben-Stapel, Trittbrettfahrer, Müdigkeit, Bosse) bauen hierauf auf.
// Untertypen ändern das Verhalten über GetMoveDirection, GetMoveSpeed und OnPlayerContact.
// Ohne Wegfindung: Steckt ein Gegner an einem Hindernis fest, nimmt er einen Umweg über die nächste
// Ecke bzw. Seite des Hindernisses (siehe UpdateDetour). Alle Hindernisse sind Rechtecke oder Kreise.
// Gegner liegen auf einer eigenen Kollisionsebene (EnemyLayer) und laufen durcheinander hindurch.
// Mit Spieler, Hindernissen und Wänden (Ebene 1) kollidieren sie weiter. Damit sie nicht zu einem Klumpen
// verschmelzen, schieben sie sich weich auseinander (EnemySeparation), das blockiert nie.
public partial class Enemy : CharacterBody2D
{
	// Wird ausgelöst, wenn der Gegner stirbt (z. B. für Bosse, XP, Statistik)
	[Signal] public delegate void DiedEventHandler(Enemy enemy);
	// Sturmangriff beginnt (Aufladen startet), z. B. für einen Sound (Tim). Lösen Hausaufgabenstapel und Bosse aus.
	[Signal] public delegate void DashStartedEventHandler(Enemy enemy);
	// Schuss bzw. Salve abgefeuert (Müdigkeit, Bosse), z. B. für einen Sound (Tim)
	[Signal] public delegate void ShotEventHandler(Enemy enemy);

	// Kollisionsebenen: Ebene 1 = Spieler, Hindernisse, Wände, Türen. Ebene 3 = Gegner.
	public const uint WorldLayer = 1;
	public const uint EnemyLayer = 1 << 2;

	[Export] public float Speed = 120f;
	[Export] public int MaxHealth = 10;
	[Export] public int ContactDamage = 5;
	[Export] public double DamageCooldown = 1.0;
	// Faktor auf die Kill-XP dieses Gegners (1 = normal). Abgespaltene Gegner (Hausaufgabenstapel) 0,5,
	// später Elite-Gegner mehr. Das ExperienceSystem (Philipp) liest ihn beim Kill, siehe docs/gegner-ki.md Abschnitt 47.
	[Export] public float XpMultiplier = 1f;

	[ExportGroup("Auseinanderschieben")]
	[Export] public float SeparationStrength = 200f;  // Schub in px/s bei voller Überlappung
	[Export] public float SeparationMaxFactor = 0.5f; // höchstens dieser Anteil des eigenen Tempos
	[ExportGroup("")]

	public int Health { get; protected set; }

	// Zwischenziel, z. B. eine Tür, wenn Spieler und Gegner in verschiedenen Räumen sind.
	// Wird von SideRoom gesetzt und gelöscht. null = direkt zum Spieler.
	public Vector2? Waypoint { get; set; }

	protected Node2D Player;
	private double _cooldownLeft;
	private double _contactGrace;
	private double _graceLeft;

	// Schutz nach dem Erscheinen: so lange kein Kontaktschaden (z. B. abgespaltene Deadlines neben dem Spieler).
	// Vor dem Einfügen aufrufen; der Gegner ist in der Zeit halb durchsichtig und wird dann deutlich.
	public void SetContactGrace(double seconds)
	{
		_contactGrace = Mathf.Max(0, seconds);
		_graceLeft = _contactGrace;
	}

	// Noch Schutz übrig? (für Tests)
	public bool HasContactGrace => _graceLeft > 0;

	// Tempo-Faktoren von Zonen (z. B. Rasensprenger, Ruhezone), je Quelle einer. Der kleinste gilt.
	private readonly System.Collections.Generic.Dictionary<ulong, float> _speedModifiers = new();

	public float SpeedFactor
	{
		get
		{
			float factor = 1f;
			foreach (float f in _speedModifiers.Values)
				factor = Mathf.Min(factor, f);
			return factor;
		}
	}

	public void SetSpeedModifier(GodotObject source, float factor) => _speedModifiers[source.GetInstanceId()] = factor;
	public void ClearSpeedModifier(GodotObject source) => _speedModifiers.Remove(source.GetInstanceId());

	// Darf der Gegner gerade einem Wegpunkt folgen? (Der fliehende Trittbrettfahrer z. B. nicht)
	protected virtual bool FollowsWaypoints => true;

	// Darf der Gegner gerade Umwege um Hindernisse nehmen? (nicht auf der Flucht, nicht im Sturmangriff)
	protected virtual bool UsesDetours => true;

	// ---------- Umweg über die Ecke ----------
	private const double BlockedWindow = 0.3;         // Fortschritt wird über dieses Zeitfenster gemessen
	private const float BlockedProgress = 0.3f;       // "fest" = im Fenster weniger als 30 % des möglichen Wegs
	private const double MinMaxDetourTime = 1.5;      // Umweg spätestens nach (Weglänge / Tempo) × 1,5 + 0,5 s beenden, mindestens so lange
	private const double MinDetourTime = 0.25;        // gegen Zappeln: Umweg gilt mindestens so lange
	private const double SideMemoryExtra = 1.0;       // Seite merken: Umweg-Dauer plus so lange
	private const float DetourMargin = 16f;           // Abstand zur Ecke zusätzlich zum eigenen Radius
	private readonly System.Collections.Generic.List<Vector2> _detourPoints = new();
	private double _detourTime;
	private double _detourMaxTime;
	private double _windowTime;
	private float _windowExpected;
	private Vector2 _windowStart;
	private CollisionShape2D _windowObstacle;
	private Vector2 _windowNormal;
	private double _sightCheckLeft;
	private Vector2 _lastPosition;
	private float _bodyRadius = -1f;
	private ulong _sideObstacleId;
	private int _sideChoice;
	private double _sideMemoryLeft;
	public bool HasDetour => _detourPoints.Count > 0;
	public System.Collections.Generic.IReadOnlyList<Vector2> DetourPoints => _detourPoints;
	// Für Tests und spätere Debug-Anzeige: aktuelle Umweg-Punkte als Godot-Array
	public Godot.Collections.Array<Vector2> GetDetourPoints() => new(_detourPoints);

	// Normale Gegner werden mit jeder Woche zäher (Faktor kommt vom EnemySpawner), Bosse nicht
	protected virtual bool ScalesWithWeek => true;

	public override void _Ready()
	{
		if (ScalesWithWeek && GetTree().GetFirstNodeInGroup("enemy_spawner") is EnemySpawner spawner)
		{
			MaxHealth = Mathf.Max(1, Mathf.RoundToInt(MaxHealth * spawner.HealthMultiplier));
			if (ContactDamage > 0 && !Mathf.IsEqualApprox(spawner.DamageMultiplier, 1f))
				ContactDamage = Mathf.Max(1, Mathf.RoundToInt(ContactDamage * spawner.DamageMultiplier));
		}

		Health = MaxHealth;
		AddToGroup("enemies");

		// Eigene Ebene: Gegner sehen nur Ebene 1 (Spieler, Hindernisse, Wände), nicht einander
		CollisionLayer = EnemyLayer;
		CollisionMask = WorldLayer;

		if (_contactGrace > 0)
		{
			Modulate = new Color(Modulate, 0.45f);
			CreateTween().TweenProperty(this, "modulate:a", 1f, _contactGrace);
		}
	}

	// Wird weich von anderen Gegnern weggeschoben? (Bosse nicht, im Sturmangriff und auf dem Weg zur Tür nicht)
	protected virtual bool UsesSeparation => !(Waypoint.HasValue && FollowsWaypoints);

	// Für Untertypen: Umweg und Messfenster neu beginnen (z. B. nach einem Sturmangriff)
	protected void ResetDetourState()
	{
		_detourPoints.Clear();
		ResetWindow();
	}

	public float BodyRadiusCached => _bodyRadius >= 0 ? _bodyRadius : (_bodyRadius = SpawnPlacement.BodyRadius(this));

	public override void _PhysicsProcess(double delta)
	{
		if (Player == null || !IsInstanceValid(Player))
		{
			Player = GetTree().GetFirstNodeInGroup("player") as Node2D;
			if (Player == null) return;
		}

		// Verfolgungs-KI: Standard ist direkt in Richtung Spieler.
		// Vorrang: Wegpunkt (Nebenraum) > Umweg um ein Hindernis > eigene Richtung des Typs
		Vector2 direction;
		if (Waypoint is Vector2 waypoint && FollowsWaypoints)
			direction = GlobalPosition.DirectionTo(waypoint);
		else if (_detourPoints.Count > 0 && UsesDetours)
			direction = GlobalPosition.DirectionTo(_detourPoints[0]);
		else
			direction = GetMoveDirection();

		float speed = GetMoveSpeed() * SpeedFactor;
		Velocity = direction * speed;
		if (UsesSeparation && this is not Boss)
			Velocity += EnemySeparation.Push(this, Mathf.Max(speed, Speed));
		_lastPosition = GlobalPosition;
		MoveAndSlide();
		UpdateDetour(delta, speed * (float)delta);

		// Kontakt mit Abklingzeit
		_cooldownLeft -= delta;
		_graceLeft -= delta;
		for (int i = 0; i < GetSlideCollisionCount(); i++)
		{
			if (GetSlideCollision(i).GetCollider() is Node hit
				&& hit.IsInGroup("player")
				&& _cooldownLeft <= 0
				&& _graceLeft <= 0)
			{
				OnPlayerContact(hit);
				_cooldownLeft = DamageCooldown;
			}
		}
	}

	// Richtung, in die der Gegner läuft (Länge 1 oder 0)
	protected virtual Vector2 GetMoveDirection()
	{
		return GlobalPosition.DirectionTo(Player.GlobalPosition);
	}

	protected virtual float GetMoveSpeed()
	{
		return Speed;
	}

	// Was beim Berühren des Spielers passiert (höchstens alle DamageCooldown Sekunden)
	protected virtual void OnPlayerContact(Node player)
	{
		player.Call("TakeDamage", ContactDamage);
	}

	// Erkennt Feststecken und plant bzw. beendet den Umweg
	private void UpdateDetour(double delta, float expectedMove)
	{
		_sideMemoryLeft -= delta;
		if (!UsesDetours || (Waypoint.HasValue && FollowsWaypoints) || Player == null)
		{
			_detourPoints.Clear();
			ResetWindow();
			return;
		}
		if (_bodyRadius < 0) _bodyRadius = SpawnPlacement.BodyRadius(this);

		if (_detourPoints.Count > 0)
		{
			_detourTime += delta;
			_sightCheckLeft -= delta;
			if (GlobalPosition.DistanceTo(_detourPoints[0]) < 20f)
				_detourPoints.RemoveAt(0);
			if (_detourPoints.Count > 0 && _detourTime >= MinDetourTime && _sightCheckLeft <= 0)
			{
				// Weg zum Spieler mit voller Körperbreite frei? Dann direkt weiter.
				_sightCheckLeft = 0.1;
				if (SpawnPlacement.IsPathClear(GetTree(), GlobalPosition, Player.GlobalPosition, _bodyRadius))
					_detourPoints.Clear();
			}
			if (_detourTime >= _detourMaxTime)
				_detourPoints.Clear();
			ResetWindow();
			return;
		}

		// Woran stößt der Gegner? Hindernis -> Umweg. (Andere Gegner blockieren nicht mehr, siehe EnemyLayer.)
		for (int i = 0; i < GetSlideCollisionCount(); i++)
		{
			KinematicCollision2D c = GetSlideCollision(i);
			if (c.GetCollider() is Node node && node.IsInGroup("obstacles") && c.GetColliderShape() is CollisionShape2D cs)
			{
				_windowObstacle = cs;
				_windowNormal = c.GetNormal();
			}
		}

		// Fortschritt über ein Zeitfenster messen: An Ecken rutscht die Physik pro Bild ein Stück hin und her,
		// pro Bild sähe das nach Fortschritt aus, über das Fenster gesehen kommt der Gegner nicht voran.
		if (_windowTime == 0) _windowStart = _lastPosition;
		_windowTime += delta;
		_windowExpected += expectedMove;
		if (_windowTime < BlockedWindow) return;

		bool blocked = _windowExpected > 0 && GlobalPosition.DistanceTo(_windowStart) < _windowExpected * BlockedProgress;
		CollisionShape2D obstacle = _windowObstacle;
		Vector2 hitNormal = _windowNormal;
		ResetWindow();
		if (!blocked) return;

		_detourTime = 0;
		_sightCheckLeft = 0;
		if (obstacle != null && IsInstanceValid(obstacle))
			PlanDetour(obstacle, hitNormal);
	}

	// Langsame Gegner brauchen für denselben Umweg länger: Höchstdauer aus Weglänge und Tempo
	private void SetDetourTimeLimit()
	{
		float length = 0;
		Vector2 from = GlobalPosition;
		foreach (Vector2 p in _detourPoints) { length += from.DistanceTo(p); from = p; }
		float speed = Mathf.Max(GetMoveSpeed() * SpeedFactor, 10f);
		_detourMaxTime = Mathf.Max(MinMaxDetourTime, length / speed * 1.5 + 0.5);
	}

	private void ResetWindow()
	{
		_windowTime = 0;
		_windowExpected = 0;
		_windowObstacle = null;
	}

	// Plant den Umweg um ein Rechteck (über eine oder zwei Ecken derselben Seite) bzw. einen Kreis
	private void PlanDetour(CollisionShape2D cs, Vector2 normal)
	{
		float margin = _bodyRadius + DetourMargin;
		Vector2 center = cs.GlobalPosition;
		Vector2 target = Player.GlobalPosition;
		var sides = new Vector2[2][];

		if (cs.Shape is CircleShape2D circle)
		{
			float r = circle.Radius + margin;
			Vector2 toTarget = center.DirectionTo(target);
			Vector2 perp = toTarget.Orthogonal();
			for (int s = 0; s < 2; s++)
			{
				float sign = s == 0 ? 1f : -1f;
				sides[s] = new[] { center + perp * sign * r, center + (perp * sign + toTarget).Normalized() * r };
			}
		}
		else if (cs.Shape is RectangleShape2D rect)
		{
			Vector2 h = rect.Size / 2f + new Vector2(margin, margin);
			if (Mathf.Abs(normal.X) >= Mathf.Abs(normal.Y))
			{
				float near = center.X + Mathf.Sign(normal.X) * h.X, far = center.X - Mathf.Sign(normal.X) * h.X;
				sides[0] = new[] { new Vector2(near, center.Y - h.Y), new Vector2(far, center.Y - h.Y) };
				sides[1] = new[] { new Vector2(near, center.Y + h.Y), new Vector2(far, center.Y + h.Y) };
			}
			else
			{
				float near = center.Y + Mathf.Sign(normal.Y) * h.Y, far = center.Y - Mathf.Sign(normal.Y) * h.Y;
				sides[0] = new[] { new Vector2(center.X - h.X, near), new Vector2(center.X - h.X, far) };
				sides[1] = new[] { new Vector2(center.X + h.X, near), new Vector2(center.X + h.X, far) };
			}
		}
		else
		{
			return;
		}

		// Seite wählen: kürzerer Weg, blockierte Punkte stark bestraft; am selben Hindernis dieselbe Seite behalten
		ulong obstacleId = cs.GetInstanceId();
		int best = 0;
		float bestCost = float.MaxValue;
		var bestPath = new System.Collections.Generic.List<Vector2>();
		for (int s = 0; s < 2; s++)
		{
			var path = new System.Collections.Generic.List<Vector2> { sides[s][0] };
			if (!SpawnPlacement.IsPathClear(GetTree(), sides[s][0], target, _bodyRadius))
				path.Add(sides[s][1]);
			float cost = 0;
			Vector2 from = GlobalPosition;
			foreach (Vector2 p in path)
			{
				cost += from.DistanceTo(p);
				if (!SpawnPlacement.IsFree(GetTree(), p, _bodyRadius)) cost += 10000f;
				from = p;
			}
			cost += from.DistanceTo(target);
			if (_sideMemoryLeft > 0 && obstacleId == _sideObstacleId && s == _sideChoice) cost -= 100000f;
			if (cost < bestCost) { bestCost = cost; best = s; bestPath = path; }
		}
		_detourPoints.AddRange(bestPath);
		SetDetourTimeLimit();
		_sideObstacleId = obstacleId;
		_sideChoice = best;
		_sideMemoryLeft = _detourMaxTime + SideMemoryExtra;
	}

	public virtual void TakeDamage(int amount)
	{
		if (Health <= 0 || IsDissolving) return; // schon tot oder am Auflösen, nicht doppelt sterben
		Health -= amount;
		if (Health <= 0)
			Die();
	}

	protected virtual void Die()
	{
		EmitSignal(SignalName.Died, this);
		QueueFree();
	}

	// ---------- Auflösen ----------

	public bool IsDissolving { get; private set; }

	// Verschwindet ohne Kampf (z. B. beim Wechsel in die letzte Phase des Endbosses): verblasst und schrumpft
	// in duration Sekunden, dann weg. Kein Died-Signal, also keine Kill-XP und kein Tod-Sound.
	// Sofort aus der Gruppe "enemies", ohne Kollision und ohne Kontaktschaden.
	public void Dissolve(double duration = 0.4)
	{
		if (IsDissolving || Health <= 0 || IsQueuedForDeletion()) return;
		IsDissolving = true;
		OnDissolve();
		RemoveFromGroup("enemies");
		SetPhysicsProcess(false);
		SetDeferred(CollisionObject2D.PropertyName.CollisionLayer, 0);
		SetDeferred(CollisionObject2D.PropertyName.CollisionMask, 0);

		Tween tween = CreateTween().SetParallel();
		tween.TweenProperty(this, "modulate:a", 0f, duration);
		tween.TweenProperty(this, "scale", Scale * 0.3f, duration);
		tween.Chain().TweenCallback(Callable.From(QueueFree));
	}

	// Für Typen mit eigenem Zustand (z. B. Trittbrettfahrer gibt geklaute XP zurück)
	protected virtual void OnDissolve() { }
}
