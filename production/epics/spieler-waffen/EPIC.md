# Epic: spieler-waffen

> **Ziel**: Spielerbewegung, Waffen, Upgrades und Spieler-Werte als spielbare Basis (Kern-Prototyp).
> **Quelle**: `design/game-brief.md` (MVP-Punkte 1-6; Punkt 7, Wochen-Fortschritt, liegt bei Mert und existiert).
> **Bereich**: Philipp (Spieler, Steuerung, Waffen, Upgrades, Waffen-Balancing).

## Scope

Bewegung und Kamera, Startwaffe, bis zu 4 Waffen-Slots mit Wechsel, Upgrade-Auswahl pro Level (Level 4, dann Ultimate), Spieler-Werte (Leben, Schaden, Krit, Schild), Tod mit Rückkehr ins Hauptmenü.

## Stories

| # | Story | Type | Status | ADR |
|---|-------|------|--------|-----|
| 001 | Spielerbewegung und Kamera | Visual/Feel | Complete | N/A |
| 002 | Startwaffe mit Grundschaden | Logic | Complete | N/A |
| 003 | Waffen-Slots und Waffenwechsel | Logic | Complete | N/A |
| 004 | Upgrade-Auswahl pro Level | Logic | Complete | N/A |
| 005 | Spieler-Werte: Leben, Schaden, Schild, Krit | Logic | Complete | N/A |
| 006 | Tod und Rückkehr ins Hauptmenü | Integration | Complete | N/A |
| 007 | XP- und Level-System | Logic | Complete | N/A |
| 008 | Credits, dauerhafte Freischaltung und passive Upgrades | Logic | Complete | N/A |
| 009 | Balancing-Durchgang Waffen, Spielerwerte und Fortschritt | Config/Data | Complete | N/A |
| 010 | Schnittstellen für Level und Gegner (XP, Heilung, Schild, Verlangsamung) | Integration | Complete | N/A |
| 011 | Zweiter Balancing-Durchgang | Config/Data | Ready | N/A |
| 012 | Sounds im Spieler-Code aufrufen | Integration | Blocked (Tim) | N/A |
| 013 | Charakter rutscht am Spielanfang ohne Eingabe | Integration | Ready | N/A |

## Schnittstellen zu Kollegen (nur Vorschläge)

- Upgrade-Auswahl-Anzeige und HUD: Fabian (UI).
- Hauptmenü-Szene: Fabian.
- Gegner treffen über Group `"player"` und `TakeDamage(int)`: siehe `docs/gegner-ki.md`.
