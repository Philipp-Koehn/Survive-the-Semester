# Story 013: Charakter rutscht am Spielanfang ohne Eingabe

> **Epic**: spieler-waffen
> **Status**: Ready
> **Layer**: Core
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/game-brief.md`
**Requirement**: Fehler aus `production/qa/smoke-2026-11-16.md`: „Nur am Anfang vom Spiel bewegt sich der Charakter ganz leicht, wenn man nichts drückt.“ Verletzt das Kriterium aus Story 001 („Spieler stoppt im selben Frame, in dem keine Taste gedrückt ist“).

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Godot 4.7 (C#) | **Risk**: HIGH
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

---

## Acceptance Criteria

- [ ] Der Fehler ist mit dem aktuellen Stand nachgestellt, oder es ist protokolliert, dass er nicht mehr auftritt.
- [ ] Die Ursache ist benannt und belegt (z. B. Position und `Velocity` in den ersten Sekunden geloggt).
- [ ] Ohne Eingabe bleibt der Spieler vom Start an auf (0, 0), solange ihn nichts berührt.
- [ ] Bewegung mit WASD und Pfeiltasten ist unverändert.
- [ ] Liegt die Ursache bei Gegnern oder Level, geht ein Vorschlag an Mert statt einer eigenen Änderung.

---

## Implementation Notes

- Noch nicht untersucht.
- Die `move_*`-Aktionen in `project.godot` haben nur Tastatur-Ereignisse. Stick-Drift über diese Aktionen scheidet damit aus.
- Zu prüfen: Gegner, die den Spieler beim Spawn anschieben, und Überschneidungen mit Hindernissen oder Wänden beim Start (`MoveAndSlide` schiebt dann heraus). Die Arena hat sich seit dem Smoke-Check geändert.

---

## Out of Scope

- Neue Bewegungsmechaniken, Verlangsamung (Story 010).

---

## Files

- `scripts/Player/PlayerController.cs`
- `scenes/Player/PlayerController.tscn`

---

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above.*

---

## Test Evidence

*Governed by `qa.level`: at `qa.level: minimal` tests are waived (advisory).*

**Story Type**: Integration
**Required evidence**: dokumentierter Probelauf mit Log in `production/qa/evidence/`

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: `production/epics/spieler-waffen/story-001-spielerbewegung-kamera.md`
- Unlocks: None
