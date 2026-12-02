# Nachweis Story 010: Schnittstellen für Level und Gegner

Stand: 02.12.2026, Godot 4.7.2 (C#), noch nicht committet.

## Automatischer Test

`tests/integration/spieler/spieler_schnittstellen_test.gd`

- Gegen den alten Code: 5 Prüfungen, 5 Fehler (alle Methoden fehlen).
- Mit den Änderungen, headless: 3 Läufe mit je 40 Prüfungen, 0 Fehler.
- Im Fenster mit Screenshot: 41 Prüfungen, 0 Fehler.
- Build: 0 Warnungen, 0 Fehler. Das Spiel startet ohne „Schnittstelle fehlt“.

Der Test nutzt Merts echte Kiste, Essensausgabe, Energy-Drink-Automat, Trittbrettfahrer und Müdigkeit. Lose Pickups sind nicht einzeln geprüft, sie nutzen dieselben Methoden.

## Screenshot

`story-010-loot.png`: geöffnete Kiste mit „+15 Leben“ und „+50 XP“.

## Merts Headless-Tests

14 Läufe (Gänge, Mensa, Wochenende, Items, Spender, Dauerläufe Woche 6 und 9). Nicht die ganze Suite.

**1 Fehlschlag**, in `tests/headless/level_test.gd -- mensa`: „Neue Woche: wieder bereit und sofort ausgegeben“. Der Test zieht 15 Leben ab, die Essensausgabe heilt 20, der Spieler ist also wieder voll und bekommt in der neuen Woche zu Recht „Satt“. Bisher hatte das Heilen keine Wirkung.

**Vorschlag an Mert** (an einer Kopie geprüft, danach 0 Fehlschläge): in `mensa_test`, Schritt 5, vor `emit_signal("WeekChanged", 10)` einfügen:

```gdscript
player.get_node("PlayerStats").call("TakeDamage", 40) # wieder verletzt
```

## Selbst spielen (am 02.12.2026 vom Nutzer bestätigt: „Ja, passt“)

- [x] Kiste im Seminarraum (Woche 1) öffnen: XP und Leben steigen.
- [x] Energy-Drink-Automat mit angeschlagenem Schild berühren: Schild steigt.
- [x] Ab Woche 4: Die Müdigkeit bremst spürbar, danach wieder volles Tempo.
- [x] Ab Woche 6: Der Trittbrettfahrer klaut XP und gibt sie beim Besiegen zurück.
- [x] Ab Woche 9: Die Essensausgabe heilt.

Zum direkten Starten einer Woche: `TestStartWeek` am `WaveManager` setzen, danach zurück auf 1.
