# Mensa-Test schlägt fehl: Bitte an Mert

Von: Philipp · Stand: 02.12.2026

Hi Mert, `AddXp`, `StealXp`, `Heal`, `RestoreShield` und `ApplySlow` sind jetzt drin (Story 010). Kisten, Loot, Automat, Essensausgabe, Müdigkeit und Trittbrettfahrer wirken damit.

## Was bei deinen Tests passiert

In `tests/headless/level_test.gd -- mensa` schlägt eine Prüfung fehl: „Neue Woche: wieder bereit und sofort ausgegeben (Spieler steht davor)“.

Der Test zieht 15 Leben ab, die Essensausgabe heilt 20. Der Spieler ist danach wieder voll und bekommt in der neuen Woche „Satt“. Das Spiel verhält sich richtig, bisher hatte das Heilen nur keine Wirkung.

## Vorschlag für den Fix

In `mensa_test`, Schritt 5, vor `emit_signal("WeekChanged", 10)` einfügen:

```gdscript
player.get_node("PlayerStats").call("TakeDamage", 40) # wieder verletzt
```

Ich habe das an einer Kopie geprüft, danach lief der Mensa-Test ohne Fehlschläge. Deine Datei habe ich nicht geändert.

## Außerdem

- Von deiner Suite habe ich 14 Läufe gestartet, nicht alle.
- `run_tests.sh` nutzt Mac-Pfade für Godot und den Spielstand. Unter Windows würde der Spielstand nicht gesichert.
- Weil Loot jetzt wirkt, wird das Spiel etwas leichter. Das Balancing schaue ich mir in Story 011 an und melde mich dafür wegen der Schwierigkeitskurve.
