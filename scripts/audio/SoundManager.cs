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
	// Wenn die Map wechselt und dort ein anderes Lied läuft: so viele Sekunden aus- und wieder einblenden
	private const float MusikWechselZeit = 1.0f;
	// Endboss: ab dieser Phase läuft das Finale-Lied ("boss_musik_finale")
	private const int BossFinalePhase = 3;
	// Endboss Phase 3: so viele Sekunden wird das alte Lied ausgeblendet (danach Stille bis zum 1 gegen 1)
	private const float BossFinaleAusblenden = 0.8f;
	// Endboss besiegt: so viele Sekunden wird die Boss-Musik ausgeblendet
	private const float BossTotAusblenden = 1.0f;
	// Level-Sounds (Spinde, Kisten, Automaten, Türen ...) hört man nur in der Nähe:
	// ab so vielen Pixeln Entfernung zum Spieler ist es still (Bildschirm ist ca. 1150 × 650 Pixel)
	private const float LevelHoerweite = 700f;
	// Wie schnell es mit der Entfernung leiser wird (1 = gleichmäßig, größer = schneller leise)
	private const float LevelLeiserWerden = 1.5f;
	// Fahrradklingel: so viele Pixel darf die Fahrradspur außerhalb vom Bildschirm sein und man hört sie trotzdem
	private const float FahrradRand = 150f;
	// ==============================

	// ===== LAUTSTÄRKE PRO SOUND (in dB: + = lauter, - = leiser) =====
	// Damit alle Sounds zueinander passen. Neu gemessen am 04.12. (Mono-Dateien klingen im Spiel 3 dB lauter, ist eingerechnet).
	// Sounds, die hier nicht stehen, bleiben so, wie sie sind. Einfach Zahlen ändern zum Ausprobieren.
	private static readonly Dictionary<string, float> Anpassung = new()
	{
		// Musik (Ziel: alle Lieder etwa gleich laut wie die Spielmusik, Boss etwas lauter)
		{ "menu_musik", -3f },      // die Datei ist lauter als die Spielmusik
		{ "shop_musik", 2f },       // war etwas leiser als die anderen Lieder
		{ "mensa_musik", 2f },      // ein bisschen lauter als die Spielmusik
		{ "campus_musik", 20f },     // draußen: war viel zu leise (immer noch zu leise? Zahl höher machen, z. B. 6)
		{ "boss_musik", -9f },      // die Datei ist SEHR laut, aber der Boss soll etwas lauter sein als der Rest
		{ "gaenge_musik", 20f },
		// Durchsagen
		{ "boss_kommt", -1f },      // neuer Boss-Sound (Eye of Cthulhu) ist leiser als der alte (der alte hatte -6)
		{ "woche_neu", -1f },
		// Spieler
		{ "level_up", -6f },        // war 10 dB lauter als die anderen Effekte
		{ "schaden", 3f },          // war zu leise für so eine wichtige Rückmeldung
		{ "xp", 5f },               // war so leise, dass man ihn unter der Musik kaum hört
		// Waffen (Ziel: alle gleich laut, leise, weil sie ständig kommen)
		{ "stift", 5f },
		{ "laptop", 5f },
		{ "taschenrechner", -2f },
		{ "locher", 1.5f },         // war etwas leiser als die anderen Waffen
		{ "radiergummi", -1f },     // war etwas lauter als die anderen Waffen
		// "radiergummi_abprall" bleibt etwas leiser als die Waffen (kommt oft)
		// "kaffee" noch nicht gemessen (Datei ist nicht auf GitHub)
		// Gegner
		{ "gegner_tot", -3f },      // kommt bei JEDEM Kill → etwas leiser, damit es nicht nervt
		{ "schuss", -3f },          // Boss-Schüsse kommen im Bosskampf ständig und waren lauter als der eigene Schaden
		// Menü und Level
		{ "hover", -8f },           // war viel lauter als "klick"
		{ "pickup", 2f },
		{ "essen", -2f },
	};
	// Diese Sounds werden nicht in der Tonhöhe verändert (Melodien klingen sonst schief)
	private static readonly HashSet<string> OhneTonhoehe = new() { "level_up" };
	// Derselbe Sound höchstens so oft gleichzeitig (z. B. wenn 20 Gegner auf einmal sterben)
	private const int MaxGleichzeitig = 4;
	// ==============================

	// ===== AUTOMATISCHE SPIEL-SOUNDS =====
	// Hier sind die Sounds die immer automatisch abgespielt wwerden 
	//   "gegner_tot"          – ein normaler Gegner stirbt
	//   "boss_kommt"          – ein Prüfungs-Boss erscheint (auch die Endklausur)
	//   "boss_tot"            – ein Boss wird besiegt (Prüfung bestanden)
	//   "woche_neu"           – Schulgong, nur einmal beim Spielstart
	//   "semester_geschafft"  – alle Wochen überlebt
	//   "sturmangriff"        – Gegner lädt einen Sturmangriff auf (nur in der Nähe)
	//   "schuss"              – ein Boss schießt (macht Schaden)
	//   "muedigkeit_schuss"   – die Müdigkeit schießt (kein Schaden, verlangsamt; nur in der Nähe)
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
	private readonly Dictionary<string, string> _musikProOrt = new();
	private string _ortMusik;            // eigenes Lied der aktuellen Map (null = normale Spielmusik)
	private AudioStream _naechsteMusik;  // Lied, zu dem gerade sanft gewechselt wird
	private bool _bossKampf;             // läuft gerade die Endboss-Musik? (dann keine Map-Musik)
	private bool _musikEndet;            // Musik wird gerade ausgeblendet und gestoppt
	private AudioStreamPlayer _durchsage; // läuft gerade ein Gong o. Ä.? (dann ist die Musik pausiert)
	private string _durchsageName;        // welche Durchsage gerade läuft
	private string _musikName;            // welches Lied gerade läuft (für die Lautstärke pro Lied)
	private string _naechsteMusikName;    // Lied, zu dem gerade sanft gewechselt wird
	private readonly Dictionary<string, int> _laeuftGerade = new(); // wie oft läuft ein Sound gerade gleichzeitig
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
		Eintragen("shop_musik", "res://assets/sounds/music/shop_musik.mp3");     // eigenes Lied für den Shop – Datei rein und // wegmachen
		Eintragen("mensa_musik", "res://assets/sounds/lvl 4 sounds/mensa_musik.mp3");   // eigenes Lied für die Mensa (siehe MusikFuerOrt unten)
		Eintragen("campus_musik", "res://assets/sounds/lvl 2 sounds/campus_musik.mp3"); // eigenes Lied für draußen (Outdoor-Campus) – Datei rein und // wegmachen
		Eintragen("hoersaal_musik", "res://assets/sounds/lvl 5 sounds/hoersaal_musik.mp3"); // eigenes Lied für den Hörsaal
		// Endboss "Der Professor" (spielt automatisch, im ganzen Kampf)
		Eintragen("boss_musik", "res://assets/sounds/lvl 5 sounds/boss_musik.mp3"); // Godrick the Grafted (Elden Ring OST)
		Eintragen("gaenge_musik", "res://assets/sounds/lvl 1 sounds/gaenge_musik.mp3"); // eigenes Lied für die Gänge
		// Optional: eigenes Lied ab Phase 3 (1 gegen 1). Ohne diese Zeile läuft "boss_musik" einfach weiter.
		// Eintragen("boss_musik_finale", "res://assets/sounds/music/boss_musik_finale.mp3");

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
		// Neue Waffen von Philipp (er ruft sie schon auf) – Datei in assets/sounds/waffen/ legen und // wegmachen:
		Eintragen("kaffee", "res://assets/sounds/waffen/kaffee.mp3");                   // Kaffee wird getrunken (Buff)
		Eintragen("radiergummi", "res://assets/sounds/waffen/radiergummi.wav");         // Radiergummi wird geworfen
		Eintragen("radiergummi_abprall", "res://assets/sounds/waffen/radiergummi_abprall.wav"); // Radiergummi prallt ab (OFT → kurz + leise)
		Eintragen("locher", "res://assets/sounds/waffen/locher.wav");                     // Locher: Konfetti-Schuss (Party-Popper)
		
		//-----------------Gegner Sounds-----------------
		// Gegner (spielen automatisch)
		Eintragen("gegner_tot", "res://assets/sounds/enemies/gegner_tot.wav");
		Eintragen("boss_kommt", "res://assets/sounds/enemies/boss_kommt.mp3");
		Eintragen("boss_tot", "res://assets/sounds/enemies/boss_tot.wav");
		Eintragen("sturmangriff", "res://assets/sounds/enemies/sturmangriff.wav");    // Gegner lädt Sturmangriff auf (Hausaufgabenstapel, Bosse) – nur in der Nähe
		Eintragen("schuss", "res://assets/sounds/enemies/schuss.wav");                // Schuss mit Schaden (Zwischenprüfungen, Professor)
		Eintragen("muedigkeit_schuss", "res://assets/sounds/enemies/muedigkeit_schuss.wav"); // Müdigkeit schießt (harmlos, kommt OFT → leise)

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
		Eintragen("paket_auf", "res://assets/sounds/lvl 2 sounds/paket_auf.wav");           // Paketstation springt auf

		// --- Bibliothek ---
		// Eintragen("ruhezone_warnung", "res://assets/sounds/level/ruhezone_warnung.ogg"); // Ruhezone kündigt sich an ("Psst!")
		Eintragen("ruhezone_an", "res://assets/sounds/lvl 3 sounds/ruhezone_an.wav");       // Ruhezone aktiv
		// Eintragen("ruhezone_aus", "res://assets/sounds/level/ruhezone_aus.ogg");     // Ruhezone vorbei
		Eintragen("buch_faellt", "res://assets/sounds/lvl 3 sounds/buch_faellt.wav");       // Bücherwagen wirft ein Buch aus

		// --- Mensa ---
		Eintragen("essen", "res://assets/sounds/lvl 4 sounds/essen.mp3");                   // Essen an der Theke geholt
		Eintragen("essen_bereit", "res://assets/sounds/lvl 4 sounds/essen_bereit.wav");     // Theke wieder bereit
		Eintragen("tablett", "res://assets/sounds/lvl 4 sounds/tablett.wav");               // Tablettwagen springt auf

		// --- Hörsaal ---
		// Eintragen("tafel_warnung", "res://assets/sounds/level/tafel_warnung.ogg");   // Tafel-Angriff kündigt sich an

		// ==========================================


		// ===== WELCHE MUSIK IN WELCHER SZENE =====
		// Hier kommt alles wo Musik laufen soll im Hintergrund wenn man spielt
				// Szenen, die hier nicht stehen, haben keine Musik (Musik stoppt automatisch).
		MusikFuerSzene("sound_test", "menu_musik");
		MusikFuerSzene("hauptmenue", "menu_musik");     // Hauptmenü
		MusikFuerSzene("shop", "shop_musik");           // Upgrade-Shop (eigenes Lied; solange es fehlt, läuft die Menü-Musik weiter)
		MusikFuerSzene("main", "spiel_musik");           // das eigentliche Spiel
		MusikFuerOrt("Hörsaal", "hoersaal_musik");
		MusikFuerOrt("Gänge", "gaenge_musik");
		// ==========================================

		// ===== EIGENES LIED FÜR EINZELNE MAPS =====
		// Links die Map (so wie sie im Spiel heißt), rechts der Name der Musik von oben.
		// Maps, die hier nicht stehen, spielen die normale "spiel_musik".
		// Ist die Musik oben nicht eingetragen, läuft auch hier einfach die normale "spiel_musik".
		// Mögliche Maps: "Gänge", "Outdoor-Campus", "Bibliothek", "Mensa", "Hörsaal"
		MusikFuerOrt("Mensa", "mensa_musik");
		MusikFuerOrt("Outdoor-Campus", "campus_musik");   // draußen (solange die Datei fehlt, läuft die normale Spielmusik)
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

	private void MusikFuerOrt(string ortName, string musikName)
	{
		_musikProOrt[ortName.ToLower()] = musikName;
	}

	// Wird aufgerufen, wenn das Spiel auf eine neue Map wechselt (Signal vom WaveManager)
	private void OrtGewechselt(string ortName)
	{
		_musikProOrt.TryGetValue(ortName.ToLower(), out var musik);
		// Nur wenn die Musik auch eingetragen ist, sonst normale Spielmusik
		_ortMusik = musik != null && _sounds.ContainsKey(musik) ? musik : null;

		var ziel = _ortMusik ?? "spiel_musik";
		GD.Print($"SoundManager: Map '{ortName}' → Musik '{ziel}'");
		if (_bossKampf)
			return; // im Endboss-Kampf bleibt die Boss-Musik
		WechsleMusikSanft(ziel);
	}

	// ===== ENDBOSS-MUSIK =====
	// Der Endboss ("Der Professor") ist der einzige Boss mit Phasen.
	// Im ganzen Kampf läuft "boss_musik".
	// Nur wenn "boss_musik_finale" eingetragen ist: in Phase 3 altes Lied aus, kurze Stille, dann das Finale sofort laut.
	private void EndbossVerbinden(ExamBoss endboss)
	{
		endboss.PhaseChanged += phase =>
		{
			if (phase == 1)
			{
				// Kommt direkt nach "boss_kommt": PlayMusic wartet von selbst, bis die Durchsage vorbei ist
				if (!_sounds.ContainsKey("boss_musik"))
					return;
				_bossKampf = true;
				GD.Print("SoundManager: Endboss → Musik 'boss_musik'");
				PlayMusic("boss_musik");
			}
			else if (phase == BossFinalePhase && _sounds.ContainsKey("boss_musik_finale"))
			{
				// Die kleinen Gegner lösen sich auf, der Boss pausiert: altes Lied schnell ausblenden
				_bossKampf = true;
				MusikAusblenden(BossFinaleAusblenden, stoppen: false);
			}
		};

		// Ende der Pause beim Phasenwechsel: jetzt beginnt das 1 gegen 1 → Finale-Lied sofort voll
		endboss.PhaseTransition += aktiv =>
		{
			if (aktiv || endboss.CurrentPhase != BossFinalePhase || !_sounds.ContainsKey("boss_musik_finale"))
				return;
			GD.Print("SoundManager: Endboss Phase 3 → Musik 'boss_musik_finale'");
			PlayMusic("boss_musik_finale");
		};

		// Boss besiegt: Musik aus, damit "boss_tot" und danach "semester_geschafft" allein laufen
		endboss.Died += _ =>
		{
			if (!_bossKampf)
				return;
			_bossKampf = false;
			MusikAusblenden(BossTotAusblenden, stoppen: true);
		};
	}

	// Blendet die Musik aus (und stoppt sie danach, wenn stoppen = true)
	private void MusikAusblenden(float dauer, bool stoppen)
	{
		if (!_musik.Playing)
		{
			// Musik ist gerade pausiert (z. B. während einer Durchsage): dann einfach direkt stoppen
			if (stoppen)
			{
				_musik.Stop();
				_musik.StreamPaused = false;
			}
			return;
		}
		_naechsteMusik = null;
		_musikEndet = true;
		_musikTween?.Kill();
		_musikTween = CreateTween();
		_musikTween.TweenProperty(_musik, "volume_db", StilleDb, dauer);
		_musikTween.TweenCallback(Callable.From(() =>
		{
			_musikEndet = false;
			if (stoppen)
				_musik.Stop();
		}));
	}

	// Wechselt die Musik weich: altes Lied ausblenden, neues Lied einblenden
	private void WechsleMusikSanft(string name)
	{
		if (!_sounds.TryGetValue(name, out var stream))
			return;
		if (_naechsteMusik == stream)
			return; // wechselt schon dahin
		if (_naechsteMusik == null && _musik.Stream == stream && (_musik.Playing || _musik.StreamPaused))
			return; // läuft schon

		// Läuft gerade eine Durchsage oder noch gar keine Musik? Dann normal starten
		// (PlayMusic wartet von selbst, bis die Durchsage vorbei ist)
		if (_durchsage != null || !_musik.Playing)
		{
			PlayMusic(name);
			return;
		}

		_naechsteMusik = stream;
		_naechsteMusikName = name;
		_musikTween?.Kill();
		_musikTween = CreateTween();
		_musikTween.TweenProperty(_musik, "volume_db", StilleDb, MusikWechselZeit);
		_musikTween.TweenCallback(Callable.From(NaechsteMusikStarten));
		_musikTween.TweenProperty(_musik, "volume_db", Lautstaerke(name, MusikLautstaerke), MusikWechselZeit);
	}

	// Startet das Lied, zu dem gerade gewechselt wird (erst leise, es wird danach eingeblendet)
	private void NaechsteMusikStarten()
	{
		if (_naechsteMusik == null)
			return;
		ImmerWiederholen(_naechsteMusik);
		_musik.Stream = _naechsteMusik;
		_musikName = _naechsteMusikName;
		_naechsteMusik = null;
		_musik.VolumeDb = StilleDb;
		_musik.Play();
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
			// Im Spiel: hat die aktuelle Map ein eigenes Lied, läuft das statt der normalen Spielmusik
			if (musikName == "spiel_musik" && _ortMusik != null)
				musikName = _ortMusik;

			// Lied (noch) nicht eingetragen, z. B. Shop ohne eigenes Lied? Dann läuft die alte Musik einfach weiter
			if (!_sounds.ContainsKey(musikName))
			{
				GD.Print($"SoundManager: Szene '{szenenName}': Musik '{musikName}' ist noch nicht eingetragen → alte Musik läuft weiter");
				return;
			}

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
			button.MouseEntered += () => Play("hover"); // Hover kommt sehr oft → Musik dabei nicht leiser machen
			button.Pressed += () => Play("klick", musikKurzLeiser: true);
		}
		else if (node is Boss boss)
		{
			// Als Durchsage: Musik pausiert, und in der Boss-Woche ersetzt der Boss-Sound den Gong
			PlayDurchsageWennDa("boss_kommt");
			boss.Died += _ => PlayWennDa("boss_tot");
			// Sturmangriff: Boss bleibt stehen und lädt auf – nur in der Nähe hörbar
			boss.DashStarted += _ => PlayInDerNaeheWennDa("sturmangriff", boss);
			// Schuss (Fächer oder Ring): Boss-Schüsse machen Schaden → immer hörbar, egal wie weit weg
			boss.Shot += _ => PlayWennDa("schuss");

			// Nur der Endboss hat Phasen → eigene Boss-Musik mit Liedwechsel in Phase 3
			if (boss is ExamBoss endboss && endboss.Phases.Count > 0)
				EndbossVerbinden(endboss);
		}
		else if (node is Enemy enemy)
		{
			enemy.Died += _ => PlayWennDa("gegner_tot");
			// Sturmangriff (z. B. Hausaufgabenstapel): Gegner bleibt stehen und lädt auf – nur in der Nähe hörbar
			enemy.DashStarted += _ => PlayInDerNaeheWennDa("sturmangriff", enemy);
			// Schuss: die Müdigkeit hat einen eigenen, leisen Sound (harmlos), alle anderen den normalen Schuss.
			// Nur in der Nähe hörbar, weil oft viele gleichzeitig schießen.
			enemy.Shot += _ => PlayInDerNaeheWennDa(enemy is Tiredness ? "muedigkeit_schuss" : "schuss", enemy);
		}
		else if (node is BikeLane radweg)
		{
			// Fahrradspur: eigene Regel (siehe FahrradSound), weil die Spur 5000 Pixel lang ist
			radweg.Triggered += name => FahrradSound(name, radweg);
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
			// Neues Spiel: erst mal normale Spielmusik, danach je nach Map (siehe MusikFuerOrt)
			_ortMusik = null;
			_bossKampf = false;
			wellen.LocationChanged += (index, ortName) => OrtGewechselt(ortName);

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

		if (!_instance.NochPlatz(name))
			return; // läuft schon oft genug gleichzeitig

		var player = new AudioStreamPlayer2D();
		player.Stream = stream;
		player.VolumeDb = Lautstaerke(name, EffektLautstaerke);
		player.PitchScale = Tonhoehe(name);
		player.MaxDistance = LevelHoerweite;
		player.Attenuation = LevelLeiserWerden;
		_instance.AddChild(player);
		_instance.Merken(name, player);
		player.GlobalPosition = quelle.GlobalPosition;
		player.Play();
		player.Finished += player.QueueFree;
	}

	// Fahrradspur: Die Spur ist sehr lang (5000 Pixel), der Sound käme sonst aus ihrer Mitte (oft viel zu weit weg).
	// "fahrrad_klingel": hört man, sobald die Spur auf dem Bildschirm zu sehen ist (egal an welcher Stelle).
	// "fahrrad_treffer": trifft nur den Spieler selbst → immer hörbar.
	private void FahrradSound(string name, BikeLane radweg)
	{
		if (!IsInstanceValid(radweg))
			return;
		if (name != "fahrrad_klingel")
		{
			PlayWennDa(name);
			return;
		}

		var kamera = GetViewport().GetCamera2D();
		if (kamera == null)
		{
			PlayWennDa(name);
			return;
		}

		// Punkt auf der Spur, der der Bildschirmmitte am nächsten ist
		Vector2 mitte = kamera.GetScreenCenterPosition();
		Vector2 richtung = radweg.GlobalTransform.X.Normalized();
		float halbeLaenge = radweg.Length / 2f;
		float abstandEntlang = Mathf.Clamp((mitte - radweg.GlobalPosition).Dot(richtung), -halbeLaenge, halbeLaenge);
		Vector2 naechsterPunkt = radweg.GlobalPosition + richtung * abstandEntlang;

		// Ist dieser Punkt auf dem Bildschirm (plus etwas Rand, weil die Spur breit ist)?
		Vector2 halberBildschirm = GetViewport().GetVisibleRect().Size / kamera.Zoom / 2f;
		float rand = FahrradRand + radweg.Width / 2f;
		bool sichtbar = Mathf.Abs(naechsterPunkt.X - mitte.X) <= halberBildschirm.X + rand
					 && Mathf.Abs(naechsterPunkt.Y - mitte.Y) <= halberBildschirm.Y + rand;
		if (sichtbar)
			PlayWennDa(name);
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

		// Der Tod-Sound darf nicht abgeschnitten werden (z. B. vom Gong, wenn das Spiel neu startet)
		if (_instance._durchsage != null && IsInstanceValid(_instance._durchsage)
			&& _instance._durchsageName == "spieler_tot" && name != "spieler_tot")
		{
			GD.Print($"SoundManager: '{name}' übersprungen, der Tod-Sound läuft noch");
			return;
		}

		if (_instance._durchsage != null && IsInstanceValid(_instance._durchsage))
		{
			// Alte Durchsage abbrechen, Musik bleibt pausiert
			_instance._durchsage.Stop();
			_instance._durchsage.QueueFree();
		}
		else if (musik.Playing && !musik.StreamPaused)
		{
			// Wird gerade das Lied gewechselt (neue Map)? Dann gleich das neue nehmen
			_instance.NaechsteMusikStarten();
			_instance._musikTween?.Kill();
			if (_instance._musikEndet)
			{
				// Musik sollte gerade sowieso aufhören (z. B. Endboss besiegt): gleich ganz stoppen
				_instance._musikEndet = false;
				musik.Stop();
			}
			else
			{
				_instance._musikTween = _instance.CreateTween();
				_instance._musikTween.TweenProperty(musik, "volume_db", StilleDb, DurchsageAusblenden);
				_instance._musikTween.TweenCallback(Callable.From(() => { musik.StreamPaused = true; }));
			}
		}

		var player = new AudioStreamPlayer();
		player.Stream = stream;
		player.VolumeDb = Lautstaerke(name, EffektLautstaerke);
		// Keine Tonhöhen-Variation wie bei Play(): bei einer Melodie klingt das sonst schief
		_instance.AddChild(player);
		_instance._durchsage = player;
		_instance._durchsageName = name;
		player.Finished += () =>
		{
			player.QueueFree();
			if (_instance._durchsage != player)
				return; // wurde schon durch eine neuere Durchsage ersetzt
			_instance._durchsage = null;
			_instance._durchsageName = null;

			_instance._musikTween?.Kill();
			if (musik.Playing || musik.StreamPaused)
			{
				musik.StreamPaused = false;
				_instance._musikTween = _instance.CreateTween();
				_instance._musikTween.TweenProperty(musik, "volume_db", _instance.MusikZiel, DurchsageEinblenden);
			}
		};
		player.Play();
	}

	// Macht die Musik kurz leiser und dann sanft wieder normal laut
	private void MusikKurzLeiser()
	{
		if (!_musik.Playing || _durchsage != null || _naechsteMusik != null || _musikEndet)
			return; // nicht während einer Durchsage oder eines Liedwechsels

		_musikTween?.Kill();
		_musikTween = CreateTween();
		_musikTween.TweenProperty(_musik, "volume_db", MusikZiel - MusikKurzLeiserUm, 0.05);
		_musikTween.TweenInterval(0.4);
		_musikTween.TweenProperty(_musik, "volume_db", MusikZiel, 0.6);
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

		if (!_instance.NochPlatz(name))
			return; // läuft schon oft genug gleichzeitig

		if (musikKurzLeiser)
			_instance.MusikKurzLeiser();

		var player = new AudioStreamPlayer();
		player.Stream = stream;
		player.VolumeDb = Lautstaerke(name, EffektLautstaerke);
		player.PitchScale = Tonhoehe(name); // leicht variieren, damit es nicht nervt
		_instance.AddChild(player);
		_instance.Merken(name, player);
		player.Play();
		player.Finished += player.QueueFree;
	}

	// ===== HILFEN FÜR LAUTSTÄRKE, TONHÖHE UND "NICHT ZU OFT GLEICHZEITIG" =====
	// Lautstärke eines Sounds = Grundlautstärke + Anpassung aus der Liste oben
	private static float Lautstaerke(string name, float basis)
	{
		return basis + (name != null && Anpassung.TryGetValue(name, out var db) ? db : 0f);
	}

	// Ziel-Lautstärke für das Lied, das gerade läuft
	private float MusikZiel => Lautstaerke(_musikName, MusikLautstaerke);

	// Tonhöhe leicht zufällig (außer bei Melodien wie level_up)
	private static float Tonhoehe(string name)
	{
		return OhneTonhoehe.Contains(name) ? 1f : (float)GD.RandRange(0.95, 1.05);
	}

	// Läuft dieser Sound schon zu oft gleichzeitig?
	private bool NochPlatz(string name)
	{
		return !_laeuftGerade.TryGetValue(name, out var anzahl) || anzahl < MaxGleichzeitig;
	}

	// Zählt mit, wie oft ein Sound gerade läuft (wird wieder weniger, wenn er fertig ist)
	private void Merken(string name, Node player)
	{
		_laeuftGerade[name] = (_laeuftGerade.TryGetValue(name, out var anzahl) ? anzahl : 0) + 1;
		player.TreeExiting += () => _laeuftGerade[name] = Mathf.Max(0, _laeuftGerade[name] - 1);
	}
	// ======================================================================

	// Musik soll sich immer wiederholen – so muss man in Godot beim Import nicht extra "Loop" anhaken
	private static void ImmerWiederholen(AudioStream stream)
	{
		if (stream is AudioStreamMP3 mp3)
			mp3.Loop = true;
		else if (stream is AudioStreamOggVorbis ogg)
			ogg.Loop = true;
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
		_instance._naechsteMusik = null; // ein laufender sanfter Wechsel wird dadurch ersetzt
		_instance._musikEndet = false;
		ImmerWiederholen(stream);
		_instance._musik.Stream = stream;
		_instance._musikName = name;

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
		_instance._musik.VolumeDb = _instance.MusikZiel;
		_instance._musik.Play();
		GD.Print($"SoundManager: Musik '{name}' läuft (Lautstärke {_instance.MusikZiel} dB)");
	}

	public static void StopMusic()
	{
		if (_instance == null)
			return;
		_instance._musikTween?.Kill();
		_instance._naechsteMusik = null;
		_instance._musikEndet = false;
		_instance._musik.Stop();
		_instance._musik.StreamPaused = false;
	}
}
