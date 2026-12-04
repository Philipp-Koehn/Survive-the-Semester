extends SceneTree
# Headless-Tests für Gegner und Leveldesign (nicht Teil des Spiels).
# Aufruf aus dem Projektordner:
#   Godot --headless --path . -s res://tests/headless/level_test.gd -- soak <woche> <sekunden>
#   Godot --headless --path . -s res://tests/headless/level_test.gd -- gaenge
#   ... -- campus | bibliothek | mensa | hoersaal
#   ... -- spawn <woche>      Spawn-Stresstest (ganzer Körper, Notlösung, Boss-Helfer)
#   ... -- ortswechsel        Boss und Spieler beim Wechsel Bibliothek -> Mensa
#   ... -- kurve              Spawner-Werte jeder Woche = data/Enemies/semester_balance.tres
#   ... -- gruppe             Gruppen-Spawn (3 pro Spawn in Woche 12) und Obergrenze
#   ... -- flaeche <ort>      Flood-Fill (keine Sackgassen/abgeschlossenen Flächen), freie Mitte/Radwege/Sprenger/Kisten/Items
#   ... -- haengen <szenario> Spieler hinter Hindernis, 6 Gegner von der anderen Seite: kommen sie an?
#   ... -- ruhezone           Takt der Ruhezone: aus/an, Ankündigung, Bremse, vorzeitig aus beim Verstecken
#   ... -- spender <ort>      Loot-Spender: springen auf, Loot frei, Gewichte (Item-Punkte aus)
#   ... -- bossort <fall>     Boss erscheint am Marker: professor | marker_betreten | zwischenpruefung
#   ... -- endboss            Professor mit drei Phasen: Kontingent je Phase, Schwellen, Pause, Auflösen, Signale, SemesterFinished
#   ... -- durchlaufen        Gegner laufen durch eine Gegner-Mauer, Klumpen wird weich auseinandergeschoben
#   ... -- dash               Hausaufgabenstapel: lädt auf, sprintet, verfehlt beim Ausweichen, kein Sturm durch Hindernisse
#   ... -- muedigkeit         Müdigkeit schießt 1 Geschoss: verlangsamt bei Treffer, verfehlt beim Ausweichen, Reichweite, Sicht
#   ... -- zwischenpruefung <5|10>  Bosswoche: Wochengegner und Helfer insgesamt unter dem Deckel, Woche endet mit dem Boss
#   ... -- items <ort>        Kisten und Item-Punkte: Anzahl, frei, Loot, Kiste füllt sich pro Woche
#   ... -- wochenende <fall>  Woche endet durch Besiegen: kills | trittbrett | boss | nachzuegler | notbremse
#   ... -- endlos_kurve       Endlos-Kurve ab Woche 15 = Formel und Tabelle, Grenzen, steigt an, Anschluss an Woche 14
#   ... -- endlos_start <woche>  Endlos-Start in Woche 15+: Runde, Woche der Runde, Ort, Spawner-Werte, Mix, Zwischenprüfung, Schaden
#   ... -- endlos_runde [start]  Rundenende ab Woche start (23 = Runde 2, 13 = Semester): Prüfungsphase, Professor,
#                             Semesterferien (Heilung, Auflösen), nächste Runde in den Gängen
#   ... -- endlos_boss <prof|zp> <runde>  Boss-Skalierung pro Runde (Tabelle), Original-Szene und Phasen bleiben unverändert
#   ... -- soak_endlos <woche> <sekunden>  Dauerlauf im Endlos-Modus (nur mit SOAK=1 in run_tests.sh)
#   ... -- teilen | teilen_wand | teilen_aufloesen | teilen_woche | teilen_aus
#                             Hausaufgabenstapel teilt sich beim Tod in 2 Deadlines: frei, Wochenwerte, Schutz,
#                             an Wand/Hindernis, nicht beim Auflösen, Wochenzählung, Anzahl 0 = aus, keine Kette
#   ... -- boss_treffer <prof|zp|zpp>  Boss-Hitbox: A Bild gegen Hitbox, B Hitbox per Physik da (auch Sturm/Wechselpause),
#                             C echter Stift aus 16 Winkeln trifft, D [INFO] Fälle, die an Philipps Code scheitern
#   ... -- modus [endlos]     Spielmodus: Standard Semester, mit TestMode Endlos; Semester-Ablauf unverändert
# Achtung: Läufe können über MetaProgress Credits in den lokalen Spielstand schreiben.
# run_tests.sh sichert den Spielstand vorher und stellt ihn danach wieder her.

var main: Node
var player: Node2D
var mode := ""
var week := 1
const MIDTERM_WEEKS := [5, 10] # Bosswochen (WaveManager.MidtermWeeks)
var t := 0.0
var duration := 60.0
var next_log := 0.0
var samples := []
var triggers := {}
var step := 0
var fails := 0

const LOCATION_WEEKS = {"gaenge": 1, "campus": 3, "bibliothek": 6, "mensa": 9, "hoersaal": 12}

# Orts-Tests
var room: Node2D
var door: Node
var chest: Node
var machine: Node
var spawned := []

func _initialize():
	var args := OS.get_cmdline_user_args()
	mode = args[0] if args.size() > 0 else "soak"
	week = int(args[1]) if args.size() > 1 else 1
	if args.size() > 2:
		duration = float(args[2])

	node_added.connect(_on_node_added)
	main = load("res://main.tscn").instantiate()
	main.get_node("PlayerController/PlayerStats").set("MaxHealth", 1000000) # Test-Spieler stirbt nicht
	var wm = main.get_node("WaveManager")
	if mode == "spawn":
		wm.set("TestStartWeek", week)
		wm.set("MaxWeekDuration", 0.0)
	elif mode == "kurve":
		wm.set("TestEnemyCountFactor", 0.0) # Wochen sofort geschafft
		wm.set("WeekBreak", 0.05)
		wm.set("BossWarningTime", 0.05)
	elif mode == "gruppe":
		wm.set("TestStartWeek", 12)
		wm.set("MaxWeekDuration", 0.0)
	elif mode == "ortswechsel":
		wm.set("TestStartWeek", 8)
		wm.set("TestEnemyCountFactor", 0.0) # Woche 8 sofort geschafft, nach der Pause Woche 9 (Mensa)
		wm.set("WeekBreak", 1.0)
	elif LOCATION_WEEKS.has(mode):
		wm.set("TestStartWeek", LOCATION_WEEKS[mode])
		wm.set("MaxWeekDuration", 0.0)
	elif mode == "flaeche":
		wm.set("TestStartWeek", LOCATION_WEEKS[args[1]])
		wm.set("MaxWeekDuration", 0.0)
	elif mode == "haengen":
		wm.set("TestStartWeek", STUCK_CASES[args[1]][0])
		wm.set("MaxWeekDuration", 0.0)
	elif mode == "ruhezone":
		wm.set("TestStartWeek", 6)
		wm.set("MaxWeekDuration", 0.0)
	elif mode == "spender":
		wm.set("TestStartWeek", LOCATION_WEEKS[args[1]])
		wm.set("MaxWeekDuration", 0.0)
	elif mode == "bossort":
		wm.set("MaxWeekDuration", 0.0)
		if args[1] == "zwischenpruefung":
			wm.set("TestStartWeek", 4); wm.set("TestEnemyCountFactor", 0.0)
			wm.set("WeekBreak", 0.2); wm.set("BossWarningTime", 1.5)
		else:
			wm.set("TestStartWeek", 15); wm.set("ExamBossDelay", 1.0)
		wm.connect("BossSpawnMarked", func(n, pos, sec): marks.append([n, pos, sec]))
		wm.connect("BossSpawned", func(b): spawn_positions.append(b.global_position))
	elif mode == "endboss":
		wm.set("TestStartWeek", 15); wm.set("ExamBossDelay", 0.5); wm.set("MaxWeekDuration", 0.0)
		wm.connect("SemesterFinished", func(): eb_events.append(["semester_geschafft", snappedf(t, 0.01)]))
		wm.connect("EnemiesRemainingChanged", func(r, tot): eb_remaining = [r, tot])
		wm.connect("BossSpawned", func(b):
			eb_boss = b
			b.connect("PhaseChanged", func(ph): eb_events.append(["phase", ph]))
			b.connect("PhaseTransition", func(on): eb_events.append(["pause_an" if on else "pause_aus", snappedf(t, 0.01)]))
			b.connect("HealthChanged", func(hp, mx): eb_health.append(hp); eb_health_max.append(mx))
			b.connect("HealthRefilled", func(mx): eb_events.append(["aufgefuellt", mx]))
			b.connect("SmallEnemiesDissolved", func(n): eb_events.append(["aufgeloest", n])))
		main.get_node("EnemySpawner").connect("OffspringSpawned", func(c, _p): eb_offspring[c.get_instance_id()] = true)
	elif mode == "durchlaufen" or mode == "dash" or mode == "muedigkeit":
		wm.set("TestStartWeek", 3); wm.set("MaxWeekDuration", 0.0)
	elif mode == "boss_treffer":
		wm.set("TestStartWeek", 1); wm.set("MaxWeekDuration", 0.0)
		wm.process_mode = Node.PROCESS_MODE_DISABLED # keine Wochen, keine Bosse vom WaveManager
	elif mode.begins_with("teilen"):
		wm.set("TestStartWeek", 9); wm.set("MaxWeekDuration", 0.0)
		if mode == "teilen_woche":
			wm.set("TestEnemyCountFactor", 0.03) # 74 × 0,03 = 2 Gegner
			wm.connect("WeekChanged", func(_wk): main.get_node("EnemySpawner").set("EnemyScenes", [load(STACK_SCENE)]))
			wm.connect("EnemiesRemainingChanged", func(r, tot): tl_remaining = [r, tot])
			wm.connect("WeekCleared", func(wk): tl_cleared.append(wk))
	elif mode == "endlos_start":
		wm.set("TestMode", 2); wm.set("TestStartWeek", week); wm.set("MaxWeekDuration", 0.0)
		wm.connect("EndlessRoundStarted", func(r): es_rounds.append(r))
		wm.connect("WeekChanged", func(wk):
			if es_snapshot.is_empty(): es_snapshot = spawner_snapshot(wk))
	elif mode == "endlos_runde":
		er_start = week if args.size() > 1 else 23
		wm.set("TestMode", 2); wm.set("TestStartWeek", er_start); wm.set("TestEnemyCountFactor", 0.0)
		wm.set("WeekBreak", 0.05); wm.set("BossWarningTime", 0.05); wm.set("ExamBossDelay", 0.3); wm.set("MaxWeekDuration", 0.0)
		var curve = load("res://data/Enemies/endless_balance.tres").duplicate()
		curve.set("BreakDuration", 1.0)
		wm.set("EndlessCurve", curve)
		wm.connect("WeekChanged", func(wk):
			er_weeks.append(wk)
			if wk == er_start + 2: er_round3_t = t)
		wm.connect("EndlessRoundStarted", func(r): er_rounds.append(r))
		wm.connect("ExamPhaseStarted", func(): er_exam = true)
		wm.connect("SemesterFinished", func(): er_semester = true)
		wm.connect("BossSpawned", func(b): er_boss_names.append(b.get("BossName")))
		wm.connect("EndlessRoundCleared", func(r):
			er_cleared.append(r)
			er_clear_t = t
			# Spieler vorher verletzen und Schild leeren, damit die Heilung messbar ist
			var stats = player.get_node("PlayerStats")
			stats.call("TakeDamage", 600000)
			er_hp_before = stats.get("Health"))
	elif mode == "endlos_boss":
		ebs_kind = args[1]
		ebs_round = int(args[2])
		var start: int
		if ebs_kind == "prof":
			start = 14 if ebs_round <= 1 else 14 + (ebs_round - 1) * 10   # letzte Woche der Runde
			wm.set("TestEnemyCountFactor", 0.0); wm.set("WeekBreak", 0.05); wm.set("ExamBossDelay", 0.3)
		else:
			start = 5 if ebs_round <= 1 else 15 + (ebs_round - 2) * 10 + 3 # Woche 4 der Runde (Semester: Woche 5)
		wm.set("TestMode", 2); wm.set("TestStartWeek", start); wm.set("MaxWeekDuration", 0.0)
		wm.connect("BossSpawned", func(b): ebs_boss = b)
	elif mode == "soak_endlos":
		wm.set("TestMode", 2); wm.set("TestStartWeek", week)
	elif mode == "modus":
		rm_endless = args.size() > 1 and args[1] == "endlos"
		if rm_endless:
			wm.set("TestMode", 2) # WaveManager.ModeOverride.Endless
		wm.set("TestEnemyCountFactor", 0.0) # Wochen sofort geschafft
		wm.set("WeekBreak", 0.05); wm.set("BossWarningTime", 0.05)
		wm.connect("WeekChanged", func(wk): rm_weeks.append(wk))
		wm.connect("ExamPhaseStarted", func(): rm_exam = true)
	elif mode == "zwischenpruefung":
		wm.set("TestStartWeek", week); wm.set("MaxWeekDuration", 0.0)
		wm.connect("WeekCleared", func(wk): zp_cleared = t)
		main.get_node("EnemySpawner").connect("EnemySpawned", func(e): zp_week_spawned += 1)
	elif mode == "items":
		wm.set("TestStartWeek", LOCATION_WEEKS[args[1]])
		wm.set("MaxWeekDuration", 0.0)
	elif mode == "wochenende":
		var test_case: String = args[1]
		wm.set("MaxWeekDuration", 0.0)
		match test_case:
			"kills": wm.set("TestStartWeek", 1); wm.set("TestEnemyCountFactor", 0.2)         # 5 Gegner (25 × 0,2)
			"trittbrett": wm.set("TestStartWeek", 1); wm.set("TestEnemyCountFactor", 0.08)  # 2 Gegner (25 × 0,08)
			"boss": wm.set("TestStartWeek", 5); wm.set("TestEnemyCountFactor", 0.125)       # 3 Gegner (24 × 0,125) + Zwischenprüfung
			"nachzuegler": wm.set("TestStartWeek", 2); wm.set("TestEnemyCountFactor", 0.13); wm.set("StragglerTime", 2.0) # 4 Gegner (30 × 0,13; Regel ab <= 5)
			"notbremse": wm.set("TestStartWeek", 3); wm.set("TestEnemyCountFactor", 0.15); wm.set("MaxWeekDuration", 6.0)  # 5 Gegner (35 × 0,15)
		wm.connect("EnemiesRemainingChanged", func(r, tot): last_remaining = [r, tot])
		wm.connect("WeekCleared", func(w): cleared.append(w))
		wm.connect("WeekChanged", func(w): started.append(w))
		wm.connect("StragglersRelocated", func(n): relocated += n)
	else:
		wm.set("TestStartWeek", week)
	root.add_child(main)
	current_scene = main
	player = main.get_node("PlayerController")
	if mode == "gruppe" or mode == "kurve" or mode == "wochenende":
		player.get_node("WeaponInventory").process_mode = Node.PROCESS_MODE_DISABLED
	if mode == "kurve":
		var w = main.get_node("WaveManager")
		w.connect("WeekChanged", func(wk): curve_rows.append(spawner_snapshot(wk)))
		w.connect("ExamPhaseStarted", func(): curve_exam = spawner_snapshot(15))
	if LOCATION_WEEKS.has(mode) or mode == "spawn" or mode == "ortswechsel" or mode == "items" or mode == "flaeche" or mode == "haengen" or mode == "ruhezone" or mode == "spender" or mode == "bossort" or mode == "endboss" or mode == "durchlaufen" or mode == "dash" or mode == "muedigkeit":
		main.get_node("EnemySpawner").process_mode = Node.PROCESS_MODE_DISABLED
		player.get_node("WeaponInventory").process_mode = Node.PROCESS_MODE_DISABLED
	if mode == "boss_treffer":
		player.get_node("WeaponInventory").process_mode = Node.PROCESS_MODE_DISABLED
		main.get_node("EnemySpawner").process_mode = Node.PROCESS_MODE_DISABLED
	if mode.begins_with("teilen"):
		player.get_node("WeaponInventory").process_mode = Node.PROCESS_MODE_DISABLED
		if mode != "teilen_woche": main.get_node("EnemySpawner").process_mode = Node.PROCESS_MODE_DISABLED
		main.get_node("EnemySpawner").connect("OffspringSpawned", func(c, par):
			tl_children.append(c)
			tl_parents.append(par)
			c.connect("Died", func(_e): tl_died += 1))
	if mode == "endlos_start":
		main.get_node("EnemySpawner").process_mode = Node.PROCESS_MODE_DISABLED
		player.get_node("WeaponInventory").process_mode = Node.PROCESS_MODE_DISABLED
	if mode == "endlos_runde" or mode == "endlos_boss":
		player.get_node("WeaponInventory").process_mode = Node.PROCESS_MODE_DISABLED
	if mode == "endlos_boss":
		main.get_node("EnemySpawner").process_mode = Node.PROCESS_MODE_DISABLED
	if mode == "zwischenpruefung": # Spieler besiegt die Gegner im Test selbst
		player.get_node("WeaponInventory").process_mode = Node.PROCESS_MODE_DISABLED
	print("[TEST] Modus ", mode, " Woche ", week, " Dauer ", duration)

func _on_node_added(node: Node):
	if mode == "muedigkeit" and node is Area2D and node.get_script() != null \
		and node.get_script().resource_path.ends_with("EnemyProjectile.cs"):
		md_projectiles += 1
		var f := Engine.get_physics_frames()
		md_burst = md_burst + 1 if f == md_burst_frame else 1
		md_burst_frame = f
		md_max_burst = max(md_max_burst, md_burst)
		node.connect("HitPlayer", func(_p): md_hits += 1)
	if mode == "zwischenpruefung" and node is Area2D and node.get_script() != null \
		and node.get_script().resource_path.ends_with("EnemyProjectile.cs") and zp_boss != null and step == 0 		and float(node.get("SlowFactor")) >= 1.0: # nur Boss-Geschosse, nicht die verlangsamenden der Müdigkeit
		zp_projectiles += 1
		var f := Engine.get_physics_frames()
		zp_burst = zp_burst + 1 if f == zp_burst_frame else 1
		zp_burst_frame = f
		zp_max_burst = max(zp_max_burst, zp_burst)
	if mode == "spender" and node.get_script() != null:
		var sp: String = node.get_script().resource_path
		if sp.ends_with("LootDispenser.cs"):
			node.set("MinInterval", 1.0); node.set("MaxInterval", 1.5)
			dispensers.append(node)
			node.connect("Triggered", func(n): dispenser_triggers[n] = dispenser_triggers.get(n, 0) + 1)
		elif sp.ends_with("ItemSpawnPoint.cs"):
			node.process_mode = Node.PROCESS_MODE_DISABLED # nur Spender-Loot zählen
		elif sp.ends_with("Pickup.cs"):
			loot_kinds.append(int(node.get("Type")))
			loot_last_t = t
			loot.append(node)
	if mode == "ruhezone" and node.get_script() != null and node.get_script().resource_path.ends_with("QuietZone.cs"):
		node.set("InactiveMin", 2.0); node.set("InactiveMax", 2.0)
		node.set("ActiveMin", 6.0); node.set("ActiveMax", 6.0)
		node.set("WarningTime", 0.5); node.set("MaxPlayerStay", 1.5)
		node.connect("QuietZoneChanged", func(on): qz_events.append(["an" if on else "aus", snappedf(t, 0.1)]))
		node.connect("QuietZoneWarning", func(on): qz_events.append(["warnung_an" if on else "warnung_aus", snappedf(t, 0.1)]))
	if watch_minions and node is CharacterBody2D and node.is_in_group("enemies") == false and not node.is_in_group("player"):
		check_body_later.call_deferred(node, "Boss-Helfer")
	if node.has_signal("Triggered") and not node.is_connected("Triggered", _on_triggered):
		node.connect("Triggered", _on_triggered)
	if mode == "gaenge" and node.get_class() == "StaticBody2D" and node.get("MinInterval") != null:
		node.set("MinInterval", 1.0)   # Spinde im Test schnell aufspringen lassen
		node.set("MaxInterval", 2.0)

func _on_triggered(name: String):
	triggers[name] = triggers.get(name, 0) + 1

func count(group: String) -> int:
	return get_nodes_in_group(group).size()

func count_class(group: String, script_name: String) -> int:
	var n := 0
	for node in get_nodes_in_group(group):
		var s = node.get_script()
		if s and s.resource_path.ends_with(script_name):
			n += 1
	return n

func check(ok: bool, text: String):
	print("[OK] " if ok else "[FAIL] ", text)
	if not ok:
		fails += 1

func _process(delta):
	# Testzeit = Simulationszeit (gezählte Physikschritte). Unter Last rechnet Godot nicht alle
	# Physikschritte nach; mit Echtzeit würden Gegner in derselben Testzeit weniger weit kommen.
	t = Engine.get_physics_frames() / float(Engine.physics_ticks_per_second)
	if _exiting > 0: return clean_exit()
	# Level-Up-Auswahl pausiert das Spiel: automatisch die erste Option wählen
	var up = player.get_node("UpgradeManager")
	if up.get("IsChoosing"):
		up.call("Choose", 0)

	match mode:
		"gaenge": return gaenge_test()
		"campus": return campus_test()
		"bibliothek": return bibliothek_test()
		"mensa": return mensa_test()
		"hoersaal": return hoersaal_test()
		"spawn": return spawn_test()
		"ortswechsel": return location_change_test()
		"kurve": return curve_test()
		"gruppe": return group_test()
		"wochenende": return week_end_test()
		"items": return items_test()
		"flaeche": return area_test()
		"haengen": return stuck_test()
		"ruhezone": return quiet_zone_test()
		"spender": return dispenser_test()
		"bossort": return boss_place_test()
		"endboss": return endboss_test()
		"zwischenpruefung": return midterm_test()
		"durchlaufen": return pass_through_test()
		"dash": return dash_test()
		"muedigkeit": return tiredness_test()
		"modus": return mode_test()
		"endlos_kurve": return endless_curve_test()
		"endlos_start": return endless_start_test()
		"endlos_runde": return endless_round_test()
		"endlos_boss": return endless_boss_test()
		"teilen": return split_test()
		"boss_treffer": return boss_hit_test()
		"teilen_wand": return split_wall_test()
		"teilen_aufloesen": return split_dissolve_test()
		"teilen_woche": return split_week_test()
		"teilen_aus": return split_off_test()
	return soak_test()

func soak_test() -> bool:
	if t >= next_log:
		next_log += 5.0
		var sample = {
			"t": int(t),
			"gegner": count("enemies"),
			"bosse": count("bosses"),
			"geschosse": count_class("enemy_attacks", "EnemyProjectile.cs"),
			"boden": count_class("enemy_attacks", "GroundAttack.cs"),
			"pickups": count("pickups"),
			"nodes": int(Performance.get_monitor(Performance.OBJECT_NODE_COUNT)),
		}
		samples.append(sample)
		print("[COUNT] ", sample)
	if t >= duration:
		# Wachstum: letztes Drittel gegen mittleres Drittel vergleichen
		var n := samples.size()
		var mid = samples[n / 3]["nodes"]
		var last = samples[n - 1]["nodes"]
		var peak := 0
		for s in samples:
			peak = max(peak, s["nodes"])
		print("[RESULT] Nodes Mitte ", mid, " Ende ", last, " Maximum ", peak, " Trigger ", triggers)
		var most := 0
		for s in samples: most = max(most, s["gegner"])
		var limit: int = {15: 7, 5: 22, 10: 24}.get(week, 0)
		if limit > 0:
			check(most <= limit, "Woche %d: höchstens %d Gegner gleichzeitig, Boss mitgezählt (%d)" % [week, limit, most])
		return clean_exit()
	return false

func in_room(pos: Vector2) -> bool:
	var size: Vector2 = room.get("InnerSize")
	return Rect2(room.global_position - size / 2, size).has_point(pos)

func gaenge_test() -> bool:
	match step:
		0:
			if t < 0.5: return false
			var arena = get_first_node_in_group("arena")
			room = arena.get_node("Seminarraum")
			door = room.get("Door")
			chest = room.get_node("Kiste")
			machine = arena.get_node("EnergyDrinkAutomat")
			player.global_position = Vector2(100, -560) # am Automaten, Schild ist noch voll
			step = 1
		1:
			if t < 1.5: return false
			check(machine.get("IsReady") == true and triggers.get("energydrink", 0) == 0, "Automat wird bei vollem Schild nicht verbraucht")
			player.global_position = Vector2(-1550, 0) # vor der Tür
			step = 2
		2:
			if t < 2.5: return false
			check(door.get("IsOpen") == true and triggers.get("tuer_auf", 0) >= 1, "Tür geht auf, wenn der Spieler davor steht")
			player.global_position = Vector2(-1850, 250) # im Raum
			step = 3
		3:
			if t < 3.0: return false
			check(door.get("IsOpen") == true, "Tür bleibt offen, solange der Spieler im Raum ist")
			for p in [Vector2(-900, -200), Vector2(-700, 0), Vector2(-900, 250), Vector2(-500, 100)]:
				var e = load("res://scenes/enemies/enemy.tscn").instantiate()
				main.add_child(e)
				e.global_position = p
				spawned.append(e)
			step = 4
		4:
			if t < 13.0: return false
			var inside := 0
			for e in spawned:
				if is_instance_valid(e) and in_room(e.global_position): inside += 1
			check(inside >= 2, "Gegner finden durch die Tür in den Raum (%d/4 drin)" % inside)
			player.global_position = Vector2(900, 0) # weit weg im Gang
			step = 5
		5:
			if t < 25.0: return false
			var inside := 0
			for e in spawned:
				if is_instance_valid(e) and in_room(e.global_position): inside += 1
			check(inside == 0, "Gegner verlassen den Raum wieder (%d noch drin)" % inside)
			for e in spawned:
				if is_instance_valid(e): e.call("TakeDamage", 100000)
			step = 6
		6:
			if t < 29.0: return false
			check(door.get("IsOpen") == false and triggers.get("tuer_zu", 0) >= 1, "Tür schließt, wenn niemand mehr da ist")
			player.global_position = Vector2(-1850, 250)
			step = 7
		7:
			if t < 30.0: return false
			player.global_position = chest.global_position # Kiste berühren
			step = 8
		8:
			if t < 31.0: return false
			check(chest.get("IsOpen") == true and triggers.get("kiste_auf", 0) == 1, "Kiste öffnet bei Berührung")
			player.global_position = Vector2(-1850, -250)
			step = 9
		9:
			if t < 31.5: return false
			player.global_position = chest.global_position # zweites Mal
			step = 10
		10:
			if t < 32.5: return false
			check(triggers.get("kiste_auf", 0) == 1, "Kiste öffnet nur einmal")
			player.global_position = Vector2(100, -560)
			step = 11
		11:
			if t < 33.5: return false
			player.global_position = Vector2(100, -300)
			player.get_node("PlayerStats").call("TakeDamage", 10) # Schild 25 -> 15
			step = 12
		12:
			if t < 34.0: return false
			player.global_position = Vector2(100, -560)
			step = 13
		13:
			if t < 35.0: return false
			check(machine.get("IsReady") == false and triggers.get("energydrink", 0) == 1, "Automat löst bei Berührung aus und geht in Cooldown")
			check(triggers.get("spind_auf", 0) >= 3, "Spinde springen auf (%d×)" % triggers.get("spind_auf", 0))
			var pickups = get_nodes_in_group("pickups")
			check(pickups.size() >= 1, "Spinde lassen Loot fallen (%d liegen)" % pickups.size())
			if pickups.size() > 0:
				player.global_position = pickups[0].global_position
			step = 14
		14:
			if t < 36.0: return false
			check(triggers.get("pickup", 0) >= 1, "Loot wird bei Berührung eingesammelt")
			# Spawn-Test: Spieler im Raum, 40 Gegner über den Spawner erzeugen
			player.global_position = Vector2(-1850, 250)
			step = 15
		15:
			if t < 36.5: return false
			var spawner = main.get_node("EnemySpawner")
			var bad := 0
			var scene = load("res://scenes/enemies/enemy.tscn")
			for i in 40:
				var e = spawner.call("SpawnScene", scene)
				var pos: Vector2 = e.global_position
				for z in get_nodes_in_group("no_spawn"):
					if z.call("Contains", pos): bad += 1
				e.queue_free()
			check(bad == 0, "Kein Spawn im Seminarraum (%d von 40 im Raum)" % bad)
			step = 16
		16:
			if t < 37.0: return false
			# Pickups verschwinden nach ihrer Lebenszeit: alle Spinde jetzt lange zu lassen
			for n in get_nodes_in_group("obstacles"):
				if n.get("MinInterval") != null:
					n.set("MinInterval", 10000.0); n.set("MaxInterval", 10001.0)
			player.global_position = Vector2(900, 0)
			step = 17
		17:
			if t < 62.0: return false
			check(count("pickups") == 0, "Loot verschwindet nach 20 s (%d übrig)" % count("pickups"))
			print("[RESULT] Fehlgeschlagen: ", fails, " Trigger ", triggers)
			return true
	return false

func spawn_enemy(path: String, pos: Vector2) -> Node:
	var e = load(path).instantiate()
	main.add_child(e)
	e.global_position = pos
	spawned.append(e)
	return e

func near(value: float, target: float, tolerance := 0.06) -> bool:
	return abs(value - target) <= target * tolerance

func finish() -> bool:
	print("[RESULT] Fehlgeschlagen: ", fails, " Trigger ", triggers)
	return clean_exit()

var _exiting := 0

# Szene abräumen und erst ein paar Frames später beenden, damit nichts mehr läuft
func clean_exit() -> bool:
	if _exiting == 0 and is_instance_valid(main):
		main.queue_free()
	_exiting += 1
	return _exiting > 3

var probe: Node
var probe_hp := 0
var zones := []
var lanes := []

func campus_test() -> bool:
	match step:
		0:
			if t < 0.5: return false
			zones = get_nodes_in_group("slow_zones")
			lanes = get_nodes_in_group("bike_lanes")
			check(zones.size() == 3 and lanes.size() == 2, "Campus hat 3 Rasensprenger und 2 Radwege (%d/%d)" % [zones.size(), lanes.size()])
			spawn_enemy("res://scenes/enemies/enemy.tscn", zones[0].global_position + Vector2(30, 0))
			spawn_enemy("res://scenes/enemies/enemy.tscn", Vector2(800, -300))
			spawn_enemy("res://scenes/enemies/midterm_exam.tscn", zones[1].global_position)
			step = 1
		1:
			if t < 1.0: return false
			var v_in: float = spawned[0].velocity.length()
			var v_out: float = spawned[1].velocity.length()
			var v_boss: float = spawned[2].velocity.length()
			check(near(v_in, 120.0 * 0.6), "Gegner im nassen Gras auf 60 %% gebremst (%.0f statt 120)" % v_in)
			check(near(v_out, 120.0), "Gegner außerhalb normal schnell (%.0f)" % v_out)
			check(near(v_boss, 70.0), "Boss im nassen Gras nicht gebremst (%.0f statt 70)" % v_boss)
			for e in spawned: e.queue_free()
			spawned.clear()
			step = 2
		2:
			if t < 1.5: return false
			player.global_position = Vector2(0, -1700) # auf dem Radweg
			probe = spawn_enemy("res://scenes/enemies/homework_stack.tscn", Vector2(250, -1700))
			step = 3
		3:
			if t < 1.7: return false
			probe_hp = probe.get("Health")
			lanes[0].call("StartPass")
			check(lanes[0].get("IsActive") == true and triggers.get("fahrrad_klingel", 0) == 1, "Radweg warnt vor der Durchfahrt (Klingeln)")
			step = 4
		4:
			if t < 10.5: return false
			var hp = probe.get("Health") if is_instance_valid(probe) else -1
			check(hp >= 0 and hp <= probe_hp - 20, "Fahrrad trifft Gegner (%d -> %d HP)" % [probe_hp, hp])
			check(triggers.get("fahrrad_treffer", 0) == 1, "Fahrrad trifft Spieler genau einmal")
			check(lanes[0].get("IsActive") == false, "Radweg nach der Durchfahrt wieder frei")
			return finish()
	return false

func blocked_by_obstacle(pos: Vector2) -> bool:
	var q := PhysicsPointQueryParameters2D.new()
	q.position = pos
	for hit in root.get_world_2d().direct_space_state.intersect_point(q):
		if hit["collider"].is_in_group("obstacles"):
			return true
	return false

func spawn_check(where: Vector2, label: String):
	player.global_position = where
	var spawner = main.get_node("EnemySpawner")
	var scene = load("res://scenes/enemies/enemy.tscn")
	var bad := 0
	for i in 40:
		var e = spawner.call("SpawnScene", scene)
		if blocked_by_obstacle(e.global_position): bad += 1
		e.queue_free()
	check(bad == 0, "%s: kein Spawn in Hindernissen (%d von 40)" % [label, bad])

func bibliothek_test() -> bool:
	match step:
		0:
			if t < 0.5: return false
			zones = get_nodes_in_group("slow_zones")
			check(zones.size() == 1, "Bibliothek hat eine Ruhezone (%d)" % zones.size())
			zones[0].call("SetActiveNow", true) # Ruhezone läuft im Takt (Abschnitt 36), hier direkt an
			var shelves := 0
			for n in get_nodes_in_group("obstacles"):
				if n.name.begins_with("Regal"): shelves += 1
			check(shelves == 12, "12 Regale: 8 an der Wand, 4 freistehende Reihen (%d)" % shelves)
			player.global_position = Vector2(700, 700) # weit weg von der Zone
			spawn_enemy("res://scenes/enemies/enemy.tscn", zones[0].global_position)
			spawn_enemy("res://scenes/enemies/deadline.tscn", zones[0].global_position + Vector2(100, 100))
			spawn_enemy("res://scenes/enemies/enemy.tscn", Vector2(900, -900))
			spawn_enemy("res://scenes/enemies/midterm_programming.tscn", zones[0].global_position + Vector2(-200, 0))
			step = 1
		1:
			if t < 1.0: return false
			check(near(spawned[0].velocity.length(), 60.0), "Standard-Gegner in der Ruhezone halb so schnell (%.0f statt 120)" % spawned[0].velocity.length())
			check(near(spawned[1].velocity.length(), 110.0), "Deadline in der Ruhezone halb so schnell (%.0f statt 220)" % spawned[1].velocity.length())
			check(near(spawned[2].velocity.length(), 120.0), "Gegner außerhalb normal schnell (%.0f)" % spawned[2].velocity.length())
			check(near(spawned[3].velocity.length(), 75.0), "Boss in der Ruhezone nicht gebremst (%.0f statt 75)" % spawned[3].velocity.length())
			step = 2
		2:
			if t < 1.5: return false
			spawned[0].global_position = Vector2(900, 0) # aus der Zone heraus
			step = 3
		3:
			if t < 2.0: return false
			var e = spawned[0]
			var inside: bool = zones[0].call("ContainsPoint", e.global_position)
			check(not inside and near(e.velocity.length(), 120.0), "Nach Verlassen der Zone wieder normales Tempo (%.0f, drin: %s)" % [e.velocity.length(), inside])
			for x in spawned: if is_instance_valid(x): x.queue_free()
			spawned.clear()
			step = 4
		4:
			if t < 2.5: return false
			spawn_check(Vector2(-1100, 0), "Spieler am linken Rand")
			spawn_check(Vector2(0, 1100), "Spieler am unteren Rand")
			return finish()
	return false

var counter: Node

func mensa_test() -> bool:
	match step:
		0:
			if t < 0.5: return false
			var arena = get_first_node_in_group("arena")
			counter = arena.get_node("Essensausgabe")
			machine = arena.get_node("EnergyDrinkAutomat")
			var tables := 0
			for n in get_nodes_in_group("obstacles"):
				if n.name.begins_with("Tisch"): tables += 1
			check(tables == 11, "Mensa hat 11 Tische (%d)" % tables)
			player.global_position = counter.global_position + Vector2(0, 90) # vor der Theke, volles Leben
			step = 1
		1:
			if t < 1.5: return false
			check(counter.get("IsReady") == true and triggers.get("essen", 0) == 0, "Essensausgabe bei vollem Leben nicht verbraucht")
			player.global_position = Vector2(0, 0)
			player.get_node("PlayerStats").call("TakeDamage", 40) # Schild 25 weg, 15 Leben weg
			step = 2
		2:
			if t < 2.0: return false
			player.global_position = counter.global_position + Vector2(0, 90)
			step = 3
		3:
			if t < 3.0: return false
			check(counter.get("IsReady") == false and triggers.get("essen", 0) == 1, "Essensausgabe gibt Essen aus und ist danach leer")
			player.global_position = Vector2(0, 0)
			step = 4
		4:
			if t < 3.5: return false
			player.global_position = counter.global_position + Vector2(0, 90)
			step = 5
		5:
			if t < 4.5: return false
			check(triggers.get("essen", 0) == 1, "In derselben Woche kein zweites Essen")
			# Heilen wirkt seit Philipps Heal (02.12.2026): Der Spieler ist nach dem ersten Essen wieder voll.
			# Damit die neue Woche ausgibt statt "Satt", ihn vorher erneut verletzen (Vorschlag Philipp).
			player.get_node("PlayerStats").call("TakeDamage", 40) # wieder verletzt
			main.get_node("WaveManager").emit_signal("WeekChanged", 10) # neue Woche, Spieler steht noch davor
			step = 6
		6:
			if t < 5.0: return false
			check(triggers.get("essen_bereit", 0) == 1 and triggers.get("essen", 0) == 2, "Neue Woche: wieder bereit und sofort ausgegeben (Spieler steht davor)")
			player.global_position = machine.global_position + Vector2(0, 75)
			step = 7
		7:
			if t < 6.0: return false
			check(machine.get("IsReady") == false and triggers.get("energydrink", 0) == 1, "Energy-Drink-Automat in der Mensa löst aus (Schild war leer)")
			spawn_check(Vector2(-1300, 300), "Spieler neben einem Tisch")
			spawn_check(Vector2(0, -1400), "Spieler vor der Theke")
			return finish()
	return false

var board: Node
var boss: Node
var boss_start := Vector2.ZERO
var max_ground := 0
var max_proj := 0
var boss_path := 0.0
var boss_last := Vector2.ZERO

func hoersaal_test() -> bool:
	if is_instance_valid(boss):
		max_ground = max(max_ground, count_class("enemy_attacks", "GroundAttack.cs"))
		max_proj = max(max_proj, count_class("enemy_attacks", "EnemyProjectile.cs"))
		boss_path += boss.global_position.distance_to(boss_last)
		boss_last = boss.global_position
	match step:
		0:
			if t < 0.5: return false
			var arena = get_first_node_in_group("arena")
			board = arena.get_node("Tafel")
			var rows := 0
			for n in get_nodes_in_group("obstacles"):
				if n.name.begins_with("Sitzreihe"): rows += 1
			check(rows == 5, "Hörsaal hat 5 Sitzreihen (%d)" % rows)
			check(board.get("CurrentText") == "Vorlesung", "Tafel zeigt am Anfang \"Vorlesung\"")
			main.get_node("WaveManager").emit_signal("BossWarning", "Testklausur", 5.0)
			step = 1
		1:
			if t < 1.0: return false
			check(str(board.get("CurrentText")).contains("Testklausur") and triggers.get("tafel_warnung", 0) == 1, "Tafel zeigt Boss-Warnung (\"%s\")" % board.get("CurrentText"))
			main.get_node("WaveManager").emit_signal("ExamPhaseStarted")
			step = 2
		2:
			if t < 1.5: return false
			check(board.get("CurrentText") == "Prüfungsphase", "Tafel zeigt \"Prüfungsphase\"")
			# Endboss in den Hörsaal, Spieler bewegt sich im Kreis (weicht nicht aus, ist aber unverwundbar)
			boss = spawn_enemy("res://scenes/enemies/professor.tscn", Vector2(600, 0))
			boss_start = boss.global_position
			boss_last = boss_start
			step = 3
		3:
			player.global_position = Vector2(cos(t * 0.5), sin(t * 0.5)) * 500.0
			if t > 8.0 and int(boss.get("CurrentPhase")) == 1:
				boss.call("TakeDamage", 1100) # in Phase 2 (Bomben), Phase 1 hat nur Geschosse
			if t < 21.5: return false
			check(boss_path > 400.0, "Professor bewegt sich im Hörsaal (%.0f px in 20 s)" % boss_path)
			check(max_ground > 0, "Bodenangriffe im Hörsaal in Phase 2 (bis %d gleichzeitig)" % max_ground)
			check(max_proj > 0, "Geschosse im Hörsaal (bis %d gleichzeitig)" % max_proj)
			var arena = get_first_node_in_group("arena")
			check(arena.call("IsInside", boss.global_position, 0.0), "Professor bleibt in der Arena")
			boss.call("TakeDamage", 1000000)
			step = 4
		4:
			if t < 22.5: return false
			spawn_check(Vector2(-1200, 900), "Spieler vor einer Sitzreihe")
			spawn_check(Vector2(0, -900), "Spieler vor der Tafel")
			return finish()
	return false

# ---------------------------------------------------------------- Spawn-Stresstest

var watch_minions := false
var body_checks := 0
var body_bad := 0
var body_examples := []

func body_radius(n: Node) -> float:
	for c in n.get_children():
		if c is CollisionShape2D and c.shape is CircleShape2D: return c.shape.radius
	return 25.0

# Unabhängige Prüfung über die Physik: berührt der Körper ein Hindernis, eine Wand, eine Sperrzone?
func body_problem(pos: Vector2, r: float) -> String:
	var arena = get_first_node_in_group("arena")
	if not arena.call("IsInside", pos, r): return "an/hinter der Wand"
	for z in get_nodes_in_group("no_spawn"):
		var rect: Rect2 = z.get("GlobalRect")
		if rect.grow(r).has_point(pos): return "in Sperrzone"
	# 1. geometrisch über die Kollisionsformen (gilt auch im Frame, in dem eine Arena geladen wurde)
	for o in get_nodes_in_group("obstacles"):
		for c in o.get_children():
			if not (c is CollisionShape2D) or c.disabled or c.shape == null: continue
			if c.shape is RectangleShape2D:
				var half: Vector2 = c.shape.size / 2
				var closest := pos.clamp(c.global_position - half, c.global_position + half)
				if closest.distance_to(pos) < r - 0.5: return "in Hindernis %s" % o.name
			elif c.shape is CircleShape2D:
				if c.global_position.distance_to(pos) < c.shape.radius + r - 0.5: return "in Hindernis %s" % o.name
	# 2. zusätzlich über die Physik
	var q := PhysicsShapeQueryParameters2D.new()
	var shape := CircleShape2D.new(); shape.radius = r - 0.5
	q.shape = shape
	q.transform = Transform2D(0, pos)
	for h in root.get_world_2d().direct_space_state.intersect_shape(q, 8):
		if h["collider"].is_in_group("obstacles"): return "in Hindernis %s" % h["collider"].name
	return ""

func check_body_later(n: Node, label: String):
	if not is_instance_valid(n) or not n.is_inside_tree(): return
	body_checks += 1
	var p := body_problem(n.global_position, body_radius(n))
	if p != "":
		body_bad += 1
		if body_examples.size() < 3: body_examples.append("%s bei %s: %s" % [label, n.global_position.round(), p])

func spawn_test() -> bool:
	match step:
		0:
			if t < 0.6: return false
			var arena = get_first_node_in_group("arena")
			var bounds: Rect2 = arena.get("Bounds")
			var c0 := bounds.get_center()
			var hx := bounds.size.x / 2 - 90
			var hy := bounds.size.y / 2 - 90
			var spots := [c0, c0 + Vector2(-hx, -hy), c0 + Vector2(hx, -hy), c0 + Vector2(-hx, hy), c0 + Vector2(hx, hy),
				c0 + Vector2(-hx, 0), c0 + Vector2(hx, 0), c0 + Vector2(0, -hy), c0 + Vector2(0, hy)]
			if week == 1: spots.append(Vector2(-1850, 250)) # im Seminarraum
			var tests := [["Standard-Gegner", "res://scenes/enemies/enemy.tscn", 40],
				["Hausaufgaben-Stapel", "res://scenes/enemies/homework_stack.tscn", 15]]
			match week:
				5: tests.append(["Zwischenprüfung Mathe", "res://scenes/enemies/midterm_exam.tscn", 10])
				9, 10: tests.append(["Zwischenprüfung Programmieren", "res://scenes/enemies/midterm_programming.tscn", 10])
				12: tests.append(["Der Professor", "res://scenes/enemies/professor.tscn", 10])
			var spawner = main.get_node("EnemySpawner")
			for test in tests:
				var scene = load(test[1])
				var total := 0
				var bad := 0
				var ex := []
				for sp in spots:
					player.global_position = sp
					for i in test[2]:
						var e = spawner.call("SpawnScene", scene)
						total += 1
						var p := body_problem(e.global_position, body_radius(e))
						if p != "":
							bad += 1
							if ex.size() < 3: ex.append("Spieler %s -> %s: %s" % [sp.round(), e.global_position.round(), p])
						e.queue_free()
				check(bad == 0, "%s: %d Spawns, Körper überlappt Hindernis/Wand/Sperrzone: %d %s" % [test[0], total, bad, ", ".join(ex)])
			# Boss-Helfer: Boss direkt neben ein Hindernis stellen und schnell beschwören lassen
			player.global_position = c0
			var target: Node2D = null
			for o in get_nodes_in_group("obstacles"):
				if target == null or o.global_position.distance_to(c0) < target.global_position.distance_to(c0): target = o
			var boss = load("res://scenes/enemies/midterm_programming.tscn").instantiate()
			boss.set("SummonInterval", 0.3)
			boss.set("MinionsPerSummon", 6)
			boss.set("MaxMinionsAlive", 60)
			boss.set("MinionTotal", 0) # Stresstest: Gesamtdeckel aus
			boss.set("DashInterval", 0.0)
			boss.set("Speed", 0.0)
			main.add_child(boss)
			boss.global_position = target.global_position + Vector2(0, 130) if target else c0
			spawned.append(boss)
			watch_minions = true
			step = 1
		1:
			if t < 4.0: return false
			watch_minions = false
			check(body_checks >= 30 and body_bad == 0, "Boss-Helfer neben Hindernis: %d geprüft, im Hindernis/Wand/Sperrzone: %d %s" % [body_checks, body_bad, ", ".join(body_examples)])
			return finish()
	return false

# ---------------------------------------------------------------- Ortswechsel

var moved_boss: Node

func location_change_test() -> bool:
	match step:
		0:
			if t < 0.5: return false
			# Boss in der Bibliothek genau dorthin stellen, wo in der Mensa ein Tisch steht (900, 700)
			moved_boss = load("res://scenes/enemies/midterm_exam.tscn").instantiate()
			moved_boss.set("Speed", 0.0)
			moved_boss.set("MinionScene", null)
			main.add_child(moved_boss)
			moved_boss.global_position = Vector2(900, 700)
			main.get_node("WaveManager").connect("LocationChanged", func(i, n):
				check_body_later.call_deferred(moved_boss, "Boss nach Ortswechsel")
				check_body_later.call_deferred(player, "Spieler nach Ortswechsel"))
			step = 1
		1:
			if t < 3.5: return false
			var loc = main.get_node("WaveManager").get("LocationNames")[main.get_node("WaveManager").get("CurrentLocation")]
			check(loc == "Mensa", "Ortswechsel Bibliothek -> Mensa erfolgt (%s)" % loc)
			check(body_checks == 2 and body_bad == 0, "Boss und Spieler nach dem Ortswechsel frei (%d geprüft, %d Probleme) %s" % [body_checks, body_bad, ", ".join(body_examples)])
			return finish()
	return false

# ---------------------------------------------------------------- Schwierigkeitskurve

var curve_rows := []
var curve_exam = null

func spawner_snapshot(wk: int) -> Dictionary:
	var sp = main.get_node("EnemySpawner")
	var names := {}
	for sc in sp.get("EnemyScenes"):
		var n: String = sc.resource_path.get_file().get_basename()
		names[n] = names.get(n, 0) + 1
	return {"woche": wk, "intervall": sp.get("SpawnInterval"), "gruppe": sp.get("EnemiesPerSpawn"),
		"max": sp.get("MaxEnemies"), "leben": sp.get("HealthMultiplier"), "mix": names}

func expected_mix(balance, wk: int) -> Dictionary:
	var names := {}
	for e in balance.get("Enemies"):
		var from: int = e.get("FromWeek")
		var until: int = e.get("UntilWeek")
		if wk >= from and (until <= 0 or wk <= until):
			var n: String = e.get("Scene").resource_path.get_file().get_basename()
			names[n] = names.get(n, 0) + int(e.get("Weight"))
	return names

func curve_test() -> bool:
	for b in get_nodes_in_group("bosses"): b.call("TakeDamage", 100000000) # Bosswochen nicht aufhalten
	if curve_exam == null and t < 30.0: return false
	var balance = load("res://data/Enemies/semester_balance.tres")
	var weeks = balance.get("Weeks")
	check(curve_rows.size() == 14, "Alle 14 Wochen durchlaufen (%d)" % curve_rows.size())
	var bad := []
	var prev = null
	for r in curve_rows:
		var w = weeks[r["woche"] - 1]
		if not is_equal_approx(r["intervall"], w.get("SpawnInterval")) or r["gruppe"] != w.get("EnemiesPerSpawn") \
			or r["max"] != w.get("MaxEnemies") or not is_equal_approx(r["leben"], w.get("HealthMultiplier")):
			bad.append("Woche %d Werte" % r["woche"])
		if r["mix"] != expected_mix(balance, r["woche"]):
			bad.append("Woche %d Mix %s" % [r["woche"], r["mix"]])
		if MIDTERM_WEEKS.has(r["woche"]): # Bosswochen: bewusst weniger Gegner, Boss ist der Hauptgegner
			continue
		if prev != null:
			var rate_prev: float = prev["gruppe"] / prev["intervall"]
			var rate: float = r["gruppe"] / r["intervall"]
			if r["max"] < prev["max"] or r["leben"] <= prev["leben"] or rate < rate_prev - 0.001:
				bad.append("Woche %d wird leichter als Woche %d" % [r["woche"], prev["woche"]])
		prev = r
	check(bad.is_empty(), "Spawner-Werte jeder Woche stimmen mit den Daten überein und steigen an %s" % str(bad))
	var counts := []
	for w in weeks: counts.append(int(w.get("EnemyCount")))
	var rising := true
	var last := 0
	for i in counts.size():
		if counts[i] <= 0: rising = false
		if MIDTERM_WEEKS.has(i + 1):
			if counts[i] >= last: rising = false # Bosswoche: weniger als die Woche davor
			continue
		if counts[i] < last: rising = false
		last = counts[i]
	check(rising, "Gegnerzahl pro Woche steigt, Bosswochen 5 und 10 bewusst darunter (%s)" % str(counts))
	var ex = balance.get("ExamPhase")
	check(curve_exam != null and is_equal_approx(curve_exam["intervall"], ex.get("SpawnInterval")) and curve_exam["gruppe"] == ex.get("EnemiesPerSpawn") \
		and curve_exam["max"] == ex.get("MaxEnemies"), "Prüfungsphase nutzt ihre eigenen Werte %s" % str(curve_exam))
	for r in [curve_rows[0], curve_rows[6], curve_rows[13]]:
		print("[KURVE] ", r)
	return finish()

func group_test() -> bool:
	match step:
		0:
			if t < 2.0: return false # erster Spawn nach 1,5 s
			check(count("enemies") == 3, "Woche 12: ein Spawn bringt eine Gruppe von 3 Gegnern (%d)" % count("enemies"))
			main.get_node("EnemySpawner").set("MaxEnemies", 4)
			step = 1
		1:
			if t < 3.0: return false # zweiter Spawn nach weiteren 1,2 s
			check(count("enemies") == 4, "Gruppe wird an der Obergrenze gekürzt (4 statt 6: %d)" % count("enemies"))
			return finish()
	return false

# ---------------------------------------------------------------- Wochenende durch Besiegen

var last_remaining := [-1, -1]
var cleared := []
var started := []
var relocated := 0

func week_enemies() -> Array:
	var out := []
	for e in get_nodes_in_group("enemies"):
		if not e.is_in_group("bosses"): out.append(e)
	return out

func timed_out(limit: float, what: String) -> bool:
	if t < limit: return false
	check(false, "Zeitüberschreitung: %s" % what)
	return finish()

func week_end_test() -> bool:
	var wm = main.get_node("WaveManager")
	var sp = main.get_node("EnemySpawner")
	var test_case: String = OS.get_cmdline_user_args()[1]
	match test_case:
		"kills":
			match step:
				0:
					if not sp.get("QuotaReached"): return timed_out(20.0, "Gegner der Woche gespawnt")
					check(last_remaining == [5, 5] and cleared.is_empty(), "Alle 5 Gegner der Woche da, Woche läuft noch (%s)" % str(last_remaining))
					var es := week_enemies()
					for i in range(es.size() - 1): es[i].call("TakeDamage", 100000)
					probe = es[es.size() - 1]
					step = 1; probe_hp = int(t * 10)
				1:
					if t * 10 < probe_hp + 3: return false
					check(last_remaining == [1, 5] and cleared.is_empty(), "Nach 4 Kills: noch 1 von 5, Woche nicht geschafft (%s)" % str(last_remaining))
					probe.queue_free() # verschwindet ohne Died (wie ein entkommener Trittbrettfahrer)
					step = 2; probe_hp = int(t * 10)
				2:
					if t * 10 < probe_hp + 3: return false
					check(cleared == [1] and last_remaining == [0, 5], "Letzter Gegner weg: Woche 1 geschafft (%s, %s)" % [str(cleared), str(last_remaining)])
					check(not started.has(2), "Pause nach der Woche (Woche 2 noch nicht gestartet)")
					step = 3; probe_hp = int(t * 10)
				3:
					if t * 10 < probe_hp + 35: return false
					check(started.has(2) and wm.get("WeekTotal") == 6 and last_remaining == [6, 6], "Nach 3 s Pause beginnt Woche 2 mit 6 Gegnern (%s)" % str(last_remaining))
					return finish()
		"trittbrett":
			match step:
				0:
					if t < 0.2: return false
					sp.set("EnemyScenes", [load("res://scenes/enemies/free_rider.tscn")])
					step = 1
				1:
					for e in week_enemies(): e.set("FleeDuration", 1.5)
					if cleared.is_empty() and t < 30.0: return false
					check(cleared == [1], "Woche geschafft, nachdem die Trittbrettfahrer entkommen sind (%s)" % str(cleared))
					return finish()
		"boss":
			match step:
				0:
					if not sp.get("QuotaReached") or week_enemies().size() < 3: return timed_out(20.0, "Gegner der Woche gespawnt")
					for e in week_enemies(): e.call("TakeDamage", 100000)
					step = 1; probe_hp = int(t * 10)
				1:
					if t * 10 < probe_hp + 5: return false
					# Abgespaltene Deadlines (Stapel teilt sich, Abschnitt 47) zählen zur Woche: auch sie besiegen
					if not week_enemies().is_empty():
						for e in week_enemies(): e.call("TakeDamage", 100000)
						probe_hp = int(t * 10)
						return false
					check(last_remaining[0] == 0 and last_remaining[1] >= 3 and (last_remaining[1] - 3) % 2 == 0 and cleared.is_empty() and get_nodes_in_group("bosses").size() == 1,
						"Bosswoche: alle Gegner besiegt (%s, je Teilung +2), aber Boss lebt, Woche läuft weiter" % str(last_remaining))
					get_nodes_in_group("bosses")[0].call("TakeDamage", 100000000)
					step = 2; probe_hp = int(t * 10)
				2:
					if t * 10 < probe_hp + 5: return false
					check(cleared == [5], "Boss besiegt: Woche 5 geschafft (%s)" % str(cleared))
					return finish()
		"nachzuegler":
			match step:
				0:
					if not sp.get("QuotaReached") or week_enemies().size() < 4: return timed_out(20.0, "Gegner der Woche gespawnt")
					player.global_position = Vector2.ZERO
					var corners := [Vector2(-1850, -550), Vector2(1850, -550), Vector2(-1850, 550), Vector2(1850, 550), Vector2(1700, 0), Vector2(-1700, 0)]
					var i := 0
					for e in week_enemies():
						e.set("Speed", 0.0) # festgefahren
						e.global_position = corners[i % corners.size()]
						i += 1
					step = 1; probe_hp = int(t * 10)
				1:
					if t * 10 < probe_hp + 30: return false
					var far := 0
					var bad := 0
					for e in week_enemies():
						if e.global_position.distance_to(player.global_position) > 760: far += 1
						if body_problem(e.global_position, body_radius(e)) != "": bad += 1
					check(relocated >= 4 and far == 0, "Festsitzende Nachzügler zum Spieler geholt (%d verschoben, %d noch weit weg)" % [relocated, far])
					check(bad == 0, "Geholte Nachzügler stehen frei (%d in Hindernissen)" % bad)
					return finish()
		"notbremse":
			if t < 7.5: return false
			check(cleared == [3] and last_remaining == [0, 5] and sp.get("QuotaReached"), "Notbremse: Woche 3 nach 6 s beendet, obwohl Gegner leben (%s, %s, %d leben)" % [str(cleared), str(last_remaining), week_enemies().size()])
			return finish()
	return false

# ---------------------------------------------------------------- Kisten und Item-Punkte

const ITEM_EXPECT = {"gaenge": [1, 0], "campus": [2, 4], "bibliothek": [1, 3], "mensa": [1, 3], "hoersaal": [1, 2]}
var chests := []
var points := []
var loot := []

func items_test() -> bool:
	var ort: String = OS.get_cmdline_user_args()[1]
	match step:
		0:
			if t < 0.6: return false
			chests = get_nodes_in_group("chests")
			points = get_nodes_in_group("item_spawn_points")
			check(chests.size() == ITEM_EXPECT[ort][0] and points.size() == ITEM_EXPECT[ort][1],
				"%s: %d Kisten, %d Item-Punkte (erwartet %s)" % [ort, chests.size(), points.size(), str(ITEM_EXPECT[ort])])
			var bad := []
			for n in chests + points:
				var p := body_problem(n.global_position, 40.0)
				if p != "" and p != "in Sperrzone": bad.append("%s %s" % [n.name, p]) # Sperrzonen gelten nur für Gegner
			check(bad.is_empty(), "Kisten und Item-Punkte stehen frei von Hindernissen und Wänden (Radius 40) %s" % str(bad))
			for pt in points: loot.append(pt.call("SpawnNow"))
			step = 1
		1:
			if t < 1.2: return false
			if points.is_empty():
				step = 3
				return false
			var bad := 0
			for l in loot:
				if not is_instance_valid(l) or body_problem(l.global_position, 20.0) != "": bad += 1
			check(bad == 0, "Jeder Item-Punkt erzeugt Loot an einer freien Stelle (%d von %d nicht ok)" % [bad, loot.size()])
			check(points[0].call("SpawnNow") == loot[0], "Kein zweites Loot, solange das erste liegt")
			player.global_position = loot[0].global_position
			step = 2
		2:
			if t < 1.8: return false
			check(triggers.get("pickup", 0) >= 1 and points[0].get("Current") == null, "Loot wird eingesammelt, Punkt ist wieder frei")
			step = 3
		3:
			if t < 2.0: return false
			player.global_position = chests[0].global_position
			step = 4
		4:
			if t < 2.8: return false
			check(chests[0].get("IsOpen") == true, "Kiste öffnet bei Berührung")
			player.global_position = Vector2.ZERO
			main.get_node("WaveManager").emit_signal("WeekChanged", LOCATION_WEEKS[ort] + 1)
			step = 5
		5:
			if t < 3.2: return false
			check(chests[0].get("IsOpen") == false and triggers.get("kiste_voll", 0) == 1, "Neue Woche: Kiste ist wieder voll")
			return finish()
	return false

# ---------------------------------------------------------------- Fläche: Flood-Fill und freie Bereiche

const CENTER_FREE = {"gaenge": 400.0, "campus": 450.0, "bibliothek": 450.0, "mensa": 500.0, "hoersaal": 750.0}

func is_door_body(c: Object) -> bool:
	var p = c.get_parent() if c is Node else null
	return p != null and p.get_script() != null and p.get_script().resource_path.ends_with("AutoDoor.cs")

func blocked(pos: Vector2, r: float, obstacles_only: bool) -> Array:
	var q := PhysicsShapeQueryParameters2D.new()
	var shape := CircleShape2D.new(); shape.radius = r
	q.shape = shape
	q.transform = Transform2D(0, pos)
	var out := []
	for h in root.get_world_2d().direct_space_state.intersect_shape(q, 8):
		var c = h["collider"]
		if not (c is StaticBody2D) or is_door_body(c): continue
		if obstacles_only and not c.is_in_group("obstacles"): continue
		out.append(c)
	return out

func area_test() -> bool:
	if t < 0.6: return false
	var ort: String = OS.get_cmdline_user_args()[1]
	var arena = get_first_node_in_group("arena")
	var bounds: Rect2 = arena.get("Bounds")
	var center := bounds.get_center()

	# 1. Hindernisse in der Arena (Seminarraum-Wände liegen absichtlich auf der Arenawand)
	var outside := []
	var ring := 0
	var total := 0
	for o in get_nodes_in_group("obstacles"):
		if o.name == "Walls": continue
		total += 1
		for c in o.get_children():
			if not (c is CollisionShape2D) or c.shape == null: continue
			var half: Vector2 = c.shape.size / 2 if c.shape is RectangleShape2D else Vector2.ONE * c.shape.radius
			if not bounds.grow(0.5).encloses(Rect2(c.global_position - half, half * 2)): outside.append(o.name)
		var d: float = o.global_position.distance_to(center)
		var wall_dist: float = min(min(o.global_position.x - bounds.position.x, bounds.end.x - o.global_position.x), min(o.global_position.y - bounds.position.y, bounds.end.y - o.global_position.y))
		if d > CENTER_FREE[ort] and wall_dist > 250: ring += 1
	check(outside.is_empty(), "%s: alle %d Hindernisse liegen in der Arena %s" % [ort, total, str(outside)])
	print("[FLAECHE] %s: %d von %d Hindernissen im Mittelring (nicht in der Mitte, > 250 px vom Rand)" % [ort, ring, total])

	# 2. freie Bereiche
	check(blocked(center, CENTER_FREE[ort], true).is_empty(), "Mitte frei (Radius %.0f)" % CENTER_FREE[ort])
	var bad := []
	for lane in get_nodes_in_group("bike_lanes"):
		var len: float = lane.get("Length"); var w: float = lane.get("Width") + 40.0
		var vertical: bool = abs(sin(lane.rotation)) > 0.5
		var step := 60.0
		var n := int(len / step)
		for i in n:
			var off := -len / 2 + (i + 0.5) * step
			var p: Vector2 = lane.global_position + (Vector2(0, off) if vertical else Vector2(off, 0))
			if bounds.has_point(p) and not blocked(p, w / 2, true).is_empty():
				bad.append("Radweg %s bei %s" % [lane.name, p.round()]); break
	for z in get_nodes_in_group("slow_zones"):
		if z.get_script().resource_path.ends_with("Sprinkler.cs"):
			for c in blocked(z.global_position, z.get("Radius"), true):
				if c.get_parent() != z: bad.append("Sprenger %s: %s" % [z.name, c.name])
	for n in get_nodes_in_group("chests") + get_nodes_in_group("item_spawn_points"):
		var hits := blocked(n.global_position, 80.0, true)
		if not hits.is_empty(): bad.append("%s: %s" % [n.name, hits[0].name])
	check(bad.is_empty(), "Radwege, Sprenger, Kisten und Item-Punkte frei %s" % str(bad))

	# 3. Flood-Fill mit Spielerradius ab der Mitte
	var cell := 40.0
	var cols := int(bounds.size.x / cell)
	var rows := int(bounds.size.y / cell)
	var free := {}
	for x in cols:
		for y in rows:
			var p := bounds.position + Vector2(x + 0.5, y + 0.5) * cell
			if blocked(p, 28.0, false).is_empty(): free[Vector2i(x, y)] = true
	var start := Vector2i(cols / 2, rows / 2)
	var seen := {start: true}
	var queue := [start]
	while not queue.is_empty():
		var c: Vector2i = queue.pop_back()
		for d in [Vector2i(1, 0), Vector2i(-1, 0), Vector2i(0, 1), Vector2i(0, -1)]:
			if free.has(c + d) and not seen.has(c + d):
				seen[c + d] = true
				queue.append(c + d)
	var dead := 0
	var dead_ex := []
	for k in seen.keys():
		var nb := 0
		for d in [Vector2i(1, 0), Vector2i(-1, 0), Vector2i(0, 1), Vector2i(0, -1)]:
			if free.has(k + d): nb += 1
		if nb <= 1:
			dead += 1
			if dead_ex.size() < 3: dead_ex.append(str((bounds.position + (Vector2(k) + Vector2(0.5, 0.5)) * cell).round()))
	var pct := 100.0 * free.size() / (cols * rows)
	print("[FLAECHE] %s: begehbar %.0f %% (%d Felder), erreichbar %d" % [ort, pct, free.size(), seen.size()])
	check(free.size() == seen.size(), "Keine abgeschlossenen Flächen (%d unerreichbar)" % (free.size() - seen.size()))
	check(dead == 0, "Keine engen Sackgassen (%d Felder mit nur einem Ausgang) %s" % [dead, ", ".join(dead_ex)])
	check(pct >= 75.0, "Genug Platz zum Ausweichen (%.0f %% begehbar, mindestens 75 %%)" % pct)
	return finish()

# ---------------------------------------------------------------- Hängenbleiben hinter Hindernissen

# Szenario: [Woche, Hindernis-Name, Richtung Gegner -> Spieler, Formation, Abstand]
# "spread" = 6 Gegner (4 normal, 2 Stapel) quer verteilt, "queue" = 4 normale Gegner hintereinander an der Wand
const STUCK_CASES = {
	"pavillon": [3, "Pavillon1", Vector2.LEFT, "spread", 350.0],
	"baumgruppe": [3, "Baum1", Vector2.UP, "spread", 350.0],
	"hecke": [3, "Hecke1", Vector2.DOWN, "spread", 350.0],
	"regalreihe": [6, "RegalReihe3", Vector2.RIGHT, "spread", 350.0],
	"saeule": [12, "Saeule2", Vector2.UP, "spread", 350.0],
	"tisch": [9, "Salatbar", Vector2.UP, "spread", 350.0],
	# alte Hindernisse
	"tisch_alt": [9, "Tisch1", Vector2.DOWN, "spread", 350.0],
	"muelleimer": [1, "Muelleimer1", Vector2.RIGHT, "spread", 350.0],
	"spinde": [1, "Spinde2", Vector2.RIGHT, "queue", 300.0],
	"sitzreihe": [12, "SitzreiheOben1", Vector2.RIGHT, "queue", 170.0],
	"regal_wand": [6, "RegalOben1", Vector2.RIGHT, "queue", 250.0],
}
var stuck_min := {}
var stuck_dir := {}
var stuck_flips := {}
var stuck_sample := 0.0
var stuck_pressed := {}   # wie lange ein Gegner am Hindernis steht, ohne voranzukommen
var stuck_worst := {}
var stuck_lastpos := {}

func half_along(o: Node, d: Vector2) -> float:
	for c in o.get_children():
		if c is CollisionShape2D and c.shape != null:
			if c.shape is CircleShape2D: return c.shape.radius
			return abs(d.x) * c.shape.size.x / 2 + abs(d.y) * c.shape.size.y / 2
	return 32.0

func stuck_test() -> bool:
	var case_name: String = OS.get_cmdline_user_args()[1]
	var cfg = STUCK_CASES[case_name]
	match step:
		0:
			if t < 0.6: return false
			var arena = get_first_node_in_group("arena")
			var o: Node2D = arena.get_node(cfg[1])
			var d: Vector2 = cfg[2]
			var h := half_along(o, d)
			player.global_position = o.global_position + d * (h + 70.0)
			var across := Vector2(-d.y, d.x)
			var start: Vector2 = o.global_position - d * (h + cfg[4])
			if cfg[3] == "spread":
				var i := 0
				for off in [-150, -90, -30, 30, 90, 150]:
					var path := "res://scenes/enemies/homework_stack.tscn" if i >= 4 else "res://scenes/enemies/enemy.tscn"
					stuck_min[spawn_enemy(path, start + across * off)] = 99999.0
					i += 1
			else: # an der Wand hintereinander
				for k in 4:
					stuck_min[spawn_enemy("res://scenes/enemies/enemy.tscn", start - d * k * 55.0)] = 99999.0
			var crowd := OS.get_cmdline_user_args().size() > 2 and OS.get_cmdline_user_args()[2] == "gedraenge"
			for e in stuck_min.keys():
				stuck_dir[e] = Vector2.ZERO
				stuck_flips[e] = 0
				stuck_pressed[e] = 0.0
				stuck_worst[e] = 0.0
				stuck_lastpos[e] = e.global_position
				if not crowd:
					e.collision_layer = 2 # isoliert: Test-Gegner stoßen nicht aneinander, nur ans Hindernis
					e.collision_mask = 1
			step = 1
		1:
			var sample := t - stuck_sample >= 0.1
			if sample: stuck_sample = t
			for e in stuck_min.keys():
				if not is_instance_valid(e): continue
				var dist: float = e.global_position.distance_to(player.global_position)
				stuck_min[e] = min(stuck_min[e], dist)
				# Hängen: berührt ein Hindernis und kommt kaum voran (< 10 px pro 0,1 s), solange er noch nicht da ist
				if sample:
					var touching_obstacle := false
					for i in e.get_slide_collision_count():
						var col = e.get_slide_collision(i).get_collider()
						if col is Node and col.is_in_group("obstacles"): touching_obstacle = true
					if touching_obstacle and dist > 250.0 and e.global_position.distance_to(stuck_lastpos[e]) < 10.0:
						stuck_pressed[e] += 0.1
						stuck_worst[e] = max(stuck_worst[e], stuck_pressed[e])
					else:
						stuck_pressed[e] = 0.0
					stuck_lastpos[e] = e.global_position
				# Zappeln: abrupte Umkehr der Laufrichtung, solange der Gegner noch unterwegs ist
				if sample and dist > 250.0 and e.velocity.length() > 10.0:
					var v: Vector2 = e.velocity.normalized()
					if stuck_dir[e] != Vector2.ZERO and v.dot(stuck_dir[e]) < -0.5: stuck_flips[e] += 1
					stuck_dir[e] = v
			if t < 20.6: return false
			var ok := 0
			var stuck := []
			var max_flips := 0
			var o2: Node2D = get_first_node_in_group("arena").get_node(cfg[1])
			var crowd := OS.get_cmdline_user_args().size() > 2 and OS.get_cmdline_user_args()[2] == "gedraenge"
			for e in stuck_min.keys():
				max_flips = max(max_flips, stuck_flips[e])
				var arrived: bool = stuck_min[e] <= 130.0
				if crowd:
					# im Gedränge: nicht mehr am Hindernis kleben (vorbei oder nicht in Berührung)
					var past: bool = (e.global_position - o2.global_position).dot(cfg[2]) > 0.0
					var touching: bool = not path_clear_gd(e.global_position, e.global_position, body_radius(e) + 3.0) or body_problem(e.global_position, body_radius(e) + 3.0).begins_with("in Hindernis")
					arrived = arrived or past or not touching
				if arrived: ok += 1
				else:
					var cols := []
					for i in e.get_slide_collision_count(): cols.append(str(e.get_slide_collision(i).get_collider().name))
					stuck.append("%s bei %s (%.0f px, v=%s, Umweg=%s, Kontakt=%s)" % [e.name, e.global_position.round(), stuck_min[e], e.velocity.round(), e.get("HasDetour"), str(cols)])
			var label := "im Gedränge: kein Gegner klebt am Hindernis" if crowd else "isoliert: Gegner erreichen den Spieler in 20 s"
			check(stuck.is_empty(), "%s %s: %d von %d %s" % [case_name, label, ok, stuck_min.size(), str(stuck)])
			check(max_flips <= 2, "%s: kein Zappeln (höchstens %d Richtungsumkehrungen pro Gegner)" % [case_name, max_flips])
			var worst := 0.0
			for e in stuck_worst.keys(): worst = max(worst, stuck_worst[e])
			if not crowd:
				check(worst <= 1.0, "%s: kein Gegner steht länger als 1 s fest am Hindernis (längstes: %.1f s)" % [case_name, worst])
			return finish()
	return false

# gerader Weg mit Körperbreite frei von Hindernissen? (geometrisch, unabhängig vom Spielcode)
func path_clear_gd(from: Vector2, to: Vector2, r: float) -> bool:
	var length := from.distance_to(to)
	var d := r
	while d < length:
		var p := from.lerp(to, d / length)
		for o in get_nodes_in_group("obstacles"):
			for c in o.get_children():
				if not (c is CollisionShape2D) or c.disabled or c.shape == null: continue
				if c.shape is RectangleShape2D:
					var half: Vector2 = c.shape.size / 2
					if p.clamp(c.global_position - half, c.global_position + half).distance_to(p) < r - 1.0: return false
				elif c.shape is CircleShape2D and c.global_position.distance_to(p) < c.shape.radius + r - 1.0:
					return false
		d += r
	return true

# ---------------------------------------------------------------- Ruhezone im Takt

var qz_events := []
var qz: Node2D

func probe_speed() -> float:
	# frischer Gegner mitten in der Zone, Tempo nach ein paar Physikschritten
	return probe.velocity.length() if is_instance_valid(probe) else -1.0

func new_probe():
	if is_instance_valid(probe): probe.queue_free()
	probe = spawn_enemy("res://scenes/enemies/enemy.tscn", qz.global_position)

func quiet_zone_test() -> bool:
	match step:
		0:
			if t < 0.6: return false
			qz = get_nodes_in_group("slow_zones")[0]
			player.global_position = Vector2(900, 900) # weit weg von der Zone
			check(qz.get("EffectActive") == false, "Ruhezone startet aus")
			new_probe()
			step = 1
		1:
			if t < 0.9: return false
			check(near(probe_speed(), 120.0), "Zone aus: Gegner normal schnell (%.0f)" % probe_speed())
			step = 2
		2:
			if t < 2.5: return false
			new_probe()
			step = 3
		3:
			if t < 2.8: return false
			var warned_before: bool = qz_events.size() >= 2 and qz_events[0][0] == "warnung_an" and qz_events[1][0] == "an"
			check(warned_before and qz.get("EffectActive") == true, "Ankündigung (Blinken), dann an %s" % str(qz_events))
			check(near(probe_speed(), 60.0), "Zone an: Gegner halb so schnell (%.0f)" % probe_speed())
			step = 4
		4:
			if t < 8.7: return false # 6 s an, dann aus
			new_probe()
			step = 5
		5:
			if t < 9.0: return false
			var names := []
			for e in qz_events: names.append(e[0])
			check(names.slice(0, 4) == ["warnung_an", "an", "warnung_aus", "aus"] and qz.get("EffectActive") == false, "Nach 6 s angekündigt aus %s" % str(qz_events))
			check(near(probe_speed(), 120.0), "Wieder aus: Gegner normal schnell (%.0f)" % probe_speed())
			step = 6
		6:
			if t < 11.3: return false # nächste aktive Phase ab ca. 10,7 s
			check(qz.get("EffectActive") == true, "Zone wieder an")
			player.global_position = qz.global_position # Spieler versteckt sich in der Zone
			step = 7
		7:
			if t < 13.6: return false # 1,5 s Aufenthalt + 0,5 s Ankündigung, statt 6 s
			var offs := []
			for e in qz_events: if e[0] == "aus": offs.append(e[1])
			check(qz.get("EffectActive") == false and offs.size() == 2 and offs[1] < 14.0, "Spieler versteckt sich: Zone endet vorzeitig nach 1,5 s Aufenthalt %s" % str(qz_events))
			return finish()
	return false

# ---------------------------------------------------------------- Loot-Spender

const DISPENSER_EXPECT = {"gaenge": [1, "fundkiste_auf"], "campus": [2, "paket_auf"], "bibliothek": [2, "buch_faellt"],
	"mensa": [2, "tablett"], "hoersaal": [2, "fundkiste_auf"]}
var dispensers := []
var dispenser_triggers := {}
var loot_kinds := []
var loot_last_t := 0.0   # letztes Loot erschienen (fliegt dann noch etwa 0,5 s bis zur Landestelle)

func dispenser_test() -> bool:
	if t < 6.0: return false
	var ort: String = OS.get_cmdline_user_args()[1]
	# Mensa: Leben kommt mit 60 %. Bei nur 4 Würfen fehlt es in 2,6 % der Läufe ganz (Zufall), deshalb mindestens 10 Teile
	if ort == "mensa" and loot_kinds.size() < 10 and t < 25.0: return false
	if t < loot_last_t + 1.0: return false # letztes Loot noch im Flug: erst nach der Landung prüfen
	var exp = DISPENSER_EXPECT[ort]
	check(dispensers.size() == exp[0], "%s: %d Loot-Spender (erwartet %d)" % [ort, dispensers.size(), exp[0]])
	var min_open := 999
	for d in dispensers: min_open = min(min_open, int(d.get("OpenCount")))
	check(min_open >= 2, "Jeder Spender springt mehrfach auf (mindestens %d×)" % min_open)
	check(dispenser_triggers.get(exp[1], 0) >= 2, "Trigger \"%s\" für Sound (%s)" % [exp[1], str(dispenser_triggers)])
	var bad := 0
	var lying := 0
	for l in loot:
		if not is_instance_valid(l): continue
		lying += 1
		var pr := body_problem(l.global_position, 20.0)
		if pr != "" and pr != "in Sperrzone": bad += 1
	check(lying > 0 and bad == 0, "Loot liegt frei (%d liegen, %d in Hindernis/Wand)" % [lying, bad])
	var heal := loot_kinds.count(1)
	if ort == "bibliothek" or ort == "hoersaal":
		check(heal == 0, "Gewichte: kein Leben aus Bücherwagen/Fundkiste (%s)" % str(loot_kinds))
	if ort == "mensa":
		check(heal >= 1, "Gewichte: Tablettwagen gibt Leben (%d von %d)" % [heal, loot_kinds.size()])
	return finish()

# ---------------------------------------------------------------- Boss am Ort des vorherigen, Marker

var marks := []
var spawn_positions := []   # Boss-Position genau beim Erscheinen

func boss_place_test() -> bool:
	var fall: String = OS.get_cmdline_user_args()[1]
	var bosses := get_nodes_in_group("bosses")
	if fall == "zwischenpruefung":
		match step:
			0:
				if bosses.is_empty(): return timed_out(10.0, "Zwischenprüfung erscheint")
				var b: Node2D = bosses[0]
				check(marks.size() == 1 and marks[0][0] == "Zwischenprüfung Mathe", "Marker vor der Zwischenprüfung %s" % str(marks))
				check(marks.size() == 1 and b.global_position.distance_to(marks[0][1]) <= 15.0, "Zwischenprüfung erscheint am Marker (%s / %s)" % [b.global_position.round(), str(marks)])
				check(marks.size() == 1 and near(marks[0][2], 1.5, 0.01), "Marker steht so lange wie die Warnung (%.1f s)" % (marks[0][2] if marks.size() > 0 else -1.0))
				return finish()
		return false
	match step:
		0:
			# Marker steht, Boss noch nicht da
			if marks.is_empty(): return timed_out(10.0, "Marker für den Professor")
			var ms := get_nodes_in_group("spawn_markers")
			check(ms.size() == 1 and marks[0][0] == "Der Professor", "Marker vor dem Professor %s" % str(marks))
			if ms.size() == 1:
				var m: Vector2 = ms[0].global_position
				check(body_problem(m, ms[0].get("Radius")) == "", "Marker-Stelle frei (Radius %.0f)" % ms[0].get("Radius"))
				check(m.distance_to(player.global_position) >= 349.0, "Marker mit Abstand zum Spieler (%.0f px)" % m.distance_to(player.global_position))
				if fall == "marker_betreten":
					player.global_position = m # Spieler stellt sich auf den Marker
			step = 1
		1:
			if spawn_positions.is_empty(): return timed_out(12.0, "Professor erscheint")
			var p: Vector2 = spawn_positions[0]
			if fall == "marker_betreten":
				check(p.distance_to(player.global_position) >= 349.0 and p.distance_to(marks[0][1]) > 1.0,
					"Spieler auf dem Marker: Professor erscheint daneben mit Abstand (%.0f px vom Spieler)" % p.distance_to(player.global_position))
			else:
				check(p.distance_to(marks[0][1]) < 1.0, "Professor erscheint genau am Marker (%s / %s)" % [p.round(), marks[0][1].round()])
			return finish()
	return false

# ---------------------------------------------------------------- Endboss mit drei Phasen

var eb_boss: Node
var eb_events := []
var eb_health := []
var eb_seen := {}        # je Phase: maximale Anzahl Geschosse / Bodenangriffe, Sturmangriff gesehen
var eb_mark := 0.0
var eb_health_max := []
var eb_refill_start := 0
var eb_small := {}       # je Phase (ohne Wechselpause): höchstens so viele kleine Gegner gleichzeitig, gesehene Gegner
var eb_dissolving := []  # kleine Gegner beim Wechsel in Phase 3
var eb_died_dissolved := 0
var eb_offspring := {}   # abgespaltene Gegner (Teilung des Hausaufgabenstapels), zählen nicht zum Deckel der Phase
var eb_split := {}       # je Phase: Teilungen und ob das Kontingent dabei gleich blieb

func eb_small_enemies() -> Array:
	var out := []
	for e in get_nodes_in_group("enemies"): if not e.is_in_group("bosses"): out.append(e)
	return out

func eb_observe():
	if not is_instance_valid(eb_boss) or eb_boss.get("IsTransitioning"): return
	var ph := int(eb_boss.get("CurrentPhase"))
	if not eb_seen.has(ph): eb_seen[ph] = {"geschosse": 0, "boden": 0, "sturm": false}
	eb_seen[ph]["geschosse"] = max(eb_seen[ph]["geschosse"], count_boss_projectiles())
	eb_seen[ph]["boden"] = max(eb_seen[ph]["boden"], count_class("enemy_attacks", "GroundAttack.cs"))
	if eb_boss.velocity.length() > 400.0: eb_seen[ph]["sturm"] = true
	if not eb_small.has(ph): eb_small[ph] = {"max": 0, "gesehen": {}}
	var small := eb_small_enemies()
	var own := small.filter(func(e): return not eb_offspring.has(e.get_instance_id()))
	eb_small[ph]["max"] = max(eb_small[ph]["max"], own.size())
	for e in small: eb_small[ph]["gesehen"][e.get_instance_id()] = e.scene_file_path.get_file()

# Geschosse des Bosses (ohne die verlangsamenden der Müdigkeit aus dem Nachschub)
func count_boss_projectiles() -> int:
	var n := 0
	for node in get_nodes_in_group("enemy_attacks"):
		var sc = node.get_script()
		if sc and sc.resource_path.ends_with("EnemyProjectile.cs") and float(node.get("SlowFactor")) >= 1.0: n += 1
	return n

func eb_phases() -> Array:
	var out := []
	for e in eb_events: if e[0] == "phase": out.append(e[1])
	return out

# Läuft eine Phase bis ihr Kontingent verbraucht ist: alle 6 s besiegt der „Spieler“ die kleinen Gegner.
# Danach 5 s warten, ob noch etwas nachkommt. Gibt true zurück, wenn die Phase fertig geprüft ist.
var eb_kill_at := 0.0
var eb_exhausted := -1.0
var eb_seen_at_exhausted := 0
var eb_remaining := []   # letzte Werte von EnemiesRemainingChanged (WaveManager)

func eb_run_phase(ph: int, quota: int, cap: int, minion_total: int, types: Array, min_types: int) -> bool:
	if t >= eb_kill_at:
		eb_kill_at = t + 6.0
		# Teilung: Stapel aus dem Nachschub sterben, Kontingent und Anzeige der Phase bleiben unverändert
		var before := [int(eb_boss.get("PhaseEnemiesSpawned")), int(eb_boss.get("PhaseEnemiesTotal")), int(eb_boss.get("ReinforcementQuota")), int(eb_boss.get("MinionsSummonedTotal"))]
		var n_off := eb_offspring.size()
		var stacks := 0
		for e in eb_small_enemies():
			if e.scene_file_path.ends_with("homework_stack.tscn") and not e.get("IsSplitOffspring"): stacks += 1
			e.call("TakeDamage", 100000)
		var after := [int(eb_boss.get("PhaseEnemiesSpawned")), int(eb_boss.get("PhaseEnemiesTotal")), int(eb_boss.get("ReinforcementQuota")), int(eb_boss.get("MinionsSummonedTotal"))]
		if stacks > 0:
			if not eb_split.has(ph): eb_split[ph] = {"stapel": 0, "neu": 0, "gleich": true}
			eb_split[ph]["stapel"] += stacks
			eb_split[ph]["neu"] += eb_offspring.size() - n_off
			if before != after: eb_split[ph]["gleich"] = false
	var spawned := int(eb_boss.get("PhaseEnemiesSpawned"))
	var minions := int(eb_boss.get("MinionsSummonedTotal"))
	var info: Dictionary = eb_small.get(ph, {"max": 0, "gesehen": {}})
	if eb_exhausted < 0.0:
		if spawned >= quota and minions >= minion_total and eb_small_enemies().is_empty():
			eb_exhausted = t
			eb_seen_at_exhausted = info["gesehen"].size()
		elif t > eb_mark + 120.0:
			check(false, "Phase %d: Kontingent in 120 s verbraucht (%d/%d gespawnt, %d Helfer)" % [ph, spawned, quota, minions])
			return true
		return false
	if t < eb_exhausted + 5.0: return false
	var kinds := {}
	for f in info["gesehen"].values(): kinds[f] = kinds.get(f, 0) + 1
	print("[ENDBOSS] Phase %d: %d gespawnt, %d Helfer, max %d gleichzeitig, Typen %s, %.1f s bis verbraucht" % [ph, spawned, minions, info["max"], str(kinds), eb_exhausted - eb_mark])
	check(spawned == quota, "Phase %d: Kontingent genau eingehalten (%d/%d)" % [ph, spawned, quota])
	check(info["max"] <= cap, "Phase %d: höchstens %d kleine Gegner gleichzeitig (%d)" % [ph, cap, info["max"]])
	check(minions == minion_total, "Phase %d: Helfer des Bosses insgesamt %d (%d)" % [ph, minion_total, minions])
	check(info["gesehen"].size() == eb_seen_at_exhausted and eb_small_enemies().is_empty() and int(eb_boss.get("PhaseEnemiesSpawned")) == quota,
		"Phase %d: nach Verbrauch 5 s lang nichts Neues" % ph)
	var bad := []
	for k in kinds: if not types.has(k): bad.append(k)
	check(bad.is_empty() and kinds.size() >= min_types, "Phase %d: Mix aus %s (gesehen %s)" % [ph, str(types), str(kinds.keys())])
	check(eb_remaining.size() == 2 and eb_remaining[0] == 0 and eb_remaining[1] == quota,
		"Phase %d: EnemiesRemainingChanged zählt bis 0 (%s)" % [ph, str(eb_remaining)])
	var sp: Dictionary = eb_split.get(ph, {"stapel": 0, "neu": 0, "gleich": true})
	check(sp["stapel"] > 0 and sp["neu"] == sp["stapel"] * 2 and sp["gleich"],
		"Phase %d: Teilung ändert Kontingent, Anzeige und Helferzahl nicht (%d Stapel, %d abgespalten)" % [ph, sp["stapel"], sp["neu"]])
	return true

const EB_MIX_FULL := ["enemy.tscn", "deadline.tscn", "homework_stack.tscn", "tiredness.tscn", "free_rider.tscn"]

func endboss_test() -> bool:
	eb_observe()
	if is_instance_valid(eb_boss):
		player.global_position = eb_boss.global_position + Vector2(380, 0).rotated(t * 0.4) # in Reichweite bleiben
	match step:
		0:
			if not is_instance_valid(eb_boss): return timed_out(5.0, "Professor erscheint")
			check(get_nodes_in_group("bosses").size() == 1 and eb_boss.get("BossName") == "Der Professor", "Prüfungsphase: nur ein Boss, der Professor")
			check(int(eb_boss.get("MaxHealth")) == 3000 and int(eb_boss.get("CurrentPhase")) == 1, "3000 HP, startet in Phase 1")
			var spawner = get_first_node_in_group("enemy_spawner")
			check(int(spawner.get("SpawnQuota")) == 0, "Prüfungsphase: Spawner ohne Dauer-Spawn (Kontingent %d)" % int(spawner.get("SpawnQuota")))
			check(eb_remaining == [25, 25], "Anzeige beim Erscheinen: 25 von 25 Gegnern übrig (%s)" % str(eb_remaining))
			eb_mark = t; eb_kill_at = t + 6.0; eb_exhausted = -1.0
			step = 1
		1:
			if not eb_run_phase(1, 25, 6, 0, EB_MIX_FULL, 3): return false
			var ex_before := count("enemy_attacks")
			eb_boss.call("TakeDamage", 1500) # 3000 -> wäre 1500, endet an der Schwelle 1980
			check(int(eb_boss.get("Health")) == 1980, "Schaden endet an der Schwelle 66 %% (%d HP statt 1500)" % int(eb_boss.get("Health")))
			check(eb_boss.get("IsTransitioning") == true and eb_phases() == [2], "Wechsel zu Phase 2 beginnt (%s)" % str(eb_phases()))
			print("[ENDBOSS] Angriffe vor dem Wechsel: ", ex_before)
			eb_mark = t
			step = 2
		2:
			if t < eb_mark + 0.2: return false
			check(count("enemy_attacks") == 0, "Laufende Geschosse und Bodenangriffe beim Wechsel entfernt")
			var n_health := eb_health.size()
			eb_boss.call("TakeDamage", 500)
			check(int(eb_boss.get("Health")) == 1980 and eb_health.size() == n_health, "In der Wechselpause kein Schaden und kein HealthChanged")
			for e in eb_small_enemies(): e.call("TakeDamage", 100000)
			step = 3
		3:
			if eb_boss.get("IsTransitioning"): return false
			var pause := 0.0
			for e in eb_events:
				if e[0] == "pause_an": pause = -e[1]
				if e[0] == "pause_aus": pause += e[1]; break
			check(pause >= 1.6 and pause <= 1.9, "Wechselpause dauert %.2f s (1,75 s)" % pause)
			var minions := 0
			for e in eb_small_enemies(): if e.scene_file_path.ends_with("deadline.tscn"): minions += 1
			var small := eb_small_enemies().size()
			check(minions == 2 and small == 2, "Am Ende der Pause 2 Deadlines (%d Helfer, %d kleine Gegner)" % [minions, small])
			check(eb_remaining == [20, 20], "Anzeige Phase 2: 20 von 20 übrig (%s)" % str(eb_remaining))
			eb_mark = t; eb_kill_at = t + 6.0; eb_exhausted = -1.0
			step = 4
		4:
			if not eb_run_phase(2, 20, 5, 8, ["enemy.tscn", "deadline.tscn", "homework_stack.tscn", "tiredness.tscn"], 3): return false
			# Vor dem Wechsel in Phase 3 sicher kleine Gegner da (auch Trittbrettfahrer mit Beute)
			for i in 3:
				var e = load("res://scenes/enemies/enemy.tscn" if i < 2 else "res://scenes/enemies/free_rider.tscn").instantiate()
				main.add_child(e)
				e.global_position = eb_boss.global_position + Vector2(0, 250).rotated(i * 2.0)
			eb_dissolving = eb_small_enemies()
			for e in eb_dissolving: e.connect("Died", func(_x): eb_died_dissolved += 1)
			eb_refill_start = eb_health.size() + 1 # erste Meldung nach dem Treffer
			eb_boss.call("TakeDamage", 2000) # endet an der Schwelle 33 % = 990
			check(int(eb_boss.get("Health")) <= 990 and eb_phases() == [2, 3], "Schwelle 33 %%: Phase 3 (%d HP, %s)" % [int(eb_boss.get("Health")), str(eb_phases())])
			step = 5
		5:
			if eb_dissolving.size() > 0 and eb_dissolving.any(func(e): return is_instance_valid(e)):
				if not eb_boss.get("IsTransitioning"):
					check(false, "Kleine Gegner beim Wechsel in Phase 3 innerhalb der Pause aufgelöst")
					eb_dissolving.clear()
				return false
			if eb_dissolving.size() > 0:
				var n_aufg := 0
				for e in eb_events: if e[0] == "aufgeloest": n_aufg = e[1]
				check(eb_small_enemies().size() == 0, "Wechsel in Phase 3: alle kleinen Gegner aufgelöst (%d gemeldet)" % n_aufg)
				check(n_aufg >= 3 and eb_died_dissolved == 0, "Aufgelöste Gegner ohne Died, also ohne XP und Tod-Sound (%d Died)" % eb_died_dissolved)
				check(eb_boss.get("IsTransitioning") == true, "Aufgelöst noch in der Wechselpause")
				eb_dissolving.clear()
			if eb_boss.get("IsTransitioning"): return false
			# Leben aufgefüllt: neues Maximum sofort, dann hochlaufend, am Ende voll
			var hs: Array = eb_health.slice(eb_refill_start)
			var ms: Array = eb_health_max.slice(eb_refill_start)
			print("[ENDBOSS] Auffüllen: %d Meldungen, erste %s/%s, letzte %s/%s" % [hs.size(), str(hs[0]) if hs.size() > 0 else "-", str(ms[0]) if ms.size() > 0 else "-", str(hs.back()) if hs.size() > 0 else "-", str(ms.back()) if ms.size() > 0 else "-"])
			var rising := hs.size() >= 5
			for i in range(1, hs.size()): if hs[i] < hs[i - 1]: rising = false
			check(int(eb_boss.get("MaxHealth")) == 1500 and int(eb_boss.get("Health")) == 1500, "Phase 3: Leben aufgefüllt auf 1500 (%d/%d)" % [int(eb_boss.get("Health")), int(eb_boss.get("MaxHealth"))])
			check(ms.size() > 0 and ms.all(func(m): return m == 1500) and hs[0] == 990, "HealthChanged meldet sofort das neue Maximum 1500 (erste Meldung %s)" % (str(hs[0]) + "/" + str(ms[0]) if hs.size() > 0 else "-"))
			check(rising and hs.back() == 1500, "Leiste läuft sichtbar hoch und ist am Ende voll (%d Meldungen bis %s)" % [hs.size(), str(hs.back()) if hs.size() > 0 else "-"])
			var refilled := false
			for e in eb_events: if e[0] == "aufgefuellt" and e[1] == 1500: refilled = true
			check(refilled, "HealthRefilled(1500) kommt")
			eb_mark = t
			step = 6
		6:
			if t < eb_mark + 12.0: return false # Phase 3 beobachten: 1-gegen-1
			var p3: Dictionary = eb_small.get(3, {"max": 0, "gesehen": {}})
			check(p3["max"] == 0 and p3["gesehen"].is_empty() and int(eb_boss.get("MinionsSummonedTotal")) == 0 and int(eb_boss.get("PhaseEnemiesSpawned")) == 0,
				"Phase 3: keine kleinen Gegner, kein Nachschub, keine Helfer (%s)" % str(p3))
			check(eb_remaining == [0, 0], "Anzeige Phase 3: 0 von 0, also ausblenden (%s)" % str(eb_remaining))
			check(int(eb_boss.get("Health")) == 1500, "Phase 3: Professor nimmt ohne Treffer keinen Schaden (%d)" % int(eb_boss.get("Health")))
			var s1: Dictionary = eb_seen.get(1, {}); var s2: Dictionary = eb_seen.get(2, {}); var s3: Dictionary = eb_seen.get(3, {})
			print("[ENDBOSS] beobachtet: ", eb_seen)
			check(s1.get("geschosse", 0) > 0 and s1.get("boden", 0) == 0 and not s1.get("sturm", true), "Phase 1 (Mathe): nur Geschosse")
			check(s2.get("geschosse", 1) == 0 and s2.get("boden", 0) > 0 and s2.get("sturm", false), "Phase 2 (Programmieren): Bomben und Sturmangriff, keine Geschosse")
			check(s3.get("geschosse", 0) > 0 and s3.get("boden", 0) > 0, "Phase 3 (Professor): Geschosse und Bodenausbrüche")
			check(s3.get("geschosse", 0) > s1.get("geschosse", 0), "Phase 3 aggressiver als Phase 1 (%d statt %d Geschosse gleichzeitig)" % [s3.get("geschosse", 0), s1.get("geschosse", 0)])
			var finished_early := false
			for e in eb_events: if e[0] == "semester_geschafft": finished_early = true
			check(not finished_early, "Semester noch nicht geschafft, solange der Professor lebt")
			eb_boss.call("TakeDamage", 1499) # Phase 3 ist die letzte: kein Begrenzen mehr
			check(int(eb_boss.get("Health")) == 1 and eb_events.all(func(e): return e[0] != "semester_geschafft"), "1 HP übrig: Semester noch nicht geschafft")
			eb_boss.call("TakeDamage", 1)
			eb_mark = t
			step = 7
		7:
			if t < eb_mark + 0.3: return false
			var done := false
			for e in eb_events: if e[0] == "semester_geschafft": done = true
			check(not is_instance_valid(eb_boss) or int(eb_boss.get("Health")) <= 0, "Professor in Phase 3 besiegt")
			check(done and eb_phases() == [2, 3], "SemesterFinished nach dem Sieg in Phase 3 (%s)" % str(eb_events))
			return finish()
	return false

# ---------------------------------------------------------------- Zwischenprüfung: Gegner insgesamt begrenzt

# gleichzeitig = MaxEnemies der Bosswoche (semester_balance.tres) + gleichzeitige Helfer des Bosses
const MIDTERM_LIMITS := { 5: {"woche": 24, "helfer": 15, "gleichzeitig": 24}, 10: {"woche": 40, "helfer": 8, "gleichzeitig": 28} }
var zp_boss: Node
var zp_week_spawned := 0
var zp_cleared := -1.0
var zp_max := 0
var zp_kill_at := 3.0
var zp_projectiles := 0
var zp_burst := 0
var zp_burst_frame := 0
var zp_max_burst := 0

# Geschosse pro 10 s des Professors in Phase 1 (gezielte Salven + Ring), aus der Szene berechnet
func professor_phase1_rate() -> float:
	var prof = load("res://scenes/enemies/professor.tscn").instantiate()
	var p = prof.get("Phases")[0]
	var rate: float = 0.0
	if p.get("AimedInterval") > 0: rate += p.get("AimedShots") / p.get("AimedInterval")
	if p.get("RingInterval") > 0: rate += p.get("RingCount") / p.get("RingInterval")
	prof.free()
	return rate * 10.0

func midterm_test() -> bool:
	var lim: Dictionary = MIDTERM_LIMITS[week]
	zp_max = max(zp_max, count("enemies"))
	if step == 0 and zp_boss == null:
		var bosses := get_nodes_in_group("bosses")
		if bosses.is_empty(): return timed_out(5.0, "Zwischenprüfung erscheint")
		zp_boss = bosses[0]
	# Spieler hält Abstand zum Boss und besiegt alle 3 s die kleinen Gegner
	if step == 0 and is_instance_valid(zp_boss):
		player.global_position = zp_boss.global_position + Vector2(400, 0).rotated(t * 0.3)
	if t >= zp_kill_at and step == 0:
		zp_kill_at = t + 3.0
		for e in get_nodes_in_group("enemies"):
			if not e.is_in_group("bosses"): e.call("TakeDamage", 100000)
	match step:
		0:
			if t < 120.0: return false
			var helpers := int(zp_boss.get("MinionsSummonedTotal"))
			print("[ZWISCHENPRUEFUNG] Woche %d: %d Wochengegner, %d Helfer, max %d gleichzeitig (mit Boss)" % [week, zp_week_spawned, helpers, zp_max])
			check(helpers == lim["helfer"], "Helfer des Bosses insgesamt gedeckelt (%d von %d)" % [helpers, lim["helfer"]])
			check(zp_week_spawned == lim["woche"], "Wochenkontingent %d (%d gespawnt)" % [lim["woche"], zp_week_spawned])
			check(zp_week_spawned + helpers <= lim["woche"] + lim["helfer"], "Gegner insgesamt höchstens %d (%d)" % [lim["woche"] + lim["helfer"], zp_week_spawned + helpers])
			check(zp_max <= lim["gleichzeitig"], "Höchstens %d Gegner gleichzeitig (%d)" % [lim["gleichzeitig"], zp_max])
			check(zp_cleared < 0.0, "Woche endet nicht, solange der Boss lebt")
			var rate := zp_projectiles / 12.0 # pro 10 s
			var prof := professor_phase1_rate()
			print("[ZWISCHENPRUEFUNG] Geschosse: %d in 120 s = %.1f pro 10 s, Professor Phase 1: %.1f, größte Salve %d" % [zp_projectiles, rate, prof, zp_max_burst])
			check(rate > 0.0 and rate <= prof * 0.25, "Zwischenprüfung schießt, deutlich weniger als Professor Phase 1 (%.1f statt %.1f pro 10 s)" % [rate, prof])
			check(zp_max_burst <= int(zp_boss.get("AimedShots")) and int(zp_boss.get("RingInterval")) == 0, "Nur gezielte Salven, kein Ring (größte Salve %d)" % zp_max_burst)
			zp_boss.call("TakeDamage", 100000)
			step = 1
		1:
			if zp_cleared < 0.0: return timed_out(125.0, "Woche endet nach dem Sieg über den Boss")
			check(true, "Woche endet nach dem Sieg über den Boss (%.1f s)" % zp_cleared)
			return finish()
	return false

# ---------------------------------------------------------------- Gegner laufen durcheinander

var pt_wall := []
var pt_movers := []
var pt_still := {}       # Gegner -> Zeit, seit der er (fern vom Spieler) fast stillsteht
var pt_still_max := 0.0
var pt_last := {}
var pt_reached := {}

func clear_obstacles():
	for o in get_nodes_in_group("obstacles"): o.queue_free()

func spawn_enemy_at(scene: String, pos: Vector2, props := {}) -> Node2D:
	var e = load(scene).instantiate()
	for k in props: e.set(k, props[k])
	main.add_child(e)
	e.global_position = pos
	return e

func pass_through_test() -> bool:
	match step:
		0:
			if t < 0.5: return false
			clear_obstacles()
			step = 1
		1:
			if t < 0.7: return false
			var c := Vector2(-200, 0)
			player.global_position = c + Vector2(350, 0)
			for i in 8: # Mauer aus stehenden Gegnern, dicht an dicht
				pt_wall.append(spawn_enemy_at("res://scenes/enemies/enemy.tscn", c + Vector2(0, -175 + i * 50), {"Speed": 0.0, "ContactDamage": 0}))
			for i in 6:
				var e := spawn_enemy_at("res://scenes/enemies/enemy.tscn", c + Vector2(-350, -100 + i * 40), {"ContactDamage": 0})
				pt_movers.append(e); pt_last[e] = e.global_position
			eb_mark = t
			step = 2
		2:
			for e in pt_movers:
				if not is_instance_valid(e): continue
				var near: bool = e.global_position.distance_to(player.global_position) < 90.0
				if near: pt_reached[e] = true
				var moved: float = e.global_position.distance_to(pt_last[e])
				pt_last[e] = e.global_position
				if not near and moved < 0.2 * 120.0 / 60.0: pt_still[e] = pt_still.get(e, 0.0) + 1.0 / 60.0
				else: pt_still[e] = 0.0
				pt_still_max = max(pt_still_max, pt_still[e])
			if pt_reached.size() < 6 and t < eb_mark + 10.0: return false
			check(pt_reached.size() == 6, "Alle 6 Gegner laufen durch die Gegner-Mauer zum Spieler (%d/6 in %.1f s)" % [pt_reached.size(), t - eb_mark])
			check(pt_still_max <= 1.0, "Keiner bleibt an einem anderen Gegner hängen (längster Stillstand %.2f s)" % pt_still_max)
			var wall_moved := 0.0
			for i in pt_wall.size(): wall_moved = max(wall_moved, pt_wall[i].global_position.distance_to(Vector2(-200, -175 + i * 50)))
			check(wall_moved < 1.0, "Stehende Gegner werden nicht weggeschoben (Tempo 0, %.1f px)" % wall_moved)
			for e in get_nodes_in_group("enemies"): e.queue_free()
			eb_mark = t
			step = 3
		3:
			if t < eb_mark + 0.3: return false
			# Klumpen: 12 Gegner starten fast an derselben Stelle und laufen zum Spieler
			player.global_position = Vector2(300, 0)
			pt_movers.clear()
			for i in 12: pt_movers.append(spawn_enemy_at("res://scenes/enemies/enemy.tscn", Vector2(-100, 0) + Vector2(i % 3, i / 3) * 2.0, {"ContactDamage": 1}))
			eb_health = [int(player.get_node("PlayerStats").get("Health"))]
			eb_mark = t
			step = 4
		4:
			if t < eb_mark + 6.0: return false
			var nn := []
			var closest := 1e9
			for a in pt_movers:
				var best := 1e9
				for b in pt_movers:
					if a != b: best = min(best, a.global_position.distance_to(b.global_position))
				nn.append(best); closest = min(closest, best)
			var mean := 0.0
			for d in nn: mean += d
			mean /= nn.size()
			print("[DURCHLAUFEN] Klumpen: mittlerer Abstand zum Nachbarn %.1f px, kleinster %.1f px (Körper 50 px)" % [mean, closest])
			# ohne Abstoßung lägen alle 12 auf einem Punkt (0 px), sie kollidieren ja nicht mehr miteinander
			check(mean >= 20.0 and closest >= 15.0, "Kein kompletter Klumpen: mittlerer Abstand %.1f px (mind. 20), kleinster %.1f px (mind. 15)" % [mean, closest])
			check(int(player.get("collision_mask")) & 4 != 0, "Spieler sieht die Gegner-Ebene (wird weiter von Gegnern gebremst)")
			check(int(player.get_node("PlayerStats").get("Health")) < eb_health[0], "Kontaktschaden kommt weiter an")
			# Spieler läuft gegen einen stehenden Gegner: wird gebremst
			for e in pt_movers: e.queue_free()
			pt_wall = [spawn_enemy_at("res://scenes/enemies/enemy.tscn", Vector2(600, 0), {"Speed": 0.0, "ContactDamage": 0})]
			player.global_position = Vector2(500, 0)
			eb_mark = t
			step = 5
		5:
			if t < eb_mark + 0.2: return false # Gegner erst im nächsten Physikschritt registriert
			var hit = player.move_and_collide(Vector2(200, 0), true)
			check(hit != null and hit.get_collider() == pt_wall[0], "Spieler stößt gegen einen Gegner (nicht hindurch)")
			return finish()
	return false

# ---------------------------------------------------------------- Sturmangriff des Hausaufgabenstapels

var ds_stack: Node2D
var ds_windup_start := -1.0
var ds_dash_start := -1.0
var ds_dash_end := -1.0
var ds_max_speed := 0.0
var ds_hp := 0
var ds_obstacle: StaticBody2D
var ds_bad_windup := 0
var ds_max_overlap := 0.0
var ds_dashes := 0
var ds_dir_ok := false
var ds_target := Vector2.ZERO
var ds_min_dist := 1e9

const HOMEWORK := "res://scenes/enemies/homework_stack.tscn"

func ds_new(pos: Vector2):
	if is_instance_valid(ds_stack): ds_stack.free()
	ds_stack = spawn_enemy_at(HOMEWORK, pos, {"DashFirstDelayMin": 0.5, "DashFirstDelayMax": 0.5})
	ds_windup_start = -1.0; ds_dash_start = -1.0; ds_dash_end = -1.0; ds_max_speed = 0.0; ds_dashes = 0

func ds_track():
	if not is_instance_valid(ds_stack): return
	if ds_stack.get("IsDashWindup") and ds_windup_start < 0.0: ds_windup_start = t
	if ds_stack.get("IsDashing"):
		if ds_dash_start < 0.0: ds_dash_start = t
		ds_max_speed = max(ds_max_speed, ds_stack.velocity.length())
	elif ds_dash_start >= 0.0 and ds_dash_end < 0.0:
		ds_dash_end = t
		ds_dashes += 1

func player_hp() -> int: # Leben + Schild (der Schild fängt Schaden zuerst ab)
	var st = player.get_node("PlayerStats")
	return int(st.get("Health")) + int(st.get("Shield"))

func line_blocked(a: Vector2, b: Vector2, rect: Rect2) -> bool:
	for i in 21:
		if rect.has_point(a.lerp(b, i / 20.0)): return true
	return false

func dash_test() -> bool:
	ds_track()
	match step:
		0:
			if t < 0.5: return false
			clear_obstacles()
			step = 1
		1:
			if t < 0.7: return false
			# Treffer: Spieler bleibt stehen
			player.global_position = Vector2(200, 0)
			ds_new(Vector2(0, 0))
			ds_hp = player_hp()
			step = 2
		2:
			if ds_windup_start >= 0.0 and ds_dash_start < 0.0:
				var v: float = ds_stack.velocity.length()
				if t > ds_windup_start + 0.05: check_once("ds_still", v < 1.0, "Beim Aufladen steht er still (%.1f px/s)" % v)
				var m: Color = ds_stack.get_node("Sprite2D").modulate
				if m.is_equal_approx(Color(1, 1, 1)): eb_seen["blink"] = true
			if ds_dash_end < 0.0: return timed_out(8.0, "Hausaufgabenstapel stürmt")
			var windup := ds_dash_start - ds_windup_start
			check(windup >= 0.6 and windup <= 0.8, "Lädt sichtbar auf: %.2f s (0,7 s)" % windup)
			check(eb_seen.get("blink", false), "Blinkt beim Aufladen")
			check(ds_max_speed > 300.0, "Sprintet auf den Spieler zu (%.0f px/s, Gehen 65)" % ds_max_speed)
			check(player_hp() < ds_hp, "Sturm trifft den stehenden Spieler (%d -> %d Leben)" % [ds_hp, player_hp()])
			eb_mark = t
			step = 3
		3:
			if t < eb_mark + 0.3: return false
			var v: float = ds_stack.velocity.length()
			check(not ds_stack.get("IsDashing") and v > 30.0 and v < 120.0, "Danach läuft er normal weiter (%.0f px/s)" % v)
			# Richtung wird erst am Ende des Aufladens festgelegt: Spieler geht während des Aufladens zur Seite
			player.global_position = Vector2(300, 1000)
			ds_new(Vector2(0, 1000))
			step = 4
		4:
			if ds_windup_start < 0.0: return timed_out(t + 1.0 if t < 30.0 else 0.0, "Aufladen beginnt")
			if t < ds_windup_start + 0.4: return false
			ds_target = Vector2(260, 1150)
			player.global_position = ds_target
			step = 5
		5:
			if ds_dash_start < 0.0: return false
			var dir: Vector2 = ds_stack.get("DashDirection")
			var want: Vector2 = ds_stack.global_position.direction_to(ds_target)
			check(dir.dot(want) > 0.98, "Richtung erst am Ende des Aufladens festgelegt (zielt auf die neue Stelle)")
			# Ausweichen: kurz nach dem Start des Sprints zur Seite
			player.global_position = Vector2(300, 2000)
			ds_new(Vector2(0, 2000))
			ds_hp = player_hp()
			step = 6
		6:
			if ds_dash_start < 0.0: return false
			if ds_hp > 0 and eb_mark < ds_dash_start:
				eb_mark = ds_dash_start
				player.global_position = Vector2(300, 2250) # 250 px zur Seite
				ds_hp = player_hp()
			if ds_dash_end < 0.0: return false
			check(player_hp() == ds_hp, "Ausweichen nach dem Start: Sturm verfehlt (%d -> %d Leben)" % [ds_hp, player_hp()])
			# Hindernis zwischen Gegner und Spieler: kein Sturm durch das Hindernis
			ds_obstacle = StaticBody2D.new()
			var cs := CollisionShape2D.new()
			var shape := RectangleShape2D.new(); shape.size = Vector2(40, 300); cs.shape = shape
			ds_obstacle.add_child(cs)
			ds_obstacle.add_to_group("obstacles")
			main.add_child(ds_obstacle)
			ds_obstacle.global_position = Vector2(150, 3000)
			player.global_position = Vector2(320, 3000)
			ds_new(Vector2(0, 3000))
			eb_mark = t
			step = 7
		7:
			var rect := Rect2(ds_obstacle.global_position - Vector2(20, 150), Vector2(40, 300))
			var r := 50.0
			if ds_stack.get("IsDashWindup") and ds_windup_start >= t - 0.02:
				if line_blocked(ds_stack.global_position, player.global_position, rect.grow(r - 2.0)): ds_bad_windup += 1
			var p: Vector2 = ds_stack.global_position
			ds_min_dist = min(ds_min_dist, p.distance_to(player.global_position))
			var nearest := Vector2(clamp(p.x, rect.position.x, rect.end.x), clamp(p.y, rect.position.y, rect.end.y))
			ds_max_overlap = max(ds_max_overlap, r - p.distance_to(nearest))
			if ds_windup_start >= 0.0 and not ds_stack.get("IsDashWindup") and not ds_stack.get("IsDashing"):
				ds_windup_start = -1.0 # nächsten Sturm wieder beobachten
			if t < eb_mark + 12.0: return false
			check(ds_bad_windup == 0, "Kein Sturm, solange das Hindernis auf der Linie liegt (%d)" % ds_bad_windup)
			check(ds_max_overlap <= 3.0, "Steckt nie im Hindernis (größte Überlappung %.1f px)" % ds_max_overlap)
			check(ds_min_dist < 90.0, "Findet um das Hindernis herum zum Spieler (kleinster Abstand %.0f px)" % ds_min_dist)
			return finish()
	return false

var _once := {}
func check_once(key: String, ok: bool, text: String):
	if _once.has(key): return
	_once[key] = true
	check(ok, text)

# ---------------------------------------------------------------- Müdigkeit schießt

var md_enemy: Node2D
var md_projectiles := 0
var md_burst := 0
var md_burst_frame := 0
var md_max_burst := 0
var md_hits := 0
var md_shots := 0
var md_count := 0
var md_hp := 0

func tiredness_test() -> bool:
	match step:
		0:
			if t < 0.5: return false
			clear_obstacles()
			step = 1
		1:
			if t < 0.7: return false
			player.global_position = Vector2(400, 0) # zuerst weg, sonst Kontakt beim Erscheinen
			step = 11
		11:
			if t < 0.8: return false # neue Spielerposition erst im nächsten Physikschritt wirksam
			md_enemy = spawn_enemy_at("res://scenes/enemies/tiredness.tscn", Vector2(0, 0),
				{"Speed": 0.0, "ShotFirstDelayMin": 0.3, "ShotFirstDelayMax": 0.3, "ShotIntervalJitter": 0.0})
			md_enemy.connect("Shot", func(_e): md_shots += 1)
			md_hp = player_hp()
			eb_mark = t
			step = 2
		2:
			if md_hits == 0: return timed_out(eb_mark + 6.0, "Geschoss der Müdigkeit trifft")
			check(md_max_burst == 1 and md_projectiles == md_shots, "Genau 1 Geschoss pro Schuss (%d Geschosse, %d Schüsse, größte Salve %d)" % [md_projectiles, md_shots, md_max_burst])
			check(player_hp() == md_hp, "Treffer ohne Schaden (%d -> %d)" % [md_hp, player_hp()])
			Input.action_press("move_right")
			eb_mark = t
			step = 3
		3:
			if t < eb_mark + 0.1: return false
			var v: float = player.velocity.length()
			Input.action_release("move_right")
			var normal: float = player.get("MoveSpeed")
			check(v > normal * 0.6 and v < normal * 0.7, "Treffer verlangsamt den Spieler auf 65 %% (%.0f von %.0f px/s)" % [v, normal])
			eb_mark = t
			step = 4
		4:
			if t < eb_mark + 2.0: return false # Verlangsamung läuft aus (1,5 s)
			Input.action_press("move_right")
			step = 5; eb_mark = t
		5:
			if t < eb_mark + 0.1: return false
			var v: float = player.velocity.length()
			Input.action_release("move_right")
			check(v > float(player.get("MoveSpeed")) * 0.95, "Nach 1,5 s wieder volles Tempo (%.0f px/s)" % v)
			# Ausweichen: sobald der nächste Schuss fliegt, zur Seite
			player.global_position = Vector2(400, 0)
			md_count = md_projectiles
			step = 6
		6:
			if md_projectiles == md_count: return timed_out(eb_mark + 8.0, "Nächster Schuss")
			player.global_position = Vector2(400, 220)
			md_count = md_hits
			eb_mark = t
			step = 7
		7:
			if t < eb_mark + 3.0: return false
			check(md_hits == md_count, "Ausweichen nach dem Schuss: Geschoss verfehlt")
			player.global_position = Vector2(100, 0) # zu nah
			md_count = md_projectiles
			eb_mark = t
			step = 8
		8:
			if t < eb_mark + 8.0: return false
			check(md_projectiles == md_count, "Kein Schuss, wenn der Spieler zu nah ist (100 px)")
			player.global_position = Vector2(800, 0) # zu weit
			md_count = md_projectiles
			eb_mark = t
			step = 9
		9:
			if t < eb_mark + 8.0: return false
			check(md_projectiles == md_count, "Kein Schuss, wenn der Spieler zu weit weg ist (800 px)")
			var wall := StaticBody2D.new()
			var cs := CollisionShape2D.new()
			var shape := RectangleShape2D.new(); shape.size = Vector2(40, 300); cs.shape = shape
			wall.add_child(cs)
			wall.add_to_group("obstacles")
			main.add_child(wall)
			wall.global_position = Vector2(200, 0)
			player.global_position = Vector2(400, 0)
			md_count = md_projectiles
			eb_mark = t
			step = 10
		10:
			if t < eb_mark + 8.0: return false
			check(md_projectiles == md_count, "Kein Schuss durch ein Hindernis")
			return finish()
	return false

# ---------- Spielmodus (Endlos-Modus Schritt 1) ----------

var rm_endless := false
var rm_weeks := []
var rm_exam := false

func mode_test() -> bool:
	var wm = main.get_node("WaveManager")
	if not rm_exam:
		for b in get_nodes_in_group("bosses"): b.call("TakeDamage", 100000000) # Zwischenprüfungen nicht aufhalten
	if t < 0.5 and not rm_exam: return false
	if step == 0:
		step = 1
		check(wm.get("IsEndless") == rm_endless, "Modus %s (IsEndless = %s)" % ["Endlos" if rm_endless else "Semester (Standard ohne Menü)", wm.get("IsEndless")])
	# Bis zur Prüfungsphase laufen lassen: Wochen 1-14 in Reihenfolge, dann Prüfungsphase wie im Semester
	if not rm_exam and t < 30.0: return false
	var expected := range(1, 15)
	check(rm_weeks == expected, "Wochen 1-14 der Reihe nach (%s)" % [rm_weeks])
	check(rm_exam, "Nach Woche 14 beginnt die Prüfungsphase")
	check(wm.get("CurrentWeek") == 14, "Woche bleibt in der Prüfungsphase 14")
	return finish()

# ---------- Endlos-Kurve (Endlos-Modus Schritt 2) ----------

const ENDLESS_BALANCE := "res://data/Enemies/endless_balance.tres"

# Unabhängig nachgerechnet: n = Woche - 14
func endless_expected(eb, wk: int) -> Dictionary:
	var n: int = max(1, wk - 14)
	var count: int = roundi(eb.get("EnemyCountStart") + eb.get("EnemyCountPerWeek") * n)
	if eb.get("EnemyCountMax") > 0: count = min(count, eb.get("EnemyCountMax"))
	var per: int = eb.get("EnemiesPerSpawnStart") + (n / int(eb.get("WeeksPerExtraEnemyPerSpawn")) if eb.get("WeeksPerExtraEnemyPerSpawn") > 0 else 0)
	if eb.get("EnemiesPerSpawnMax") > 0: per = min(per, eb.get("EnemiesPerSpawnMax"))
	var mx: int = roundi(eb.get("MaxEnemiesStart") + eb.get("MaxEnemiesPerWeek") * n)
	if eb.get("MaxEnemiesMax") > 0: mx = min(mx, eb.get("MaxEnemiesMax"))
	var hp: float = eb.get("HealthStart") * pow(1.0 + eb.get("HealthGrowthPerWeek"), n)
	if eb.get("HealthMax") > 0: hp = min(hp, eb.get("HealthMax"))
	var dmg: float = eb.get("DamageStart") + eb.get("DamagePerWeek") * n
	if eb.get("DamageMax") > 0: dmg = min(dmg, eb.get("DamageMax"))
	return {"anzahl": count, "intervall": max(eb.get("SpawnIntervalMin"), eb.get("SpawnIntervalStart") + eb.get("SpawnIntervalPerWeek") * n),
		"gruppe": per, "max": mx, "leben": hp, "schaden": dmg}

func endless_values(eb, wk: int) -> Dictionary:
	var v = eb.call("ForWeek", wk, 14)
	return {"anzahl": v.get("EnemyCount"), "intervall": v.get("SpawnInterval"), "gruppe": v.get("EnemiesPerSpawn"),
		"max": v.get("MaxEnemies"), "leben": v.get("HealthMultiplier"), "schaden": v.get("DamageMultiplier")}

func endless_curve_test() -> bool:
	if t < 0.2: return false
	var eb = load(ENDLESS_BALANCE)
	check(eb != null, "endless_balance.tres lädt")
	if eb == null: return finish()
	check(eb.call("Validate").is_empty(), "Endlos-Daten ohne Hinweise %s" % [eb.call("Validate")])

	# Formel = Resource, Woche 15 bis 100
	var bad := []
	var prev = null
	for wk in range(15, 101):
		var got := endless_values(eb, wk)
		var exp := endless_expected(eb, wk)
		if got["anzahl"] != exp["anzahl"] or got["gruppe"] != exp["gruppe"] or got["max"] != exp["max"] 			or not is_equal_approx(got["intervall"], exp["intervall"]) or not is_equal_approx(got["leben"], exp["leben"]) 			or not is_equal_approx(got["schaden"], exp["schaden"]):
			bad.append("W%d %s statt %s" % [wk, got, exp])
		if prev != null and (got["anzahl"] < prev["anzahl"] or got["intervall"] > prev["intervall"] + 0.0001 			or got["gruppe"] < prev["gruppe"] or got["max"] < prev["max"] or got["leben"] <= prev["leben"] or got["schaden"] < prev["schaden"]):
			bad.append("W%d leichter als W%d" % [wk, wk - 1])
		if got["anzahl"] > 250 or got["max"] > 100 or got["gruppe"] > 5 or got["intervall"] < 0.5 - 0.0001 or got["schaden"] > 2.0001:
			bad.append("W%d über einer Grenze" % wk)
		prev = got
	check(bad.is_empty(), "Woche 15-100: Werte = Formel, steigen an, Grenzen halten %s" % [bad.slice(0, 3)])

	# Stichproben aus dem Plan (Tabelle in docs/endlos-modus.md)
	var table := {
		15: [141, 0.835, 3, 76, 2.21, 1.42], 19: [165, 0.775, 3, 84, 2.78, 1.50], 24: [195, 0.70, 4, 94, 3.73, 1.60],
		34: [250, 0.55, 5, 100, 6.67, 1.80], 44: [250, 0.50, 5, 100, 11.95, 2.0], 64: [250, 0.50, 5, 100, 38.3, 2.0]}
	var off := []
	for wk in table:
		var r: Array = table[wk]
		var g := endless_values(eb, wk)
		if g["anzahl"] != r[0] or not near(g["intervall"], r[1], 0.001) or g["gruppe"] != r[2] or g["max"] != r[3] 			or not near(g["leben"], r[4], 0.01) or not near(g["schaden"], r[5], 0.001):
			off.append("W%d %s" % [wk, g])
	check(off.is_empty(), "Stichproben W15/19/24/34/44/64 wie in der Plan-Tabelle %s" % [off])

	# Anschluss: Startwerte = Woche 14 des Semesters (auch der Schaden-Faktor)
	var sb = load("res://data/Enemies/semester_balance.tres")
	var w14 = sb.get("Weeks")[13]
	check(w14.get("EnemyCount") == eb.get("EnemyCountStart") and is_equal_approx(w14.get("SpawnInterval"), eb.get("SpawnIntervalStart")) 		and w14.get("EnemiesPerSpawn") == eb.get("EnemiesPerSpawnStart") and w14.get("MaxEnemies") == eb.get("MaxEnemiesStart") 		and is_equal_approx(w14.get("HealthMultiplier"), eb.get("HealthStart")) and is_equal_approx(w14.get("DamageMultiplier"), eb.get("DamageStart")),
		"Startwerte schließen an Woche 14 an (auch Schaden %.2f)" % eb.get("DamageStart"))
	# Semester-Schaden: Woche 1-6 = 1, ab Woche 7 +0,05 pro Woche bis 1,40, Prüfungsphase wie Woche 14
	var dmg_bad := []
	var weeks: Array = sb.get("Weeks")
	for i in weeks.size():
		var want: float = 1.0 if i < 6 else 1.0 + 0.05 * (i - 5)
		if not is_equal_approx(weeks[i].get("DamageMultiplier"), want): dmg_bad.append("W%d %.2f" % [i + 1, weeks[i].get("DamageMultiplier")])
	if not is_equal_approx(sb.get("ExamPhase").get("DamageMultiplier"), 1.4): dmg_bad.append("Prüfung")
	check(dmg_bad.is_empty(), "Semester: Schaden-Faktor 1 bis Woche 6, dann bis 1,40 in Woche 14 %s" % [dmg_bad])
	return finish()

# ---------- Endlos-Start und Rundenende (Endlos-Modus Schritt 3) ----------

var es_rounds := []
var es_snapshot := {}

# Erwartung nach Plan: Runde 2 = Woche 15-24 usw., je Ort 2 Wochen, Zwischenprüfung in Woche 4 und 8 der Runde
func endless_round_of(wk: int) -> int: return 1 if wk <= 14 else 2 + (wk - 15) / 10
func endless_week_in_round(wk: int) -> int: return (wk - 15) % 10 + 1

func endless_start_test() -> bool:
	if t < 0.5: return false
	var wm = main.get_node("WaveManager")
	var eb = load(ENDLESS_BALANCE)
	var rnd := endless_round_of(week)
	var wir := endless_week_in_round(week)
	check(wm.get("IsEndless"), "Endlos-Modus aktiv")
	check(es_rounds == [rnd], "Signal EndlessRoundStarted einmal mit Runde %d (%s)" % [rnd, es_rounds])
	check(wm.get("CurrentRound") == rnd and wm.get("WeekInRound") == wir,
		"Woche %d = Runde %d, Woche %d der Runde (%d/%d)" % [week, rnd, wir, wm.get("CurrentRound"), wm.get("WeekInRound")])
	var loc: int = (wir - 1) / 2
	check(wm.get("CurrentLocation") == loc, "Ort %d (%s), ist %d" % [loc, wm.get("LocationNames")[loc], wm.get("CurrentLocation")])

	var exp := endless_expected(eb, week)
	check(not es_snapshot.is_empty() and es_snapshot["woche"] == week, "Spawner-Werte beim Wochenstart erfasst")
	if not es_snapshot.is_empty():
		var ok: bool = es_snapshot["gruppe"] == exp["gruppe"] and es_snapshot["max"] == exp["max"] \
			and is_equal_approx(es_snapshot["intervall"], exp["intervall"]) and is_equal_approx(es_snapshot["leben"], exp["leben"])
		check(ok, "Spawner = Endlos-Formel %s (erwartet %s)" % [es_snapshot, exp])
		check(es_snapshot["mix"] == expected_mix(load("res://data/Enemies/semester_balance.tres"), week), "Gegnermix wie im Semester ab dieser Woche %s" % [es_snapshot["mix"]])
	check(wm.get("WeekTotal") == exp["anzahl"], "Gegner der Woche %d (erwartet %d)" % [wm.get("WeekTotal"), exp["anzahl"]])
	check(is_equal_approx(main.get_node("EnemySpawner").get("DamageMultiplier"), exp["schaden"]), "Schaden-Faktor am Spawner %.2f" % exp["schaden"])

	# Zwischenprüfung in Woche 4 (Mathe) und 8 (Programmieren) der Runde
	var bosses := get_nodes_in_group("bosses")
	var want := ""
	if wir == 4: want = "Zwischenprüfung Mathe"
	elif wir == 8: want = "Zwischenprüfung Programmieren"
	if want == "":
		check(bosses.is_empty(), "Keine Zwischenprüfung in Woche %d der Runde" % wir)
	else:
		check(bosses.size() == 1 and bosses[0].get("BossName") == want, "%s in Woche %d der Runde" % [want, wir])

	# Ein frisch gespawnter Gegner: Leben und Kontaktschaden mit den Faktoren der Woche
	var base = load("res://scenes/enemies/enemy.tscn").instantiate()
	var e = spawn_enemy("res://scenes/enemies/enemy.tscn", player.global_position + Vector2(400, 0))
	check(e.get("MaxHealth") == max(1, roundi(base.get("MaxHealth") * exp["leben"])) \
		and e.get("ContactDamage") == max(1, roundi(base.get("ContactDamage") * exp["schaden"])),
		"Gegner: Leben %d, Kontaktschaden %d (Basis %d/%d)" % [e.get("MaxHealth"), e.get("ContactDamage"), base.get("MaxHealth"), base.get("ContactDamage")])
	base.free()

	# Notbremse ab Woche 15: eigener Wert aus endless_balance.tres, 0 bleibt "aus"
	check(wm.get("WeekDurationLimit") == 0.0, "Notbremse aus, wenn MaxWeekDuration 0")
	wm.set("MaxWeekDuration", 240.0)
	check(is_equal_approx(wm.get("WeekDurationLimit"), eb.get("MaxWeekDuration")), "Notbremse ab Woche 15: %.0f s" % wm.get("WeekDurationLimit"))
	wm.set("MaxWeekDuration", 0.0)
	return finish()

var er_start := 23
var er_weeks := []
var er_rounds := []
var er_exam := false
var er_semester := false
var er_boss_names := []
var er_cleared := []
var er_clear_t := -1.0
var er_round3_t := -1.0
var er_hp_before := -1
var er_after_checked := false

func endless_round_test() -> bool:
	var wm = main.get_node("WaveManager")
	# Bosse schnell besiegen (in der Wechselpause nimmt der Professor keinen Schaden)
	for b in get_nodes_in_group("bosses"):
		if not b.get("IsTransitioning"): b.call("TakeDamage", 20000)

	# Direkt nach dem Rundenende: Heilung, kleine Gegner weg, Semesterferien laufen
	if er_clear_t >= 0 and not er_after_checked:
		er_after_checked = true
		var stats = player.get_node("PlayerStats")
		var mx: int = stats.get("MaxHealth")
		var expected_hp: int = min(mx, er_hp_before + roundi(mx * 0.25))
		check(stats.get("Health") == expected_hp, "Semesterferien: +25 %% Leben (%d -> %d, erwartet %d)" % [er_hp_before, stats.get("Health"), expected_hp])
		check(stats.get("Shield") == stats.get("MaxShield"), "Semesterferien: Schild voll (%d/%d)" % [stats.get("Shield"), stats.get("MaxShield")])
		var small := 0
		for n in get_nodes_in_group("enemies"):
			if not n.is_in_group("bosses"): small += 1
		check(small == 0, "Kleine Gegner lösen sich zum Rundenende auf (%d übrig)" % small)
		check(wm.get("InSemesterBreak") and not wm.get("InExamPhase"), "Semesterferien laufen, Prüfungsphase vorbei")

	if er_round3_t < 0 and t < 90.0: return false
	var rnd := endless_round_of(er_start)
	check(er_weeks == [er_start, er_start + 1, er_start + 2], "Wochen %d, %d, dann %d (%s)" % [er_start, er_start + 1, er_start + 2, er_weeks])
	check(er_exam, "Nach Woche %d (Ende Runde %d) beginnt die Prüfungsphase" % [er_start + 1, rnd])
	check(er_boss_names == ["Der Professor"], "Professor erscheint am Rundenende (%s)" % [er_boss_names])
	check(er_cleared == [rnd], "Signal EndlessRoundCleared(%d) (%s)" % [rnd, er_cleared])
	check(er_rounds == [rnd, rnd + 1], "Signal EndlessRoundStarted: %d beim Start, %d nach den Ferien (%s)" % [rnd, rnd + 1, er_rounds])
	check(er_clear_t >= 0 and er_round3_t >= 0 and near(er_round3_t - er_clear_t, 1.0, 0.25),
		"Semesterferien dauern BreakDuration (%.2f s)" % (er_round3_t - er_clear_t))
	check(wm.get("CurrentRound") == rnd + 1 and wm.get("WeekInRound") == 1 and wm.get("CurrentLocation") == 0,
		"Nächste Runde beginnt in den Gängen (Runde %d, Woche %d der Runde, Ort %d)" % [wm.get("CurrentRound"), wm.get("WeekInRound"), wm.get("CurrentLocation")])
	check(not er_semester, "Kein SemesterFinished im Endlos-Modus")
	check(not paused, "Run läuft weiter (Spiel nicht pausiert, kein Run-Ende)")
	return finish()

# ---------- Boss-Skalierung (Endlos-Modus Schritt 4) ----------

var ebs_kind := ""
var ebs_round := 1
var ebs_boss: Node = null

# Originalwerte der Szenen (scenes/enemies/professor.tscn, midterm_exam.tscn)
const PROF_ORIG := {"hp": 3000, "contact": 25, "enter3": 1500, "p1_aimed": 2.2, "p1_dmg": 8, "p1_quota": 25, "p1_speed": 60.0,
	"p2_ground": 20, "p2_dash": 5.0, "p2_quota": 20, "p2_minion_total": 8}
const ZP_ORIG := {"hp": 500, "contact": 15, "dmg": 6, "aimed": 3.5, "summon": 5.0, "minion_total": 15, "speed": 70.0}
# Plan-Tabelle: Professor-Leben / Phase-3-Auffüllen und Zwischenprüfung je Runde
const PROF_TABLE := {1: [3000, 1500], 2: [4800, 2400], 3: [6600, 3300], 4: [8400, 4200], 5: [10200, 5100]}
const ZP_TABLE := {1: 500, 2: 800, 3: 1100, 4: 1400, 5: 1700}

func scaled_int(v: int, f: float) -> int: return v if v <= 0 else max(1, roundi(v * f))

func endless_boss_test() -> bool:
	if ebs_boss == null or not is_instance_valid(ebs_boss):
		if t > 20.0:
			check(false, "Boss ist erschienen")
			return finish()
		return false
	var k: int = max(0, ebs_round - 1)
	var eb = load(ENDLESS_BALANCE)
	var hp: float = 1.0 + eb.get("BossHealthPerRound") * k
	var iv: float = max(eb.get("BossIntervalFactorMin"), pow(eb.get("BossIntervalFactorPerRound"), k))
	var dm: float = min(eb.get("BossDamageMax"), 1.0 + eb.get("BossDamagePerRound") * k)
	var sp: float = 1.0 + min(eb.get("BossSpeedMax"), eb.get("BossSpeedPerRound") * k)
	var rf: float = 1.0 + eb.get("BossReinforcementPerRound") * k
	var b = ebs_boss
	var bad := []
	if ebs_kind == "prof":
		check(b.get("BossName") == "Der Professor", "Professor am Ende von Runde %d" % ebs_round)
		check(b.get("MaxHealth") == PROF_TABLE[ebs_round][0], "Leben %d (Tabelle %d)" % [b.get("MaxHealth"), PROF_TABLE[ebs_round][0]])
		var ph: Array = b.get("Phases")
		check(ph[2].get("EnterHealth") == PROF_TABLE[ebs_round][1], "Phase 3 füllt auf %d auf (Tabelle %d)" % [ph[2].get("EnterHealth"), PROF_TABLE[ebs_round][1]])
		if b.get("ContactDamage") != scaled_int(PROF_ORIG["contact"], dm): bad.append("Kontaktschaden %d" % b.get("ContactDamage"))
		if not is_equal_approx(ph[0].get("AimedInterval"), PROF_ORIG["p1_aimed"] * iv): bad.append("P1 Salve %.3f" % ph[0].get("AimedInterval"))
		if ph[0].get("ProjectileDamage") != scaled_int(PROF_ORIG["p1_dmg"], dm): bad.append("P1 Geschoss %d" % ph[0].get("ProjectileDamage"))
		if ph[0].get("ReinforcementQuota") != scaled_int(PROF_ORIG["p1_quota"], rf): bad.append("P1 Kontingent %d" % ph[0].get("ReinforcementQuota"))
		if not is_equal_approx(ph[0].get("Speed"), PROF_ORIG["p1_speed"] * sp): bad.append("P1 Tempo %.2f" % ph[0].get("Speed"))
		if ph[1].get("GroundDamage") != scaled_int(PROF_ORIG["p2_ground"], dm): bad.append("P2 Boden %d" % ph[1].get("GroundDamage"))
		if not is_equal_approx(ph[1].get("DashInterval"), PROF_ORIG["p2_dash"] * iv): bad.append("P2 Sturm %.3f" % ph[1].get("DashInterval"))
		if ph[1].get("ReinforcementQuota") != scaled_int(PROF_ORIG["p2_quota"], rf): bad.append("P2 Kontingent %d" % ph[1].get("ReinforcementQuota"))
		if ph[1].get("MinionTotal") != PROF_ORIG["p2_minion_total"]: bad.append("P2 Helfer insgesamt %d" % ph[1].get("MinionTotal"))
		# laufende Werte = Phase 1 (beim Erscheinen übernommen)
		if not is_equal_approx(b.get("AimedInterval"), ph[0].get("AimedInterval")) or b.get("ProjectileDamage") != ph[0].get("ProjectileDamage"):
			bad.append("Phase 1 nicht übernommen")
		if b.get("PhaseEnemiesTotal") != ph[0].get("ReinforcementQuota"): bad.append("Kontingent-Anzeige %d" % b.get("PhaseEnemiesTotal"))
		check(bad.is_empty(), "Angriffe, Schaden, Tempo, Kontingent wie Formel (k = %d) %s" % [k, bad])
		# Original unverändert: neue Instanz der Szene hat die alten Werte, Phasen sind andere Objekte
		var fresh = load("res://scenes/enemies/professor.tscn").instantiate()
		var fph: Array = fresh.get("Phases")
		check(fresh.get("MaxHealth") == PROF_ORIG["hp"] and fph[2].get("EnterHealth") == PROF_ORIG["enter3"] \
			and is_equal_approx(fph[0].get("AimedInterval"), PROF_ORIG["p1_aimed"]) and fph[0].get("ProjectileDamage") == PROF_ORIG["p1_dmg"] \
			and fph[0].get("ReinforcementQuota") == PROF_ORIG["p1_quota"] and fph[1].get("GroundDamage") == PROF_ORIG["p2_ground"],
			"Original-Szene und Phasen unverändert (Leben %d, Phase 3 %d)" % [fresh.get("MaxHealth"), fph[2].get("EnterHealth")])
		if k > 0:
			check(ph[0] != fph[0] and ph[2] != fph[2], "Skalierter Boss hat eigene Kopien der Phasen")
		else:
			check(ph[0] == fph[0], "Runde 1: Phasen unverändert geteilt (keine Skalierung)")
		fresh.free()
	else:
		var want := "Zwischenprüfung Mathe"
		check(b.get("BossName") == want, "%s in %s" % [want, "Woche 5 (Semester)" if ebs_round <= 1 else "Woche 4 von Runde %d" % ebs_round])
		check(b.get("MaxHealth") == ZP_TABLE[ebs_round], "Leben %d (Tabelle %d)" % [b.get("MaxHealth"), ZP_TABLE[ebs_round]])
		if b.get("ContactDamage") != scaled_int(ZP_ORIG["contact"], dm): bad.append("Kontaktschaden %d" % b.get("ContactDamage"))
		if b.get("ProjectileDamage") != scaled_int(ZP_ORIG["dmg"], dm): bad.append("Geschoss %d" % b.get("ProjectileDamage"))
		if not is_equal_approx(b.get("AimedInterval"), ZP_ORIG["aimed"] * iv): bad.append("Salve %.3f" % b.get("AimedInterval"))
		if not is_equal_approx(b.get("SummonInterval"), ZP_ORIG["summon"] * iv): bad.append("Beschwörung %.3f" % b.get("SummonInterval"))
		if not is_equal_approx(b.get("Speed"), ZP_ORIG["speed"] * sp): bad.append("Tempo %.2f" % b.get("Speed"))
		if b.get("MinionTotal") != ZP_ORIG["minion_total"]: bad.append("Helfer insgesamt %d" % b.get("MinionTotal"))
		check(bad.is_empty(), "Angriffe, Schaden, Tempo wie Formel (k = %d) %s" % [k, bad])
		var fresh = load("res://scenes/enemies/midterm_exam.tscn").instantiate()
		check(fresh.get("MaxHealth") == ZP_ORIG["hp"] and fresh.get("ProjectileDamage") == ZP_ORIG["dmg"] and is_equal_approx(fresh.get("AimedInterval"), ZP_ORIG["aimed"]),
			"Original-Szene unverändert (Leben %d)" % fresh.get("MaxHealth"))
		fresh.free()
	return finish()

# ---------- Teilung des Hausaufgabenstapels ----------

const STACK_SCENE := "res://scenes/enemies/homework_stack.tscn"
const DEADLINE_SCENE := "res://scenes/enemies/deadline.tscn"
var tl_children := []    # über OffspringSpawned gemeldete neue Gegner
var tl_parents := []
var tl_died := 0         # Died der neuen Gegner
var tl_stack: Node2D
var tl_stack_pos := Vector2.ZERO
var tl_mark := 0.0
var tl_hp := 0
var tl_remaining := []
var tl_cleared := []
var tl_obstacle: Node2D

# Freie Stelle für Stapel (r 50) und Spieler daneben, in Richtung dir vom Spieler aus
func tl_place_pair(offset: Vector2) -> Vector2:
	var arena = get_first_node_in_group("arena")
	var b: Rect2 = arena.get("Bounds")
	for y in range(int(b.position.y) + 120, int(b.end.y) - 120, 40):
		for x in range(int(b.position.x) + 120, int(b.end.x) - 120, 40):
			var p := Vector2(x, y)
			if body_problem(p, 90.0) == "" and body_problem(p - offset, 60.0) == "" and path_clear_gd(p - offset, p, 60.0):
				return p
	return b.get_center()

func tl_new_stack(pos: Vector2, props := {}) -> Node2D:
	var st := spawn_enemy_at(STACK_SCENE, pos, props)
	st.set("DashInterval", 0.0) # kein Sturm im Test
	return st

# Prüft die neuen Gegner eines Stapels an "origin": Typ, frei, Abstand, Sichtlinie
func tl_check_children(kids: Array, origin: Vector2, label: String, exact_distance: bool):
	var bad := []
	for c in kids:
		if not is_instance_valid(c) or not c.is_inside_tree(): bad.append("nicht in der Szene"); continue
		var p: Vector2 = c.global_position
		var prob := body_problem(p, body_radius(c))
		if prob != "": bad.append("%s: %s" % [p.round(), prob])
		if not path_clear_gd(origin, p, body_radius(c)): bad.append("%s hinter Hindernis" % p.round())
		var d := p.distance_to(origin)
		if exact_distance and not is_equal_approx(d, 40.0): bad.append("Abstand %.1f" % d)
		if d > 50.0 + 40.0 * 2.0 + 1.0: bad.append("zu weit weg %.0f" % d)
	check(bad.is_empty(), "%s: ganzer Körper frei, vom Stapel aus erreichbar %s" % [label, bad])

func split_test() -> bool:
	match step:
		0:
			if t < 0.5: return false
			clear_obstacles()
			step = 1
		1:
			if t < 0.7: return false
			player.global_position = tl_place_pair(Vector2(300, 0)) - Vector2(300, 0)
			tl_stack = tl_new_stack(player.global_position + Vector2(300, 0))
			tl_mark = t
			step = 2
		2:
			if t < tl_mark + 0.1: return false # Stapel hat den Spieler gefunden (erster Physik-Schritt)
			tl_stack_pos = tl_stack.global_position
			var to_player := tl_stack_pos.direction_to(player.global_position)
			var died_stack := [0]
			tl_stack.connect("Died", func(_e): died_stack[0] += 1)
			tl_stack.call("TakeDamage", 100000)
			check(died_stack[0] == 1 and tl_children.size() == 2, "Stapel stirbt: Died einmal, sofort 2 neue Gegner gemeldet (%d)" % tl_children.size())
			check(tl_children.all(func(c): return not c.is_inside_tree()), "Neue Gegner kommen erst am Ende des Frames dazu (CallDeferred)")
			check(tl_parents.all(func(par): return par == tl_stack), "Signal OffspringSpawned nennt den Stapel als Elternteil")
			for c in tl_children: c.set("Speed", 0.0) # bis zur Prüfung der Stelle stehen lassen
			tl_mark = t
			step = 3
			set_meta("to_player", to_player)
		3:
			if t < tl_mark + 0.05: return false
			var kids := tl_children.filter(func(c): return is_instance_valid(c))
			var deadlines := kids.filter(func(c): return c.scene_file_path == DEADLINE_SCENE)
			var in_scene := 0
			for e in get_nodes_in_group("enemies"): if e.scene_file_path == DEADLINE_SCENE: in_scene += 1
			check(deadlines.size() == 2 and in_scene == 2 and count("enemies") == 2, "Genau 2 Deadlines in der Szene (%d, %d Gegner insgesamt)" % [in_scene, count("enemies")])
			tl_check_children(kids, tl_stack_pos, "Freie Fläche", true)
			var to_player: Vector2 = get_meta("to_player")
			var side := true
			for c in kids: if abs((c.global_position - tl_stack_pos).normalized().dot(to_player)) > 0.05: side = false
			check(side and kids.size() == 2 and kids[0].global_position.distance_to(kids[1].global_position) > 79.0,
				"Links und rechts vom Stapel, quer zur Richtung zum Spieler")
			# Werte der Woche wie normal gespawnte Gegner
			var spawner = main.get_node("EnemySpawner")
			var hm: float = spawner.get("HealthMultiplier")
			var base = load(DEADLINE_SCENE).instantiate()
			var want_hp: int = max(1, roundi(base.get("MaxHealth") * hm))
			var dm: float = spawner.get("DamageMultiplier")
			var want_dmg: int = max(1, roundi(base.get("ContactDamage") * dm))
			var ok_vals := kids.all(func(c): return c.get("MaxHealth") == want_hp and c.get("ContactDamage") == want_dmg)
			check(hm > 1.0 and dm > 1.0 and ok_vals, "Wochenwerte: Leben %d (Basis %d × %.2f), Kontaktschaden %d (Basis %d × %.2f)" % [kids[0].get("MaxHealth"), base.get("MaxHealth"), hm, kids[0].get("ContactDamage"), base.get("ContactDamage"), dm])
			base.free()
			check(kids.all(func(c): return is_equal_approx(c.get("XpMultiplier"), 0.5)), "XpMultiplier der neuen Gegner 0,5 (SplitXpMultiplier)")
			check(kids.all(func(c): return c.get("HasContactGrace") and c.modulate.a < 1.0), "Schutzzeit läuft, Gegner halb durchsichtig")
			# Schutz: direkt an den Spieler setzen, in 0,3 s kein Schaden, danach schon
			for c in kids: c.set("Speed", 220.0)
			for c in kids: c.global_position = player.global_position + Vector2(0, 45 if c == kids[0] else -45)
			tl_hp = player_hp()
			tl_mark = t
			step = 4
		4:
			if t < tl_mark + 0.3: return false
			check(player_hp() == tl_hp, "In den ersten 0,3 s kein Kontaktschaden (%d -> %d)" % [tl_hp, player_hp()])
			step = 5
		5:
			if t < tl_mark + 1.0: return false
			check(player_hp() < tl_hp, "Nach der Schutzzeit Kontaktschaden (%d -> %d)" % [tl_hp, player_hp()])
			check(tl_children.all(func(c): return is_instance_valid(c) and is_equal_approx(c.modulate.a, 1.0) and not c.get("HasContactGrace")), "Schutz vorbei, wieder voll sichtbar")
			for c in tl_children: if is_instance_valid(c): c.call("TakeDamage", 100000)
			tl_mark = t
			step = 6
		6:
			if t < tl_mark + 0.1: return false
			check(tl_died == 2 and tl_children.size() == 2 and count("enemies") == 0, "Neue Gegner lösen normal Died aus und teilen sich nicht weiter (%d Died, %d gemeldet)" % [tl_died, tl_children.size()])
			return finish()
	return false

# Stapel neben einem Hindernis und an der Arenawand: neue Gegner trotzdem frei und auf der Seite des Stapels
func split_wall_test() -> bool:
	match step:
		0:
			if t < 0.5: return false
			clear_obstacles()
			step = 1
		1:
			if t < 0.7: return false
			# eigenes Hindernis 52 px über dem Stapel: die Wunschstelle oben (40 px) liegt darin
			var pos := tl_place_pair(Vector2(300, 0))
			player.global_position = pos - Vector2(300, 0)
			tl_obstacle = StaticBody2D.new()
			tl_obstacle.add_to_group("obstacles")
			var cs := CollisionShape2D.new()
			var rect := RectangleShape2D.new(); rect.size = Vector2(260, 70)
			cs.shape = rect
			tl_obstacle.add_child(cs)
			main.add_child(tl_obstacle)
			tl_obstacle.global_position = pos + Vector2(0, -52 - 35)
			tl_stack = tl_new_stack(pos)
			tl_mark = t
			step = 2
		2:
			if t < tl_mark + 0.1: return false
			tl_stack_pos = tl_stack.global_position
			player.global_position = tl_stack_pos - Vector2(300, 0)
			tl_stack.call("TakeDamage", 100000)
			tl_mark = t
			step = 3
		3:
			if t < tl_mark + 0.05: return false
			var kids := tl_children.duplicate()
			check(kids.size() == 2, "Am Hindernis: 2 neue Gegner (%d)" % kids.size())
			tl_check_children(kids, tl_stack_pos, "Am Hindernis", false)
			var below := kids.all(func(c): return c.global_position.y > tl_stack_pos.y - 52.0 + body_radius(c) - 0.5)
			check(below, "Am Hindernis: beide auf der Seite des Stapels, nicht dahinter (%s)" % [kids.map(func(c): return c.global_position.round())])
			for c in kids: c.call("TakeDamage", 100000)
			tl_obstacle.queue_free()
			tl_children.clear()
			# Arenawand oben: Stapel direkt an der Wand, Spieler links daneben
			var b: Rect2 = get_first_node_in_group("arena").get("Bounds")
			var wall_pos := Vector2.ZERO
			for x in range(int(b.position.x) + 400, int(b.end.x) - 100, 40):
				var p := Vector2(x, b.position.y + 55)
				if body_problem(p, 50.0) == "" and body_problem(p - Vector2(300, 0), 40.0) == "" and path_clear_gd(p - Vector2(300, 0), p, 40.0):
					wall_pos = p; break
			check(wall_pos != Vector2.ZERO, "Freie Stelle an der Arenawand gefunden")
			player.global_position = wall_pos - Vector2(300, 0)
			tl_stack = tl_new_stack(wall_pos)
			tl_mark = t
			step = 4
		4:
			if t < tl_mark + 0.1: return false
			tl_stack_pos = tl_stack.global_position
			player.global_position = tl_stack_pos - Vector2(300, 0)
			tl_stack.call("TakeDamage", 100000)
			tl_mark = t
			step = 5
		5:
			if t < tl_mark + 0.05: return false
			check(tl_children.size() == 2, "An der Wand: 2 neue Gegner (%d)" % tl_children.size())
			tl_check_children(tl_children, tl_stack_pos, "An der Wand", false)
			return finish()
	return false

# Auflösen (Phasenwechsel, Semesterferien): keine Teilung
func split_dissolve_test() -> bool:
	match step:
		0:
			if t < 0.5: return false
			var pos := player.global_position + Vector2(300, 0)
			tl_stack = tl_new_stack(pos)
			tl_mark = t
			step = 1
		1:
			if t < tl_mark + 0.1: return false
			var died := [0]
			tl_stack.connect("Died", func(_e): died[0] += 1)
			set_meta("died", died)
			tl_stack.call("Dissolve", 0.4)
			tl_mark = t
			step = 2
		2:
			if t < tl_mark + 0.8: return false
			var died: Array = get_meta("died")
			check(not is_instance_valid(tl_stack), "Stapel ist aufgelöst")
			check(tl_children.is_empty() and count("enemies") == 0 and died[0] == 0, "Beim Auflösen keine Teilung und kein Died (%d gemeldet, %d Gegner)" % [tl_children.size(), count("enemies")])
			return finish()
	return false

# Woche mit 2 Stapeln: Gesamtzahl wächst, Kontingent bleibt, Woche endet erst nach den Deadlines
func split_week_test() -> bool:
	var wm = main.get_node("WaveManager")
	var spawner = main.get_node("EnemySpawner")
	var stacks := get_nodes_in_group("enemies").filter(func(e): return e.scene_file_path == STACK_SCENE)
	match step:
		0:
			if not spawner.get("QuotaReached") or stacks.size() < 2: return timed_out(15.0, "2 Stapel der Woche gespawnt")
			check(wm.get("WeekTotal") == 2 and tl_remaining == [2, 2], "Woche 9 mit 2 Stapeln: Anzeige 2 von 2 (%s)" % [tl_remaining])
			stacks[0].call("TakeDamage", 100000)
			check(wm.get("WeekTotal") == 4 and tl_remaining == [4, 4], "Sofort beim Tod: Gesamtzahl 4, noch 4 (Stapel zählt bis er weg ist) (%s)" % [tl_remaining])
			tl_mark = t
			step = 1
		1:
			if t < tl_mark + 0.1: return false
			check(tl_remaining == [3, 4], "Stapel weg: noch 3 von 4 (%s)" % [tl_remaining])
			check(spawner.get("SpawnQuota") == 2 and spawner.get("SpawnedCount") == 2, "Spawn-Kontingent unverändert 2 (%d/%d)" % [spawner.get("SpawnedCount"), spawner.get("SpawnQuota")])
			stacks[0].call("TakeDamage", 100000)
			tl_mark = t
			step = 2
		2:
			if t < tl_mark + 0.1: return false
			check(wm.get("WeekTotal") == 6 and tl_remaining == [4, 6], "Zweiter Stapel: noch 4 von 6 (%s)" % [tl_remaining])
			var kids := tl_children.filter(func(c): return is_instance_valid(c))
			for i in 3: kids[i].call("TakeDamage", 100000)
			tl_mark = t
			step = 3
		3:
			if t < tl_mark + 1.0: return false
			check(tl_cleared.is_empty() and tl_remaining == [1, 6] and not wm.get("InWeekBreak"), "1 Deadline übrig: Woche läuft weiter (%s, geschafft %s)" % [tl_remaining, tl_cleared])
			for c in tl_children: if is_instance_valid(c): c.call("TakeDamage", 100000)
			tl_mark = t
			step = 4
		4:
			if tl_cleared.is_empty():
				return timed_out(tl_mark + 2.0, "Woche endet nach der letzten Deadline")
			check(tl_cleared == [9] and tl_remaining == [0, 6], "Letzte Deadline besiegt: Woche 9 geschafft, Anzeige 0 von 6 (%s)" % [tl_remaining])
			return finish()
	return false

# SplitCount 0 = aus; abgespaltene Stapel teilen sich nicht weiter (keine Kette)
func split_off_test() -> bool:
	match step:
		0:
			if t < 0.5: return false
			tl_stack = tl_new_stack(player.global_position + Vector2(300, 0), {"SplitCount": 0})
			tl_mark = t
			step = 1
		1:
			if t < tl_mark + 0.1: return false
			tl_stack.call("TakeDamage", 100000)
			tl_mark = t
			step = 2
		2:
			if t < tl_mark + 0.1: return false
			check(tl_children.is_empty() and count("enemies") == 0, "SplitCount 0: keine Teilung (%d)" % tl_children.size())
			# Kette: Stapel teilt sich in Stapel, die dürfen sich nicht weiter teilen
			tl_stack = tl_new_stack(player.global_position + Vector2(300, 0), {"SplitScene": load(STACK_SCENE)})
			tl_mark = t
			step = 3
		3:
			if t < tl_mark + 0.1: return false
			tl_stack.call("TakeDamage", 100000)
			tl_mark = t
			step = 4
		4:
			if t < tl_mark + 0.1: return false
			var kids := tl_children.duplicate()
			check(kids.size() == 2 and kids.all(func(c): return c.scene_file_path == STACK_SCENE and c.get("IsSplitOffspring")), "Stapel als Gegnertyp: 2 abgespaltene Stapel")
			for c in kids: c.call("TakeDamage", 100000)
			tl_mark = t
			step = 5
		5:
			if t < tl_mark + 0.1: return false
			check(tl_children.size() == 2 and count("enemies") == 0, "Keine Kette: abgespaltene Stapel teilen sich nicht (%d gemeldet)" % tl_children.size())
			return finish()
	return false

# ---------- Boss-Hitbox und Stift (Abschnitt 48) ----------

const BH_SCENES := {"prof": "res://scenes/enemies/professor.tscn", "zp": "res://scenes/enemies/midterm_exam.tscn",
	"zpp": "res://scenes/enemies/midterm_programming.tscn"}
const PEN_SCENE := "res://scenes/Player/Weapons/Pen.tscn"
var bh_boss: Node2D
var bh_radius := 0.0
var bh_mark := 0.0
var bh_i := 0
var bh_hp := 0
var bh_hits := 0
var bh_pen: Node2D
var bh_pens := []
var bh_layer_bad := 0      # Frames, in denen Hitbox aus oder Ebene falsch war
var bh_dash_frames := 0    # Frames im Sturmangriff (mit geprüfter Hitbox)
var bh_info := []

func bh_shape() -> CollisionShape2D:
	return bh_boss.get_node("CollisionShape2D")

# Physik-Abfrage: trifft ein kleiner Kreis an pos den Boss? (Gegner-Ebene 3)
func bh_query(pos: Vector2) -> bool:
	var q := PhysicsShapeQueryParameters2D.new()
	var shape := CircleShape2D.new(); shape.radius = 1.5
	q.shape = shape
	q.transform = Transform2D(0, pos)
	q.collision_mask = 4
	for h in root.get_world_2d().direct_space_state.intersect_shape(q, 16):
		if h["collider"] == bh_boss: return true
	return false

# B: aus 16 Winkeln 3 px innerhalb treffen, 4 px außerhalb nicht
func bh_ring_check(label: String):
	var miss_in := 0
	var hit_out := 0
	for i in 16:
		var d := Vector2.from_angle(TAU * i / 16.0)
		if not bh_query(bh_boss.global_position + d * (bh_radius - 3.0)): miss_in += 1
		if bh_query(bh_boss.global_position + d * (bh_radius + 4.0)): hit_out += 1
	check(miss_in == 0 and hit_out == 0, "%s: Hitbox aus 16 Winkeln da (innen %d verfehlt, außen %d getroffen)" % [label, miss_in, hit_out])

# Jeden Frame: Hitbox an, Ebene stimmt; Sturmangriff zählen
func bh_watch():
	if not is_instance_valid(bh_boss): return
	if bh_shape().disabled or bh_boss.collision_layer != 4: bh_layer_bad += 1
	if bh_boss.velocity.length() > 400.0:
		bh_dash_frames += 1
		if bh_dash_frames == 3: bh_ring_check("Im Sturmangriff")

# Kleine Gegner (Helfer, Nachschub) sofort entfernen: der Stift soll den Boss als nächstes Ziel haben
func bh_clear_small():
	for e in get_nodes_in_group("enemies"):
		if not e.is_in_group("bosses"): e.queue_free()

# A: undurchsichtige Pixel des Bildes (Textur × scale) gegen den Kreis der Hitbox
func bh_image_check():
	var sprite: Sprite2D = bh_boss.get_node("Sprite2D")
	var img: Image = sprite.texture.get_image()
	if img.is_compressed(): img.decompress()
	var sc: Vector2 = sprite.scale
	var w := img.get_width(); var h := img.get_height()
	var opaque := 0; var inside := 0
	for y in range(0, h, 2):
		for x in range(0, w, 2):
			if img.get_pixel(x, y).a < 0.5: continue
			opaque += 1
			var p := (Vector2(x + 0.5, y + 0.5) - Vector2(w, h) / 2.0) * sc + sprite.position
			if p.length() <= bh_radius: inside += 1
	var circle := 0; var air := 0
	var step := 2.0
	var yy := -bh_radius
	while yy <= bh_radius:
		var xx := -bh_radius
		while xx <= bh_radius:
			var p := Vector2(xx, yy)
			if p.length() <= bh_radius:
				circle += 1
				var tp := (p - sprite.position) / sc + Vector2(w, h) / 2.0
				if tp.x < 0 or tp.y < 0 or tp.x >= w or tp.y >= h or img.get_pixelv(Vector2i(tp)).a < 0.5: air += 1
			xx += step
		yy += step
	var cov: float = 100.0 * inside / max(1, opaque)
	var air_pct: float = 100.0 * air / max(1, circle)
	print("[TREFFER] %s: Bild %dx%d × %.2f, Hitbox-Radius %.0f, %.1f %% des Bildes in der Hitbox, %.1f %% der Hitbox außerhalb" % [week_label(), w, h, sc.x, bh_radius, cov, air_pct])
	# Grenze 88 %: freigegebene Radien 84/125 = Kreis mit der Fläche des Bildes; an den echten Pixeln gemessen 88,8-89,4 %
	check(cov >= 88.0, "Bild in der Hitbox: %.1f %% (mindestens 88 %%)" % cov)
	check(air_pct <= 10.0, "Hitbox außerhalb des Bildes: %.1f %% (höchstens 10 %%)" % air_pct)

func week_label() -> String: return OS.get_cmdline_user_args()[1]

# Ein Stift-Träger: echte Waffe aus Pen.tscn an pos, schießt genau einmal (danach langer Cooldown)
func bh_new_pen(pos: Vector2, ultimate := false) -> Node2D:
	var pen: Node2D = load(PEN_SCENE).instantiate()
	main.add_child(pen)
	pen.global_position = pos
	if ultimate:
		for i in 3: pen.call("LevelUp")
		pen.call("ApplyUltimate")
	pen.set("IsActive", true)
	bh_pens.append(pen)
	return pen

func bh_pen_fired(pen: Node2D) -> bool:
	for c in pen.get_children():
		if c.get_script() != null and c.get_script().resource_path.ends_with("PenProjectile.cs"): return true
	return pen.get("IsActive") == false

func boss_hit_test() -> bool:
	bh_clear_small()
	bh_watch()
	match step:
		0:
			if t < 0.5: return false
			clear_obstacles()
			step = 1
		1:
			if t < 0.7: return false
			var pos := tl_place_pair(Vector2(500, 0))
			player.global_position = pos - Vector2(500, 0)
			bh_boss = spawn_enemy_at(BH_SCENES[week_label()], pos)
			bh_radius = bh_shape().shape.radius
			bh_mark = t
			step = 2
		2:
			if t < bh_mark + 0.2: return false
			bh_image_check()
			bh_ring_check("Beim Erscheinen")
			bh_i = 0
			step = 3
		3:
			# C: 16 Schüsse aus verschiedenen Winkeln, 220 px von der Boss-Mitte (in Reichweite 250)
			if bh_i >= 16:
				check(bh_hits == 16, "C: echter Stift aus 16 Winkeln trifft den Boss (%d von 16)" % bh_hits)
				bh_i = 0; bh_hits = 0
				step = 5
				return false
			var d := Vector2.from_angle(TAU * bh_i / 16.0)
			bh_hp = bh_boss.get("Health")
			bh_pen = bh_new_pen(bh_boss.global_position + d * 220.0)
			bh_mark = t
			step = 4
		4:
			if bh_pen.get("IsActive") and bh_pen_fired(bh_pen): bh_pen.set("Cooldown", 1000.0)
			if int(bh_boss.get("Health")) < bh_hp or t > bh_mark + 1.5:
				if int(bh_boss.get("Health")) < bh_hp: bh_hits += 1
				bh_pen.set("IsActive", false)
				bh_i += 1
				step = 3
		5:
			# D1 [INFO]: Rand 200 px weg, Mitte weiter als 250 (Reichweite bis zur Mitte gemessen)
			var d := Vector2.from_angle(TAU * bh_i / 8.0)
			bh_hp = bh_boss.get("Health")
			bh_pen = bh_new_pen(bh_boss.global_position + d * (bh_radius + 200.0))
			bh_mark = t
			step = 6
		6:
			if t < bh_mark + 1.2: return false
			if int(bh_boss.get("Health")) < bh_hp: bh_hits += 1
			bh_pen.set("IsActive", false)
			bh_i += 1
			if bh_i < 8:
				step = 5
				return false
			bh_info.append("D1 Reichweite bis zum Rand: %d von 8 Schüssen treffen (Rand 200 px, Mitte %.0f px; Philipp Fix 1)" % [bh_hits, bh_radius + 200.0])
			# D2 [INFO]: Durchschlag (Ultimate), Boss läuft seitlich mit 80 px/s, Abstand 250 zur Mitte
			bh_boss.process_mode = Node.PROCESS_MODE_DISABLED
			bh_i = 0; bh_hits = 0
			step = 7
		7:
			var d := Vector2.from_angle(TAU * bh_i / 8.0)
			bh_hp = bh_boss.get("Health")
			bh_pen = bh_new_pen(bh_boss.global_position + d * 250.0, true)
			set_meta("bh_side", d.orthogonal())
			set_meta("bh_last_t", t)
			bh_mark = t
			step = 8
		8:
			var side: Vector2 = get_meta("bh_side")
			bh_boss.global_position += side * 80.0 * (t - float(get_meta("bh_last_t", t)))
			set_meta("bh_last_t", t)
			if bh_pen.get("IsActive") and bh_pen_fired(bh_pen): bh_pen.set("Cooldown", 1000.0)
			if t < bh_mark + 1.0: return false
			if int(bh_boss.get("Health")) < bh_hp: bh_hits += 1
			bh_pen.set("IsActive", false)
			bh_i += 1
			if bh_i < 8:
				step = 7
				return false
			bh_info.append("D2 Durchschlag bei seitlich laufendem Boss: %d von 8 treffen (Philipp Fix 2)" % bh_hits)
			bh_boss.process_mode = Node.PROCESS_MODE_INHERIT
			step = 9
		9:
			# B in der Wechselpause (nur Professor) und im Sturmangriff
			if week_label() == "prof":
				bh_boss.call("TakeDamage", 100000) # endet an der Schwelle 66 %, Wechselpause beginnt
				check(bh_boss.get("IsTransitioning"), "Professor in der Wechselpause")
				bh_mark = t
				step = 10
			else:
				bh_mark = t
				step = 11
		10:
			if t < bh_mark + 0.1: return false
			if bh_boss.get("IsTransitioning"): bh_ring_check("In der Wechselpause")
			bh_mark = t
			step = 11
		11:
			# Sturmangriff abwarten (Programmieren und Professor Phase 2 stürmen, Mathe nicht)
			if bh_boss.get("IsTransitioning"): return false # Phase 2 übernimmt ihre Werte erst nach der Pause
			var dashes: bool = float(bh_boss.get("DashInterval")) > 0.0
			player.global_position = bh_boss.global_position + Vector2(260, 0).rotated(t)
			if dashes and bh_dash_frames < 3 and t < bh_mark + 25.0: return false
			if dashes:
				check(bh_dash_frames >= 3, "Sturmangriff beobachtet (%d Frames)" % bh_dash_frames)
			else:
				print("[INFO] %s stürmt nicht, kein Sturm-Check" % week_label())
			check(bh_layer_bad == 0, "Hitbox nie aus, Ebene immer 3 (%d Frames falsch)" % bh_layer_bad)
			for line in bh_info: print("[INFO] ", line)
			return finish()
	return false
