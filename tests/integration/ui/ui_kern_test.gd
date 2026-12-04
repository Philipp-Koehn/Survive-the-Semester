extends SceneTree
# Test Story 021: Hauptmenü, HUD, Level-Up-Auswahl, Tod und Sieg.
# Aufruf aus dem Projektordner (nach "dotnet build"):
#   Godot --headless --path . --quit-after 6000 -s res://tests/integration/ui/ui_kern_test.gd
# Mit Screenshots (ohne --headless), Größe als Argument:
#   Godot --path . -s res://tests/integration/ui/ui_kern_test.gd -- bild 1920x1080
# Ohne die Zeile "ERGEBNIS:" am Ende ist der Lauf nicht durchgelaufen und gilt als fehlgeschlagen.
# Achtung: Die Läufe schreiben über MetaProgress Credits in den lokalen Spielstand.

const OUT := "res://production/qa/evidence/story-021-ui-kern/"
const MENU := "res://scenes/ui/hauptmenue.tscn"

var shots := false
var size_name := "1152x648"
var checks := 0
var fails := 0
var main: Node
var player: Node
var hud: Node


func _initialize() -> void:
	var args := OS.get_cmdline_user_args()
	shots = "bild" in args
	for a in args:
		if "x" in a:
			size_name = a
	var parts := size_name.split("x")
	if shots:
		DisplayServer.window_set_size(Vector2i(int(parts[0]), int(parts[1])))
	_run()


func _run() -> void:
	_check("Hauptszene ist das Menü", ProjectSettings.get_setting("application/run/main_scene") == MENU)
	await _test_menu()
	await _test_hud_und_level_up()
	await _test_niederlage()
	await _test_sieg()
	print("ERGEBNIS: %d Prüfungen, %d FAIL" % [checks, fails])
	quit(1 if fails > 0 else 0)


func _test_menu() -> void:
	change_scene_to_file(MENU)
	await _frames(10)
	var start: Button = current_scene.get_node("%StartButton")
	_check("Menü: Start hat den Fokus", start.has_focus())
	_check("Menü: Beenden vorhanden", current_scene.get_node("%QuitButton").text == "Beenden")
	await _shot("1-hauptmenue")
	_key(KEY_ENTER)
	await _frames(10)
	_check("Menü: Enter auf Start lädt das Spiel", current_scene.scene_file_path == "res://main.tscn")


func _load_game() -> void:
	change_scene_to_file("res://main.tscn")
	await _frames(20)
	main = current_scene
	player = main.get_node("PlayerController")
	hud = main.get_node("Hud")
	# Keine Treffer von außen und keine Zufalls-Kills während der Prüfungen
	main.get_node("EnemySpawner").process_mode = Node.PROCESS_MODE_DISABLED
	player.get_node("WeaponInventory").process_mode = Node.PROCESS_MODE_DISABLED
	for enemy in get_nodes_in_group("enemies"):
		enemy.queue_free()
	await _frames(3)


func _ui(name: String) -> Node:
	return hud.get_node("%" + name)


func _test_hud_und_level_up() -> void:
	await _load_game()
	var stats := player.get_node("PlayerStats")
	var xp := player.get_node("ExperienceSystem")
	var upgrades := player.get_node("UpgradeManager")

	stats.call("TakeDamage", 40)
	await _frames(2)
	_check("HUD: Schild nach 40 Schaden leer", _ui("ShieldBar").value == 0)
	_check("HUD: Leben 85/100", _ui("HealthValue").text == "85/100" and _ui("HealthBar").value == 85)
	xp.call("AddXp", 50)
	await _frames(2)
	_check("HUD: XP 50 auf Level 1", _ui("XpBar").value == 50 and _ui("LevelLabel").text == "Level 1")
	var week: int = main.get_node("WaveManager").get("CurrentWeek")
	_check("HUD: Woche stimmt mit dem WaveManager", week > 0 and _ui("WeekLabel").text == "Woche %d" % week)
	_check("HUD: Gegner-Anzeige", _ui("EnemiesLabel").text.begins_with("noch "))
	var slots := _ui("Slots")
	var content := slots.get_child(0).get_child(0)
	_check("HUD: Slot zeigt Stift als Text", slots.get_child_count() == 1 and "Stift" in content.get_child(1).text)
	_check("HUD: Slot zeigt das Stift-Icon", content.get_child(0).visible and content.get_child(0).texture != null)

	var inventory := player.get_node("WeaponInventory")
	inventory.call("TryAddWeapon", load("res://scenes/Player/Weapons/Calculator.tscn"))
	inventory.call("Select", 1)
	await _frames(3)
	_check("HUD: zweiter Slot ist aktiv hervorgehoben",
		slots.get_child(1).theme_type_variation == &"SlotActive" and slots.get_child(0).theme_type_variation == &"Slot")
	await _shot("2-hud")

	var panel := hud.get_node("Root/LevelUp")
	xp.call("AddXp", 100)
	await _frames(5)
	var cards := _ui("Cards")
	_check("Level-Up: Fenster offen, Spiel pausiert", panel.visible and paused)
	_check("Level-Up: eine Karte je Option", cards.get_child_count() == upgrades.get("Offered").size() if upgrades.get("Offered") != null else cards.get_child_count() > 0)
	await _shot("3-level-up")
	_key(KEY_1)
	await _frames(5)
	_check("Level-Up: Taste 1 wählt, Fenster zu, Spiel läuft", not panel.visible and not paused)

	xp.call("AddXp", 200)
	await _frames(5)
	_check("Level-Up: zweites Mal offen", panel.visible)
	_click(cards.get_child(0))
	await _frames(5)
	_check("Level-Up: Mausklick auf Karte wählt", not panel.visible and not paused)


func _test_niederlage() -> void:
	await _load_game()
	var end := hud.get_node("Root/End")
	player.get_node("PlayerStats").call("TakeDamage", 100000)
	await create_timer(1.5).timeout
	await _frames(3)
	_check("Tod: Screen sichtbar, Spiel pausiert", end.visible and paused)
	_check("Tod: Titel", _ui_end("EndTitle") == "Durchgefallen")
	_check("Tod: Level, Woche, Credits", "Level 1" in _ui_end("EndStats") and "Woche %d" % main.get_node("WaveManager").get("CurrentWeek") in _ui_end("EndStats") and "Credits" in _ui_end("EndStats"))
	_key(KEY_9)
	await _frames(3)
	_check("Tod: keine Level-Up-Auswahl mehr", paused and not hud.get_node("Root/LevelUp").visible)
	await _shot("4-niederlage")
	_ui("MenuButton").pressed.emit()
	await _frames(10)
	_check("Tod: Knopf führt ins Hauptmenü, Pause aufgehoben", current_scene.scene_file_path == MENU and not paused)


func _test_sieg() -> void:
	await _load_game()
	var end := hud.get_node("Root/End")
	var panel := hud.get_node("Root/LevelUp")
	# Offene Auswahl im Moment des Siegs muss verschwinden
	player.get_node("ExperienceSystem").call("AddXp", 150)
	await _frames(5)
	main.get_node("WaveManager").emit_signal("SemesterFinished")
	await create_timer(1.5).timeout
	await _frames(3)
	_check("Sieg: Screen sichtbar, Spiel pausiert", end.visible and paused)
	_check("Sieg: Titel", _ui_end("EndTitle") == "Bestanden!")
	_check("Sieg: offene Auswahl ist geschlossen", not panel.visible)
	_key(KEY_1)
	await _frames(3)
	_check("Sieg: Taste 1 hebt die Pause nicht auf", paused)
	await _shot("5-sieg")
	_ui("MenuButton").pressed.emit()
	await _frames(10)
	_check("Sieg: Knopf führt ins Hauptmenü", current_scene.scene_file_path == MENU and not paused)


func _ui_end(name: String) -> String:
	return hud.get_node("Root/End").find_child(name, true, false).text


func _key(code: Key) -> void:
	for pressed in [true, false]:
		var ev := InputEventKey.new()
		ev.physical_keycode = code
		ev.keycode = code
		ev.pressed = pressed
		Input.parse_input_event(ev)


func _click(control: Control) -> void:
	var pos := control.get_global_rect().get_center()
	for pressed in [true, false]:
		var ev := InputEventMouseButton.new()
		ev.button_index = MOUSE_BUTTON_LEFT
		ev.position = pos
		ev.global_position = pos
		ev.pressed = pressed
		root.push_input(ev, true)


func _frames(n: int) -> void:
	for i in n:
		await process_frame


func _shot(name: String) -> void:
	if not shots:
		return
	await _frames(5)
	await RenderingServer.frame_post_draw
	var dir := ProjectSettings.globalize_path(OUT)
	DirAccess.make_dir_recursive_absolute(dir)
	root.get_texture().get_image().save_png(dir + "%s-%s.png" % [name, size_name])


func _check(text: String, ok: bool) -> void:
	checks += 1
	if not ok:
		fails += 1
	print(("OK   " if ok else "FAIL ") + text)
