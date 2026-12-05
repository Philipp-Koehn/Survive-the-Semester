extends SceneTree
# Test Story 016: Der Spieler trägt höchstens drei Waffen.
# Aufruf aus dem Projektordner (nach "dotnet build"):
#   Godot --headless --path . --quit-after 3000 -s res://tests/integration/spieler/waffen_slots_test.gd
# Mit Screenshots (ohne --headless):
#   Godot --path . -s res://tests/integration/spieler/waffen_slots_test.gd -- bild
# Ohne die Zeile "ERGEBNIS:" am Ende ist der Lauf nicht durchgelaufen und gilt als fehlgeschlagen.
# Der echte Spielstand wird nie angefasst: der Test nutzt ein eigenes MetaProgress mit eigener Datei unter user://test_saves/.

const OUT := "res://production/qa/evidence/story-016-drei-waffen-slots/"
const SAVE := "user://test_saves/waffen_slots.json"
const PEN := "res://scenes/Player/Weapons/Pen.tscn"
const CALCULATOR := "res://scenes/Player/Weapons/Calculator.tscn"
const LAPTOP := "res://scenes/Player/Weapons/Laptop.tscn"

var main: Node
var inventory: Node
var upgrades: Node
var shots := false
var checks := 0
var fails := 0


func _initialize() -> void:
	shots = "bild" in OS.get_cmdline_user_args()
	# Teststand mit dem Laptop als Startwaffe, vor dem ersten Zugriff des Spiels auf MetaProgress.Instance.
	# Der Skilltree des Laptops ist voll gekauft (Story 029), sonst wird keine Ultimate angeboten.
	DirAccess.make_dir_recursive_absolute(ProjectSettings.globalize_path(SAVE.get_base_dir()))
	_write(SAVE, '{"Credits":0,"UnlockedStarters":["%s"],"SelectedStarter":"%s","PassiveLevels":[0,0,0],"SkillTrees":{"%s":[0,0,0,0]}}' % [LAPTOP, LAPTOP, LAPTOP])
	var meta: RefCounted = load("res://scripts/Player/MetaProgress.cs").new()
	meta.call("Open", SAVE, null, null)
	meta.call("MakeCurrent")

	main = load("res://main.tscn").instantiate()
	# Keine Wellen und Spawns: der Test braucht keine Gegner
	for n in ["WaveManager", "EnemySpawner"]:
		var node = main.get_node(n)
		main.remove_child(node)
		node.free()
	root.add_child(main)
	_run()


func _finalize() -> void:
	DirAccess.remove_absolute(ProjectSettings.globalize_path(SAVE))
	DirAccess.remove_absolute(ProjectSettings.globalize_path(SAVE.get_base_dir()))


func _write(path: String, text: String) -> void:
	var f := FileAccess.open(path, FileAccess.WRITE)
	f.store_string(text)
	f.close()


func _run() -> void:
	await _frames(5)
	var player := main.get_node("PlayerController")
	inventory = player.get_node("WeaponInventory")
	upgrades = player.get_node("UpgradeManager")
	# Alle Kandidaten anbieten, damit die Prüfung nicht vom Zufall abhängt
	upgrades.set("OptionCount", 10)

	_check("Höchstens 3 Waffenplätze", inventory.get("MaxSlots") == 3)
	_check("Die gewählte Startwaffe (Laptop) liegt auf Platz 1", _paths() == [LAPTOP])

	# Zweimal der Stift: so bleibt der Taschenrechner unbesessen und könnte angeboten werden
	_check("Zweite Waffe passt", inventory.call("TryAddWeapon", load(PEN)))
	var cards := await _offer()
	_check("Mit 2 Waffen wird eine neue Waffe angeboten", _contains(cards, "Neue Waffe"))
	# Die erste Karte ohne neue Waffe wählen, damit ein Platz frei bleibt (die Reihenfolge der Karten ist zufällig)
	var pick := cards.find_custom(func(text): return not "Neue Waffe" in text)
	_check("Mit 2 Waffen wird auch ein Level angeboten", pick >= 0)
	upgrades.call("Choose", pick)
	_check("Die Auswahl einer Karte schließt das Level-Up", not upgrades.get("IsChoosing"))

	_check("Dritte Waffe passt", inventory.call("TryAddWeapon", load(PEN)))
	_check("Vierte Waffe wird abgelehnt", not inventory.call("TryAddWeapon", load(CALCULATOR)))
	_check("Es bleiben 3 Waffen", inventory.get("Count") == 3)

	var weapons: Array = _weapons()
	while not weapons[0].get("IsMaxLevel"):
		weapons[0].call("LevelUp")
	cards = await _offer()
	_check("Mit 3 Waffen keine neue Waffe", not cards.is_empty() and not _contains(cards, "Neue Waffe"))
	_check("Waffen-Level wird weiter angeboten", _contains(cards, "Level 1 -> 2"))
	_check("Ultimate wird weiter angeboten", _contains(cards, "Ultimatives Upgrade"))
	if shots:
		await _screenshot("2-level-up-mit-3-waffen.png")

	var active: int = inventory.get("ActiveIndex")
	await _press_key(KEY_3)
	_check("Taste 3 wählt im Level-Up und schließt die Auswahl", not upgrades.get("IsChoosing"))
	_check("Die Wahl im Level-Up wechselt keine Waffe", inventory.get("ActiveIndex") == active)

	for i in [2, 1, 0]:
		await _press_key([KEY_1, KEY_2, KEY_3][i])
		_check("Taste %d wählt Platz %d" % [i + 1, i + 1], inventory.get("ActiveIndex") == i)
	await _press_key(KEY_2)
	await _press_key(KEY_4)
	_check("Taste 4 wechselt keine Waffe", inventory.get("ActiveIndex") == 1)
	_check("Die Eingabe weapon_4 gibt es nicht mehr", not InputMap.has_action("weapon_4"))

	await _press_key(KEY_1)
	var forward := []
	for i in 3:
		await _wheel(MOUSE_BUTTON_WHEEL_UP)
		forward.append(inventory.get("ActiveIndex"))
	_check("Mausrad vorwärts geht durch genau 3 Plätze", forward == [1, 2, 0])
	var back := []
	for i in 3:
		await _wheel(MOUSE_BUTTON_WHEEL_DOWN)
		back.append(inventory.get("ActiveIndex"))
	_check("Mausrad rückwärts geht durch genau 3 Plätze", back == [2, 1, 0])

	if shots:
		await _screenshot("1-hud-mit-3-waffen.png")
	_finish()


func _weapons() -> Array:
	return inventory.get_children().filter(func(c): return not c.is_queued_for_deletion())


func _paths() -> Array:
	return _weapons().map(func(c): return c.scene_file_path)


# Öffnet ein Level-Up und gibt die Texte der angezeigten Karten zurück
func _offer() -> Array:
	upgrades.call("TriggerLevelUp")
	await _frames(3)
	var box := main.find_child("Cards", true, false)
	return box.get_children().map(func(c): return c.text)


func _contains(cards: Array, part: String) -> bool:
	return cards.any(func(text): return part in text)


func _press_key(key: Key) -> void:
	for pressed in [true, false]:
		var event := InputEventKey.new()
		event.physical_keycode = key
		event.pressed = pressed
		Input.parse_input_event(event)
		await _frames(2)


func _wheel(button: MouseButton) -> void:
	for pressed in [true, false]:
		var event := InputEventMouseButton.new()
		event.button_index = button
		event.pressed = pressed
		event.position = root.get_visible_rect().size / 2.0
		Input.parse_input_event(event)
		await _frames(2)


func _screenshot(file: String) -> void:
	DirAccess.make_dir_recursive_absolute(OUT)
	await _frames(10)
	await RenderingServer.frame_post_draw
	var error := root.get_texture().get_image().save_png(OUT + file)
	_check("Screenshot %s gespeichert" % file, error == OK)


func _frames(count: int) -> void:
	for i in count:
		await process_frame
		await physics_frame


func _check(text: String, ok: bool) -> void:
	checks += 1
	if not ok:
		fails += 1
	print("[%s] %s" % ["OK" if ok else "FEHLER", text])


func _finish() -> void:
	print("ERGEBNIS: %d Prüfungen, %d Fehler" % [checks, fails])
	quit(1 if fails > 0 else 0)
