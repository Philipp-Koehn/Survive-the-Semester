using Godot;

// Müdigkeit: verfolgt den Spieler wie ein normaler Gegner, macht wenig Schaden,
// verlangsamt ihn aber bei jeder Berührung für kurze Zeit.
// Aus mittlerer Entfernung schießt sie in Abständen genau ein langsames, gut sichtbares Geschoss auf den Spieler.
// Es macht keinen Schaden, verlangsamt aber etwas schwächer als die Berührung. Sie läuft beim Schießen weiter.
// Geschoss: EnemyProjectile.Fire (dieselbe Logik wie bei den Bossen).
//
// Schnittstelle zum Spieler (Philipp), wird nur aufgerufen, wenn sie existiert:
//   void PlayerController.ApplySlow(float factor, double duration)
//   factor = Anteil des normalen Tempos (0,5 = halb so schnell), duration in Sekunden.
public partial class Tiredness : Enemy
{
	[Export(PropertyHint.Range, "0.1,1,0.05")] public float SlowFactor = 0.5f;
	[Export] public double SlowDuration = 2.0;

	[ExportGroup("Geschoss")]
	[Export] public double ShotInterval = 3.5;        // Abstand zwischen zwei Schüssen …
	[Export] public double ShotIntervalJitter = 0.5;  // … plus/minus so viel Zufall
	[Export] public double ShotFirstDelayMin = 1.5;   // erster Schuss nach Min–Max s
	[Export] public double ShotFirstDelayMax = 3.5;
	[Export] public float ShotMinDistance = 150f;     // nur, wenn der Spieler so weit weg ist …
	[Export] public float ShotMaxDistance = 600f;     // … und nicht weiter
	[Export] public float ShotSpeed = 170f;
	[Export] public int ShotDamage = 0;
	[Export(PropertyHint.Range, "0.1,1,0.05")] public float ShotSlowFactor = 0.65f;
	[Export] public double ShotSlowDuration = 1.5;
	[Export] public float ShotRadius = 12f;
	[Export] public Color ShotColor = new(0.55f, 0.55f, 1f);
	[Export] public PackedScene ShotScene;            // leer = enemy_projectile.tscn

	private double _shotLeft;

	public override void _Ready()
	{
		base._Ready();
		_shotLeft = GD.RandRange(ShotFirstDelayMin, ShotFirstDelayMax);
	}

	public override void _PhysicsProcess(double delta)
	{
		base._PhysicsProcess(delta);
		if (Player == null || !IsInstanceValid(Player) || Health <= 0 || ShotInterval <= 0) return;

		_shotLeft -= delta;
		if (_shotLeft > 0) return;

		if (!CanShoot())
		{
			_shotLeft = 0.5; // bald nochmal prüfen
			return;
		}
		_shotLeft = ShotInterval + GD.RandRange(-ShotIntervalJitter, ShotIntervalJitter);
		Vector2 direction = GlobalPosition.DirectionTo(Player.GlobalPosition);
		EnemyProjectile.Fire(this, ShotScene, GlobalPosition, direction, ShotSpeed, ShotDamage, ShotColor,
							 ShotRadius, ShotSlowFactor, ShotSlowDuration);
		EmitSignal(Enemy.SignalName.Shot, this);
	}

	// In Reichweite und freie Sicht (kein Hindernis auf der Linie)?
	private bool CanShoot()
	{
		float distance = GlobalPosition.DistanceTo(Player.GlobalPosition);
		if (distance < ShotMinDistance || distance > ShotMaxDistance) return false;
		return SpawnPlacement.IsPathClear(GetTree(), GlobalPosition, Player.GlobalPosition, ShotRadius);
	}

	protected override void OnPlayerContact(Node player)
	{
		base.OnPlayerContact(player); // normaler Kontaktschaden

		PlayerBridge.ApplySlow(player, SlowFactor, SlowDuration); // fehlt sie: einmalige Warnung
	}
}
