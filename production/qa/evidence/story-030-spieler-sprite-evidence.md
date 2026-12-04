# Evidenz: Story 030 – Hauptcharakter-Grafik und Laufanimation

**Story:** `production/epics/spieler-waffen/story-030-spieler-sprite.md`
**Typ:** Visual/Feel
**Datum:** 2026-12-04
**Stand:** noch nicht committet, auf Basis von `49a3341` (Godot 4.7.2 Mono, Build ohne Fehler und Warnungen)

## Screenshots

Ordner `production/qa/evidence/story-030-spieler-sprite/`:

- `01-stehen*.png`: Standbild.
- `02-laufen-rechts-*.png`, `03-laufen-links-*.png`: Laufbilder 1 bis 4, nach links gespiegelt.
- `04-nach-loslassen-rechts-ausschnitt.png`: Standbild nach dem Loslassen.
- `05-kaffee*.png`, `07-koffeinschock-ausschnitt.png`: Kaffee-Ring, Dampf und Blitze um die Figur.
- `06-groessenvergleich.png`: Auswahl der Größe (gewählt: 2,0).

Die Aufnahmen zeigen `main.tscn` zu Beginn von Woche 1. Der Kaffee-Buff wurde im Aufnahme-Skript direkt ausgelöst.

## Im Spiel bestätigt (Philipp)

- [x] Laufbilder in richtiger Reihenfolge als Schleife, beim Loslassen sofort Standbild.
- [x] Links gespiegelt, rechts nicht, bei Hoch/Runter bleibt die Blickrichtung.
- [x] Animation steht in der Level-Up-Auswahl und in der Pause.
- [x] Tempo, Verlangsamung, Trefferfläche und Waffen wie vorher.

## Bekannt und so gewählt

Die Figur ist 52 × 116 Pixel groß, die Trefferfläche bleibt ein Kreis mit Radius 28. Die Breite passt, Kopf und Beine stehen über und nehmen keinen Schaden.

## Sign-off

- [x] Approved — Philipp, 2026-12-04
