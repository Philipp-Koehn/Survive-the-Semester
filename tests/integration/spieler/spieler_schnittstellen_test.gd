extends SceneTree
# Headless-Test Story 010: Schnittstellen des Spielers für Level und Gegner.
# Aufruf aus dem Projektordner (nach "dotnet build"):
#   Godot --headless --path . --quit-after 3000 -s res://tests/integration/spieler/spieler_schnittstellen_test.gd
# Ohne die Zeile "ERGEBNIS:" am Ende ist der Lauf nicht durchgelaufen und gilt als fehlgeschlagen.
# Mit "-- bild" (ohne --headless) wird zusätzlich ein Screenshot gespeichert.
# Achtung: Der Todes-Teil schreibt über MetaProgress Credits in den lokalen Spielstand.

const SCREENSHOT := "res://production/qa/evidence/story-010-loot.png"

var main: Node
var player: CharacterBody2D
var stats: Node
var xp: Node
var upgrades: Node
var xp_signals := 0
var checks := 0
var fails := 0


func _initialize() -> void:
	main = load("res://main.tscn").instantiate()
	# Keine Wellen und Spawns: nur die Gegner und Elemente, die der Test selbst setzt
	for n in ["WaveManager", "EnemySpawner"]:
		var node = main.get_node(n)
		main.remove_child(node)
		node.free()
	root.add_child(main)
	_run()


func _run() -> void:
	await _frames(5)
	player = main.get_node("PlayerController")
	stats = player.get_node("PlayerStats")
	xp = player.get_node("ExperienceSystem")
	upgrades = player.get_node("UpgradeManager")
	player.get_node("RunManager").set("LeaveDelay", 999.0)
	# Waffen aus: ein Zufallstreffer könnte den Trittbrettfahrer vor der Berührung besiegen
	player.get_node("WeaponInventory").process_mode = Node.PROCESS_MODE_DISABLED

	var missing := false
	for pair in [[xp, "AddXp"], [xp, "StealXp"], [stats, "Heal"], [stats, "RestoreShield"], [player, "ApplySlow"]]:
		var found: bool = pair[0].has_method(pair[1])
		_check("Methode %s vorhanden" % pair[1], found)
		missing = missing or not found
	if missing:
		_finish()
		return

	xp.connect("XpChanged", func(_a, _b, _c): xp_signals += 1)

	await _test_xp()
	_test_leben_und_schild()
	await _test_verlangsamung()
	await _test_level_elemente()
	if "bild" in OS.get_cmdline_user_args():
		await _screenshot()
	_test_nach_dem_tod()
	_finish()


func _test_xp() -> void:
	xp.call("AddXp", 50)
	_check("AddXp(50) gibt 50 XP", xp.get("Xp") == 50)
	xp.call("AddXp", 0)
	xp.call("AddXp", -5)
	_check("AddXp mit 0 oder negativ ändert nichts", xp.get("Xp") == 50)

	var signals_before := xp_signals
	_check("StealXp(20) gibt 20 zurück", xp.call("StealXp", 20) == 20)
	_check("StealXp zieht ab", xp.get("Xp") == 30)
	_check("StealXp löst XpChanged aus", xp_signals == signals_before + 1)
	_check("StealXp(1000) gibt nur den Rest zurück", xp.call("StealXp", 1000) == 30)
	_check("StealXp geht nie unter 0, kein Level-Verlust", xp.get("Xp") == 0 and xp.get("Level") == 1)
	_check("StealXp negativ ändert nichts", xp.call("StealXp", -10) == 0 and xp.get("Xp") == 0)

	var needed_1: int = xp.get("XpNeeded")
	var needed_2: int = needed_1 + int(xp.get("XpGrowthPerLevel"))
	xp.call("AddXp", needed_1 + needed_2 + 7)
	_check("AddXp über zwei Level: Level 3, Rest 7", xp.get("Level") == 3 and xp.get("Xp") == 7)
	var choices := await _choose_all()
	_check("Zwei Level-Ups werden nacheinander angeboten", choices == 2)


func _test_leben_und_schild() -> void:
	var max_health: int = stats.get("MaxHealth")
	var max_shield: int = stats.get("MaxShield")
	stats.call("TakeDamage", max_shield + 60)

	stats.call("Heal", 10)
	_check("Heal(10) füllt 10 Leben auf", stats.get("Health") == max_health - 50)
	stats.call("Heal", -20)
	_check("Heal negativ ändert nichts", stats.get("Health") == max_health - 50)
	stats.call("Heal", 100000)
	_check("Heal geht höchstens bis MaxHealth", stats.get("Health") == max_health)

	stats.call("RestoreShield", 10)
	_check("RestoreShield(10) füllt 10 Schild auf", stats.get("Shield") == 10)
	stats.call("RestoreShield", -5)
	_check("RestoreShield negativ ändert nichts", stats.get("Shield") == 10)
	stats.call("RestoreShield", 100000)
	_check("RestoreShield geht höchstens bis MaxShield", stats.get("Shield") == max_shield)


# 30 Physik-Frames = 0,5 s
func _test_verlangsamung() -> void:
	var speed: float = player.get("MoveSpeed")
	Input.action_press("move_right")
	await _frames(3)
	_check("Ohne Verlangsamung volles Tempo", is_equal_approx(player.velocity.x, speed))

	player.call("ApplySlow", 0.5, 0.5)
	await _frames(3)
	_check("ApplySlow(0,5) halbiert das Tempo", is_equal_approx(player.velocity.x, speed * 0.5))
	_check("MoveSpeed bleibt unverändert", is_equal_approx(player.get("MoveSpeed"), speed))

	player.call("ApplySlow", 0.8, 0.5)
	await _frames(3)
	_check("Der stärkste Faktor gilt, nichts stapelt sich", is_equal_approx(player.velocity.x, speed * 0.5))

	await _frames(18)
	player.call("ApplySlow", 0.5, 0.5)
	await _frames(20)
	_check("Erneuter Aufruf erneuert die Dauer", is_equal_approx(player.velocity.x, speed * 0.5))

	paused = true
	await _frames(60)
	paused = false
	await _frames(3)
	_check("Die Dauer steht während der Pause still", is_equal_approx(player.velocity.x, speed * 0.5))

	await _frames(30)
	_check("Nach Ablauf wieder volles Tempo", is_equal_approx(player.velocity.x, speed))

	player.call("ApplySlow", 0.8, 0.5)
	await _frames(3)
	_check("Nach Ablauf zählt der alte Faktor nicht mehr", is_equal_approx(player.velocity.x, speed * 0.8))
	await _frames(40)
	Input.action_release("move_right")
	await _frames(3)


# Merts echte Elemente und Gegner: erreichen sie die Methoden über PlayerBridge?
func _test_level_elemente() -> void:
	var max_health: int = stats.get("MaxHealth")
	var max_shield: int = stats.get("MaxShield")

	# Kiste: 50 XP und 15 Leben
	stats.call("TakeDamage", max_shield + 40)
	xp.call("StealXp", 100000)
	var chest = await _place("res://scripts/level/LootChest.cs", Vector2.ZERO)
	_check("Kiste gibt XP", xp.get("Xp") == 50)
	_check("Kiste heilt", stats.get("Health") == max_health - 25)
	chest.queue_free()

	# Essensausgabe: 20 Leben
	var counter = await _place("res://scripts/level/FoodCounter.cs", Vector2(0, 80))
	_check("Essensausgabe heilt", stats.get("Health") == max_health - 5)
	counter.queue_free()

	# Energy-Drink-Automat: 25 Schild
	var machine = await _place("res://scripts/level/EnergyDrinkMachine.cs", Vector2(70, 0))
	_check("Energy-Drink-Automat füllt Schild", stats.get("Shield") == mini(25, max_shield))
	machine.queue_free()
	await _frames(3)

	# Trittbrettfahrer: klaut XP, gibt sie beim Besiegen zurück
	xp.call("StealXp", 100000)
	xp.call("AddXp", 40)
	var rider = await _place("res://scenes/enemies/free_rider.tscn", Vector2(30, 0))
	_check("Trittbrettfahrer klaut 25 XP", xp.get("Xp") == 15)
	var before: int = xp.get("Xp")
	rider.call("TakeDamage", 100000)
	await _frames(3)
	_check("Besiegt gibt er die XP zurück (plus Kill-XP)", xp.get("Xp") >= before + 25)

	# Müdigkeit: bremst bei Berührung
	var tired = await _place("res://scenes/enemies/tiredness.tscn", Vector2(30, 0))
	tired.queue_free()
	Input.action_press("move_left")
	await _frames(3)
	_check("Müdigkeit bremst den Spieler", player.velocity.length() < player.get("MoveSpeed") * 0.75)
	Input.action_release("move_left")
	await _frames(150)


func _test_nach_dem_tod() -> void:
	stats.call("TakeDamage", 1000000)
	_check("Spieler ist tot", stats.get("IsDead"))
	var before_xp: int = xp.get("Xp")
	stats.call("Heal", 50)
	stats.call("RestoreShield", 50)
	xp.call("AddXp", 50)
	_check("Nach dem Tod kein Heilen und kein Schild", stats.get("Health") == 0 and stats.get("Shield") == 0)
	_check("Nach dem Tod keine XP", xp.get("Xp") == before_xp)
	_check("Nach dem Tod kein Klauen", xp.call("StealXp", 10) == 0 and xp.get("Xp") == before_xp)


func _screenshot() -> void:
	stats.call("TakeDamage", stats.get("MaxShield") + 40)
	var chest = await _place("res://scripts/level/LootChest.cs", Vector2.ZERO)
	await _frames(10)
	await RenderingServer.frame_post_draw
	var error := root.get_texture().get_image().save_png(SCREENSHOT)
	_check("Screenshot gespeichert", error == OK)
	chest.queue_free()


func _place(path: String, offset: Vector2) -> Node:
	var resource = load(path)
	var node: Node2D = resource.instantiate() if resource is PackedScene else resource.new()
	node.position = player.global_position + offset
	main.add_child(node)
	await _frames(5)
	await _choose_all()
	return node


# Wählt bei jeder angebotenen Level-Up-Auswahl die erste Option, gibt die Anzahl zurück
func _choose_all() -> int:
	var count := 0
	for i in 40:
		await physics_frame
		if upgrades.get("IsChoosing"):
			upgrades.call("Choose", 0)
			count += 1
	return count


func _frames(count: int) -> void:
	for i in count:
		await physics_frame


func _check(text: String, ok: bool) -> void:
	checks += 1
	if not ok:
		fails += 1
	print("[%s] %s" % ["OK" if ok else "FEHLER", text])


func _finish() -> void:
	print("ERGEBNIS: %d Prüfungen, %d Fehler" % [checks, fails])
	quit(1 if fails > 0 else 0)
