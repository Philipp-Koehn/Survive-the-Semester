# Story 011: Zweiter Balancing-Durchgang nach den Gegner- und Level-Änderungen

> **Epic**: spieler-waffen
> **Status**: Ready
> **Layer**: Feature
> **Type**: Config/Data
> **Estimate**: M
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/game-brief.md`
**Requirement**: Offene Punkte von Mert, `docs/gegner-ki.md` Abschnitte 21, 31, 32 und 40

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Godot 4.7 (C#) | **Risk**: HIGH
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

Was sich seit `design/balance-waffen.md` (Stand 16.11.) geändert hat:

- Wochen enden, wenn alle Gegner erledigt sind, nicht mehr nach 30 s. Gegner pro Woche: 20, 22, 24, 26, 28, 30, 34, 38, 44, 50, 60, 75, 90, 100.
- Die Schwierigkeitskurve (Intervall, Gruppe, Obergrenze, Leben, Gegnermix) steht in `data/Enemies/semester_balance.tres`. Gegner-Leben wächst über das Semester.
- Zwischenprüfungen in Woche 5 und 10 mit je 500 HP.
- Ein Endboss („Der Professor“) mit 3000 HP und drei Phasen statt mehrerer Prüfungs-Bosse.
- Neue Gegner: Müdigkeit (ab Woche 4) und Trittbrettfahrer (ab Woche 6).
- Dadurch 3 statt 5 Bosse pro Run: 200 XP weniger Boss-Bonus und 50 Credits weniger.

---

## Acceptance Criteria

- [ ] `design/balance-waffen.md` rechnet mit „feste Gegnerzahl pro Woche“ statt mit 30-s-Wochen (XP pro Woche, Level-Kurve, Spieldauer).
- [ ] Die Tabellen zu Spielerwerten gegen Gegnerschaden nutzen die aktuellen Gegner, Wochen und Boss-Werte.
- [ ] XP-Kurve und Boss-Bonus sind für 3 Bosse geprüft, das Ergebnis ist mit Begründung notiert.
- [ ] Credit-Formel und Preise sind für 3 Bosse geprüft, das Ergebnis ist mit Begründung notiert.
- [ ] Die Zeit zum Besiegen der Zwischenprüfungen und jeder Endboss-Phase ist für Stift und Taschenrechner berechnet und im Spiel geprüft, ebenso die Bossangriffe mit echtem Spieler.
- [ ] Die Startwerte der Schwierigkeitskurve sind mit Mert im Spiel abgestimmt.
- [ ] Jede Wertänderung ist mit „alt → neu“ und Begründung notiert.
- [ ] Ein Probelauf bis zum Endboss ist protokolliert (Dauer, Woche, Level, Tod oder Sieg).
- [ ] Ein Smoke-Check-Protokoll liegt unter `production/qa/smoke-[Datum].md`.

**Optional** (Anfrage von Mert, `docs/gegner-ki.md` Abschnitt 21):

- [ ] XP hängt zusätzlich vom Gegnertyp ab (Wert am Gegner, den `ExperienceSystem` ausliest). Braucht eine Änderung von Mert in den Gegner-Dateien.

---

## Implementation Notes

- Die Tabellen werden aus den Werten gerechnet, nicht geschätzt.
- Gegnerwerte, Schwierigkeitskurve und Bossphasen liegen bei Mert (`data/Enemies/`, `scenes/enemies/`). Vorschläge kommen als Liste ins Dokument, ohne Änderung an seinen Dateien.
- Für schnelle Testläufe gibt es `WaveManager.TestStartWeek` und `TestEnemyCountFactor`. Werte nach dem Test zurücksetzen.
- Testläufe schreiben über `MetaProgress` echte Credits in den lokalen Spielstand.

---

## Out of Scope

- Neue Waffen oder Mechaniken (siehe `design/balance-waffen.md` Abschnitt 7).
- Änderungen an Gegnerwerten, Wellen oder Level-Elementen.

---

## Files

- `design/balance-waffen.md`
- `scripts/Player/ExperienceSystem.cs` (nur Export-Werte)
- `scripts/Player/RunManager.cs` (nur Export-Werte)
- `data/Player/PassiveUpgrades.tres` (nur Werte)
- `scenes/Player/Weapons/*.tscn` (nur Werte)

---

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above.*

---

## Test Evidence

*Governed by `qa.level`: at `qa.level: minimal` tests are waived (advisory).*

**Story Type**: Config/Data
**Required evidence**: `production/qa/smoke-[Datum].md` (Smoke-Check, advisory)

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/spieler-waffen/story-010-schnittstellen-level-gegner.md`
- Unlocks: None
