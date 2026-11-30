using Godot;

// Ruhezone (Bibliothek): eine SlowZone, die nicht dauerhaft wirkt, sondern im Takt.
//   aus  (InactiveMin–InactiveMax s): nur ein schwacher Umriss, Gegner normal schnell
//   Ankündigung (WarningTime s): die Zone blinkt, dann geht sie an
//   an   (ActiveMin–ActiveMax s): Fläche sichtbar, Gegner mit EnemySpeedFactor
//   Ankündigung (WarningTime s): die Zone blinkt, dann geht sie aus
// Gegen Verstecken: Steht der Spieler MaxPlayerStay Sekunden am Stück in der aktiven Zone,
// endet sie vorzeitig (mit der normalen Ankündigung).
public partial class QuietZone : SlowZone
{
	[Signal] public delegate void QuietZoneChangedEventHandler(bool active);      // an/aus (Tim, Fabian)
	[Signal] public delegate void QuietZoneWarningEventHandler(bool turningOn);   // Ankündigung beginnt

	[Export] public double ActiveMin = 10.0;
	[Export] public double ActiveMax = 15.0;
	[Export] public double InactiveMin = 25.0;
	[Export] public double InactiveMax = 35.0;
	[Export] public double WarningTime = 2.0;
	[Export] public double MaxPlayerStay = 6.0;

	public bool IsWarning { get; private set; }

	private readonly RandomNumberGenerator _rng = new();
	private double _phaseLeft;
	private double _playerStay;
	private bool _endingEarly;
	private Tween _blink;

	public override void _Ready()
	{
		PulseBorder = false; // eigene Anzeige: an/aus und Blinken
		base._Ready();
		_rng.Randomize();
		SetEffectActive(false);           // startet aus, damit sie kein sicherer Startplatz ist
		_phaseLeft = _rng.RandfRange((float)InactiveMin, (float)InactiveMax);
	}

	public override void _Process(double delta)
	{
		_phaseLeft -= delta;

		if (EffectActive && PlayerInside && !_endingEarly)
		{
			_playerStay += delta;
			if (_playerStay >= MaxPlayerStay)
			{
				_endingEarly = true; // Verstecken: Zone endet vorzeitig
				_phaseLeft = Mathf.Min(_phaseLeft, WarningTime);
			}
		}

		if (!IsWarning && _phaseLeft <= WarningTime && _phaseLeft > 0)
			StartWarning();

		if (_phaseLeft > 0) return;
		StopWarning();
		if (EffectActive)
		{
			SetEffectActive(false);
			_phaseLeft = _rng.RandfRange((float)InactiveMin, (float)InactiveMax);
			_endingEarly = false;
			_playerStay = 0;
			Trigger("ruhezone_aus");
		}
		else
		{
			SetEffectActive(true);
			_phaseLeft = _rng.RandfRange((float)ActiveMin, (float)ActiveMax);
			_playerStay = 0;
			Trigger("ruhezone_an");
		}
		GD.Print($"Ruhezone {(EffectActive ? "an" : "aus")}");
		EmitSignal(SignalName.QuietZoneChanged, EffectActive);
	}

	protected override void OnPlayerExited() => _playerStay = 0;

	// Sofort schalten (für Tests und Debug); die nächste Phase läuft danach normal weiter
	public void SetActiveNow(bool active)
	{
		StopWarning();
		SetEffectActive(active);
		_endingEarly = false;
		_playerStay = 0;
		_phaseLeft = active ? _rng.RandfRange((float)ActiveMin, (float)ActiveMax) : _rng.RandfRange((float)InactiveMin, (float)InactiveMax);
		EmitSignal(SignalName.QuietZoneChanged, active);
	}

	private void StartWarning()
	{
		IsWarning = true;
		bool turningOn = !EffectActive;
		_blink?.Kill();
		_blink = CreateTween().SetLoops();
		_blink.TweenProperty(this, "modulate:a", 0.25, 0.15);
		_blink.TweenProperty(this, "modulate:a", 1.0, 0.15);
		Trigger("ruhezone_warnung");
		EmitSignal(SignalName.QuietZoneWarning, turningOn);
	}

	private void StopWarning()
	{
		IsWarning = false;
		_blink?.Kill();
		Modulate = Colors.White;
	}

	public override void _Draw()
	{
		if (EffectActive || IsWarning)
		{
			base._Draw();
			return;
		}
		// aus: nur ein schwacher Umriss
		var rect = new Rect2(-Size / 2f, Size);
		DrawRect(rect, new Color(Color, 0.25f), false, 2f);
	}
}
