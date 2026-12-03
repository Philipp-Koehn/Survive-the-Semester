using Godot;
using System.Collections.Generic;



public partial class SoundManager : Node
{
	// ===== LAUTSTÄRKE (in dB) =====
	// 0 = normal, kleinere Zahl = leiser (z. B. -25), größere Zahl = lauter (z. B. 3)
	private const float MusikLautstaerke = -20f;
	private const float EffektLautstaerke = -10f;
	// So viel leiser wird die Musik kurz bei Hover und Klick
	private const float MusikKurzLeiserUm = 10f;
	// Durchsagen (z. B. Schulgong): so viele Sekunden wird die Musik aus- und danach wieder eingeblendet
	private const float DurchsageAusblenden = 0.5f;
	private const float DurchsageEinblenden = 1.5f;
	// Wenn der Endboss stirbt: so viele Sekunden wartet das Finale, damit man erst boss_tot hört
	private const float FinaleNachBossTot = 1.2f;
	// Level-Sounds (Spinde, Kisten, Automaten, Türen ...) hört man nur in der Nähe:
	// ab so vielen Pixeln Entfernung zum Spieler ist es still (Bildschirm ist ca. 1150 × 650 Pixel)
	private const float LevelHoerweite = 700f;
	// Wie schnell es mit der Entfernung leiser wird (1 = gleichmäßig, größer = schneller leise)
	private const float LevelLeiserWerden = 1.5f;
	// ==============================

	// ===== AUTOMATISCHE SPIEL-SOUNDS =====
	// Hier sind die Sounds die immer automatisch abgespielt wwerden 
	//   "gegner_tot"          – ein normaler Gegner stirbt
	//   "boss_kommt"          – ein Prüfungs-Boss erscheint (auch die Endklausur)
	//   "boss_tot"            – ein Boss wird besiegt (Prüfung bestanden)
	//   "woche_neu"           – Schulgong, nur einmal beim Spielstart
	//   "semester_geschafft"  – alle Wochen überlebt
	// Sobald die hier nicht stehen , wird es nicht abgespielt werden automatisch
	// ======================================

	// Gleicher Sound höchstens alle so viele Millisekunden
	// (sonst knallt es, wenn 20 Gegner gleichzeitig sterben)
	private const ulong MindestAbstandMs = 50;

	private static SoundManager _instance;
	private Tween _musikTween;
	private readonly Dictionary<string, AudioStream> _sounds = new();
	private readonly Dictionary<string, string> _musikProSzene = new();
	private readonly Dictionary<string, ulong> _zuletztGespielt = new();
	private AudioStreamPlayer _musik;
	private Node _letzteSzene;
	private AudioStreamPlayer _durchsage; // läuft gerade ein Gong o. Ä.? (dann ist die Musik pausiert)
	private const float StilleDb = -60f;

	public override void _Ready()
	{
		_instance = this;

		// Sounds laufen auch weiter, wenn das Spiel pausiert ist (z. B. bei der Level-Up-Auswahl)
		ProcessMode = ProcessModeEnum.Always;

		// ===== HIER TRÄGST DU ALLE SOUNDS EIN =====
		// Links der Name (frei wählbar), rechts der Pfad zur Datei.
		// Pfad bekommst du in Godot: Rechtsklick auf die Datei → "Pfad kopieren"

		//-------------------Hauptmenu Sounds-------------------
		Eintragen("hover", "res://assets/sounds/ui/hover.ogg");
		Eintragen("klick", "res://assets/sounds/ui/click.ogg");
		
		//-------------------Arena Sounds-------------------
		Eintragen("menu_musik", "res://assets/sounds/music/menu.mp3");
		Eintragen("spiel_musik", "res://assets/sounds/music/spiel_musik.mp3");

		//-------------------Spieler und Waffen Sounds-------------------
		// Philipp ruft "schaden", "xp" und die Waffen in seinem Code mit SoundManager.PlayWennDa("...") auf.
		// "spieler_tot" und "level_up" spielen automatisch (siehe OnNodeAdded).
		Eintragen("schaden", "res://assets/sounds/spieler/schaden.wav");         // Spieler wird getroffen (OFT → kurz)
		Eintragen("xp", "res://assets/sounds/spieler/xp.wav");                   // Spieler bekommt XP (SEHR OFT → winzig + leise)
		Eintragen("level_up", "res://assets/sounds/spieler/level_up.mp3");       // Level-Up
		Eintragen("spieler_tot", "res://assets/sounds/spieler/spieler_tot.mp3"); // Spieler stirbt (automatisch)
		Eintragen("stift", "res://assets/sounds/waffen/stift.wav");            // Waffe Stift schießt (STÄNDIG → kaum hörbar)
		Eintragen("taschenrechner", "res://assets/sounds/waffen/taschenrechner.wav"); // Waffe Taschenrechner
		Eintragen("laptop", "res://assets/sounds/waffen/laptop.wav");                 // Waffe Laptop
		
		//-----------------Gegner Sounds-----------------
		// Gegner (spielen automatisch)
		Eintragen("gegner_tot", "res://assets/sounds/enemies/gegner_tot.wav");
		Eintragen("boss_kommt", "res://assets/sounds/enemies/boss_kommt.mp3");
		Eintragen("boss_tot", "res://assets/sounds/enemies/boss_tot.wav");

		//-----------------Semester und Neu Runde Sounds-----------------
		// Semester (spielen automatisch)
		Eintragen("woche_neu", "res://assets/sounds/music/woche_neu.mp3");
		Eintragen("semester_geschafft", "res://assets/sounds/music/semester_geschafft.wav");

		//-----------------Level Sounds (Merts Level-Elemente, spielen automatisch)-----------------
		// Datei in den passenden Ordner legen (z. B. assets/sounds/lvl 1 sounds/) und hier das // wegmachen.
		// Was hier nicht steht, bleibt still. Endung (.wav/.ogg/.mp3) muss zur Datei passen!
		// --- überall ---
		Eintragen("pickup", "res://assets/sounds/lvl 1 sounds/pickup.wav");                 // Item eingesammelt (kommt OFT → kurz + leise)
		Eintragen("item_erscheint", "res://assets/sounds/lvl 1 sounds/item_erscheint.wav"); // ein Item taucht auf
		Eintragen("kiste_auf", "res://assets/sounds/lvl 1 sounds/kiste_auf.wav");           // Loot-Kiste geht auf
		// Eintragen("kiste_voll", "res://assets/sounds/level/kiste_voll.ogg");        // Kiste ist wieder bereit

		// --- Gänge ---
		Eintragen("tuer_auf", "res://assets/sounds/lvl 1 sounds/tuer_auf.wav");             // automatische Tür öffnet
		Eintragen("tuer_zu", "res://assets/sounds/lvl 1 sounds/tuer_zu.wav");               // automatische Tür schließt
		Eintragen("spind_auf", "res://assets/sounds/lvl 1 sounds/spind_auf.wav");           // Spind springt auf
		Eintragen("fundkiste_auf", "res://assets/sounds/lvl 1 sounds/fundkiste_auf.wav");   // Fundkiste springt auf (auch Hörsaal)
		Eintragen("energydrink", "res://assets/sounds/lvl 1 sounds/energydrink.wav");       // Energydrink gezogen (auch Mensa)
		Eintragen("automat_bereit", "res://assets/sounds/lvl 1 sounds/automat_bereit.wav"); // Automat wieder bereit

		// --- Outdoor-Campus ---
		Eintragen("fahrrad_klingel", "res://assets/sounds/lvl 2 sounds/fahrrad_klingel.wav"); // Fahrrad kommt
		Eintragen("fahrrad_treffer", "res://assets/sounds/lvl 2 sounds/fahrrad_treffer.wav"); // Fahrrad trifft den Spieler
		// Eintragen("paket_auf", "res://assets/sounds/level/paket_auf.ogg");           // Paketstation springt auf

		// --- Bibliothek ---
		// Eintragen("ruhezone_warnung", "res://assets/sounds/level/ruhezone_warnung.ogg"); // Ruhezone kündigt sich an ("Psst!")
		Eintragen("ruhezone_an", "res://assets/sounds/lvl 3 sounds/ruhezone_an.wav");       // Ruhezone aktiv
		// Eintragen("ruhezone_aus", "res://assets/sounds/level/ruhezone_aus.ogg");     // Ruhezone vorbei
		// Eintragen("buch_faellt", "res://assets/sounds/level/buch_faellt.ogg");       // Bücherwagen wirft ein Buch aus

		// --- Mensa ---
		Eintragen("essen", "res://assets/sounds/lvl 4 sounds/essen.mp3");                   // Essen an der Theke geholt
		Eintragen("essen_bereit", "res://assets/sounds/lvl 4 sounds/essen_bereit.wav");     // Theke wieder bereit
		// Eintragen("tablett", "res://assets/sounds/level/tablett.ogg");               // Tablettwagen springt auf

		// --- Hörsaal ---
		// Eintragen("tafel_warnung", "res://assets/sounds/level/tafel_warnung.ogg");   // Tafel-Angriff kündigt sich an

		// ==========================================


		// ===== WELCHE MUSIK IN WELCHER SZENE =====
		// Hier kommt alles wo Musik laufen soll im Hintergrund wenn man spielt
				// Szenen, die hier nicht stehen, haben keine Musik (Musik stoppt automatisch).
		MusikFuerSzene("sound_test", "menu_musik");
		// MusikFuerSzene("hauptmenue", "menu_musik");   // Fabians Menü
		MusikFuerSzene("main", "spiel_musik");           // das eigentliche Spiel
		// ==========================================

		GD.Print($"SoundManager: {_sounds.Count} Sounds geladen: {string.Join(", ", _sounds.Keys)}");

		_musik = new AudioStreamPlayer();
		_musik.VolumeDb = MusikLautstaerke;
		AddChild(_musik);

		// Alles, was im Spiel neu auftaucht, wird geprüft (Buttons, Gegner, Bosse, Wellen)
		GetTree().NodeAdded += OnNodeAdded;

		// Was beim Spielstart schon da ist (z. B. das Menü oder die Arena als erste Szene)
		foreach (var node in GetTree().Root.FindChildren("*", "", true, false))
			OnNodeAdded(node);
	}

	private void Eintragen(string name, string pfad)
	{
		if (!ResourceLoader.Exists(pfad))
		{
			GD.PrintErr($"SoundManager: Datei '{pfad}' nicht gefunden (Sound '{name}')!");
			return;
		}
		_sounds[name] = GD.Load<AudioStream>(pfad);
	}

	private void MusikFuerSzene(string szenenName, string musikName)
	{
		_musikProSzene[szenenName.ToLower()] = musikName;
	}

	// Merkt automatisch, wenn eine neue Szene startet, und wechselt die Musik
	public override void _Process(double delta)
	{
		var szene = GetTree().CurrentScene;
		if (szene == null || szene == _letzteSzene)
			return;

		_letzteSzene = szene;
		var szenenName = szene.SceneFilePath.GetFile().GetBaseName().ToLower();

		if (_musikProSzene.TryGetValue(szenenName, out var musikName))
		{
			GD.Print($"SoundManager: Szene '{szenenName}' gestartet → Musik '{musikName}'");
			PlayMusic(musikName);
		}
		else
		{
			GD.Print($"SoundManager: Szene '{szenenName}' gestartet → keine Musik eingetragen");
			StopMusic();
		}
	}

	// ===== TEST-TASTEN (nur beim Testen aus Godot heraus, nicht im fertigen Spiel) =====
	//   F1 = boss_kommt    F2 = boss_tot    F3 = woche_neu (Gong)    F4 = semester_geschafft
	public override void _UnhandledInput(InputEvent @event)
	{
		if (!OS.IsDebugBuild() || @event is not InputEventKey taste || !taste.Pressed || taste.Echo)
			return;

		switch (taste.Keycode)
		{
			case Key.F1: TesteSound("boss_kommt", durchsage: true); break;
			case Key.F2: TesteSound("boss_tot", durchsage: false); break;
			case Key.F3: TesteSound("woche_neu", durchsage: true); break;
			case Key.F4: TesteSound("semester_geschafft", durchsage: true); break;
			default: return;
		}
		GetViewport().SetInputAsHandled();
	}

	private static void TesteSound(string name, bool durchsage)
	{
		GD.Print($"SoundManager [Test-Taste]: spiele '{name}'");
		if (durchsage)
			PlayDurchsage(name);
		else
			Play(name);
	}
	// ==================================================================================

	private void OnNodeAdded(Node node)
	{
		if (node.HasMeta("hat_sound"))
			return; // schon verbunden, nicht doppelt

		if (node is BaseButton button)
		{
			button.MouseEntered += () => Play("hover", musikKurzLeiser: true);
			button.Pressed += () => Play("klick", musikKurzLeiser: true);
		}
		else if (node is Boss boss)
		{
			// Als Durchsage: Musik pausiert, und in der Boss-Woche ersetzt der Boss-Sound den Gong
			PlayDurchsageWennDa("boss_kommt");
			boss.Died += _ => PlayWennDa("boss_tot");
		}
		else if (node is Enemy enemy)
		{
			enemy.Died += _ => PlayWennDa("gegner_tot");
		}
		else if (node is LevelElement element)
		{
			// Türen, Kisten, Items, Automaten, Fahrräder, Mensa-Theke, Tafel, Ruhezone ...
			// Der Name des Ereignisses ist gleich der Name des Sounds (z. B. "tuer_auf").
			// Nur in der Nähe hörbar (siehe LevelHoerweite)
			element.Triggered += name => PlayInDerNaeheWennDa(name, element);
		}
		else if (node is LootDispenser spender)
		{
			// Spinde, Paketstation, Bücherwagen, Tablettwagen, Fundkiste – nur in der Nähe hörbar
			spender.Triggered += name => PlayInDerNaeheWennDa(name, spender);
		}
		else if (node is PlayerStats spielerWerte)
		{
			// Spieler stirbt: als Durchsage, damit die Musik dabei ausgeblendet wird
			spielerWerte.Died += () => PlayDurchsageWennDa("spieler_tot");
		}
		else if (node is ExperienceSystem erfahrung)
		{
			// Level-Up: spielt automatisch (Philipp muss dafür nichts einbauen)
			erfahrung.LeveledUp += _ => PlayWennDa("level_up");
		}
		else if (node is WaveManager wellen)
		{
			// Gong und Semester-Ende sind "Durchsagen": Musik pausiert, solange sie laufen
			// Der Gong kommt nur EINMAL, wenn das Spiel anfängt (nicht bei jeder neuen Woche)
			bool gongSchonGespielt = false;
			wellen.WeekChanged += _ =>
			{
				if (gongSchonGespielt)
					return;
				gongSchonGespielt = true;
				PlayDurchsageWennDa("woche_neu");
			};
			// Das Semester endet, wenn der Endboss stirbt: erst boss_tot, kurz danach das Finale
			wellen.SemesterFinished += () =>
			{
				var timer = GetTree().CreateTimer(FinaleNachBossTot);
				timer.Timeout += () => PlayDurchsageWennDa("semester_geschafft");
			};
		}
		else
		{
			return;
		}

		node.SetMeta("hat_sound", true);
	}

	// Spielt einen Sound nur, wenn er eingetragen ist – fehlende Sounds werden still übersprungen.
	// Öffentlich, damit z. B. Philipp schon SoundManager.PlayWennDa("xp") einbauen kann,
	// bevor es die Datei gibt.
	public static void PlayWennDa(string name)
	{
		if (_instance != null && _instance._sounds.ContainsKey(name))
			Play(name);
	}

	// Spielt einen Level-Sound an der Stelle, wo er passiert:
	// nah am Spieler = laut, weiter weg = leiser, weiter als LevelHoerweite = gar nicht zu hören.
	// (Godot rechnet die Entfernung zur Kamera, und die Kamera folgt dem Spieler.)
	private static void PlayInDerNaeheWennDa(string name, Node2D quelle)
	{
		if (_instance == null || !_instance._sounds.TryGetValue(name, out var stream) || !IsInstanceValid(quelle))
			return;

		// Derselbe Sound nicht zigmal im selben Moment
		var jetzt = Time.GetTicksMsec();
		if (_instance._zuletztGespielt.TryGetValue(name, out var zuletzt) && jetzt - zuletzt < MindestAbstandMs)
			return;
		_instance._zuletztGespielt[name] = jetzt;

		var player = new AudioStreamPlayer2D();
		player.Stream = stream;
		player.VolumeDb = EffektLautstaerke;
		player.PitchScale = (float)GD.RandRange(0.95, 1.05);
		player.MaxDistance = LevelHoerweite;
		player.Attenuation = LevelLeiserWerden;
		_instance.AddChild(player);
		player.GlobalPosition = quelle.GlobalPosition;
		player.Play();
		player.Finished += player.QueueFree;
	}

	private static void PlayDurchsageWennDa(string name)
	{
		if (_instance != null && _instance._sounds.ContainsKey(name))
			PlayDurchsage(name);
	}

	// Spielt einen langen Sound wie den Schulgong als "Durchsage":
	// Die Musik wird ausgeblendet und pausiert, die Durchsage läuft allein,
	// danach läuft die Musik an derselben Stelle weiter und wird wieder eingeblendet.
	// Es läuft immer nur EINE Durchsage: eine neue ersetzt die alte
	// (z. B. in Woche 5: Boss-Sound statt Gong, weil beide im selben Moment kommen).
	public static void PlayDurchsage(string name)
	{
		if (_instance == null || !_instance._sounds.TryGetValue(name, out var stream))
		{
			GD.PrintErr($"SoundManager: Sound '{name}' gibt es nicht!");
			return;
		}

		var musik = _instance._musik;

		if (_instance._durchsage != null && IsInstanceValid(_instance._durchsage))
		{
			// Alte Durchsage abbrechen, Musik bleibt pausiert
			_instance._durchsage.Stop();
			_instance._durchsage.QueueFree();
		}
		else if (musik.Playing && !musik.StreamPaused)
		{
			_instance._musikTween?.Kill();
			_instance._musikTween = _instance.CreateTween();
			_instance._musikTween.TweenProperty(musik, "volume_db", StilleDb, DurchsageAusblenden);
			_instance._musikTween.TweenCallback(Callable.From(() => { musik.StreamPaused = true; }));
		}

		var player = new AudioStreamPlayer();
		player.Stream = stream;
		player.VolumeDb = EffektLautstaerke;
		// Keine Tonhöhen-Variation wie bei Play(): bei einer Melodie klingt das sonst schief
		_instance.AddChild(player);
		_instance._durchsage = player;
		player.Finished += () =>
		{
			player.QueueFree();
			if (_instance._durchsage != player)
				return; // wurde schon durch eine neuere Durchsage ersetzt
			_instance._durchsage = null;

			_instance._musikTween?.Kill();
			if (musik.Playing || musik.StreamPaused)
			{
				musik.StreamPaused = false;
				_instance._musikTween = _instance.CreateTween();
				_instance._musikTween.TweenProperty(musik, "volume_db", MusikLautstaerke, DurchsageEinblenden);
			}
		};
		player.Play();
	}

	// Macht die Musik kurz leiser und dann sanft wieder normal laut
	private void MusikKurzLeiser()
	{
		if (!_musik.Playing || _durchsage != null)
			return;

		_musikTween?.Kill();
		_musikTween = CreateTween();
		_musikTween.TweenProperty(_musik, "volume_db", MusikLautstaerke - MusikKurzLeiserUm, 0.05);
		_musikTween.TweenInterval(0.4);
		_musikTween.TweenProperty(_musik, "volume_db", MusikLautstaerke, 0.6);
	}

	// Spielt einen kurzen Sound ab (mehrere gleichzeitig möglich)
	public static void Play(string name, bool musikKurzLeiser = false)
	{
		if (_instance == null || !_instance._sounds.TryGetValue(name, out var stream))
		{
			GD.PrintErr($"SoundManager: Sound '{name}' gibt es nicht!");
			return;
		}

		// Derselbe Sound nicht zigmal im selben Moment
		var jetzt = Time.GetTicksMsec();
		if (_instance._zuletztGespielt.TryGetValue(name, out var zuletzt) && jetzt - zuletzt < MindestAbstandMs)
			return;
		_instance._zuletztGespielt[name] = jetzt;

		if (musikKurzLeiser)
			_instance.MusikKurzLeiser();

		var player = new AudioStreamPlayer();
		player.Stream = stream;
		player.VolumeDb = EffektLautstaerke;
		player.PitchScale = (float)GD.RandRange(0.95, 1.05); // leicht variieren, damit es nicht nervt
		_instance.AddChild(player);
		player.Play();
		player.Finished += player.QueueFree;
	}

	// Startet Musik (läuft einfach weiter, wenn dieselbe Musik schon spielt)
	public static void PlayMusic(string name)
	{
		if (_instance == null || !_instance._sounds.TryGetValue(name, out var stream))
		{
			GD.PrintErr($"SoundManager: Musik '{name}' gibt es nicht!");
			return;
		}

		if (_instance._musik.Stream == stream && _instance._musik.Playing)
			return;

		_instance._musikTween?.Kill();
		_instance._musik.Stream = stream;

		// Läuft gerade der Gong? Dann startet die Musik erst, wenn er fertig ist
		if (_instance._durchsage != null)
		{
			_instance._musik.VolumeDb = StilleDb;
			_instance._musik.Play();
			_instance._musik.StreamPaused = true;
			GD.Print($"SoundManager: Musik '{name}' wartet, bis die Durchsage vorbei ist");
			return;
		}

		_instance._musik.StreamPaused = false;
		_instance._musik.VolumeDb = MusikLautstaerke;
		_instance._musik.Play();
		GD.Print($"SoundManager: Musik '{name}' läuft (Lautstärke {MusikLautstaerke} dB)");
	}

	public static void StopMusic()
	{
		if (_instance == null)
			return;
		_instance._musikTween?.Kill();
		_instance._musik.Stop();
		_instance._musik.StreamPaused = false;
	}
}
