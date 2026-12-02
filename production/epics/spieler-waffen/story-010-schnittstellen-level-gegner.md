# Story 010: Schnittstellen für Level und Gegner (XP, Heilung, Schild, Verlangsamung)

> **Epic**: spieler-waffen
> **Status**: Complete
> **Layer**: Feature
> **Type**: Integration
> **Estimate**: M
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/game-brief.md`
**Requirement**: Anfrage von Mert, `docs/gegner-ki.md` Abschnitte 14, 15, 22, 33, 37 und 38

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Godot 4.7 (C#) | **Risk**: HIGH
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

`PlayerBridge` (Mert, `scripts/level/PlayerBridge.cs`) ruft diese Methoden nur auf, wenn es sie gibt. Solange sie fehlen, haben Kisten, Loot, Energy-Drink-Automat und Essensausgabe keine Wirkung, die Müdigkeit bremst nicht und der Trittbrettfahrer klaut nichts.

| Klasse | Signatur | Wofür |
|---|---|---|
| `ExperienceSystem` | `int StealXp(int amount)` | Trittbrettfahrer |
| `ExperienceSystem` | `void AddXp(int amount)` | Trittbrettfahrer (zurückgeben), Kiste, XP-Loot |
| `PlayerStats` | `void Heal(int amount)` | Kiste, Loot, Essensausgabe |
| `PlayerStats` | `void RestoreShield(int amount)` | Energy-Drink-Automat, Schild-Loot |
| `PlayerController` | `void ApplySlow(float factor, double duration)` | Müdigkeit |

---

## Acceptance Criteria

- [ ] Die fünf Methoden existieren mit genau diesen Namen und Signaturen, und `PlayerBridge` meldet keine Warnung „Schnittstelle fehlt“ mehr.
- [ ] `AddXp` fügt XP hinzu, inklusive Level-Ups (nacheinander angeboten wie bei Story 007) und `XpChanged`.
- [ ] `StealXp` zieht höchstens `amount` vom Fortschritt im aktuellen Level ab: nie unter 0, kein Level-Verlust, `XpChanged` wird ausgelöst, Rückgabe ist die wirklich abgezogene Menge.
- [ ] `Heal` füllt Leben höchstens bis `MaxHealth` auf.
- [ ] `RestoreShield` füllt Schild höchstens bis `MaxShield` auf.
- [ ] Nach dem Tod und bei `amount <= 0` ändern die vier Methoden nichts.
- [ ] `ApplySlow` setzt das Tempo für `duration` Sekunden auf den Anteil `factor` (0,5 = halb so schnell). Danach gilt wieder `MoveSpeed`.
- [ ] Mehrere Verlangsamungen stapeln sich nicht: Der stärkste Faktor gilt, die Dauer wird erneuert.
- [ ] Im Spiel geprüft: Kiste, Loot, Automat und Essensausgabe wirken, der Trittbrettfahrer klaut XP und gibt sie beim Besiegen zurück, die Müdigkeit bremst.

---

## Implementation Notes

- `MoveSpeed` bleibt unverändert, die Verlangsamung ist ein eigener Faktor in `PlayerController`.
- Die Verlangsamungs-Dauer läuft in `_PhysicsProcess`, damit sie während der Level-Up-Pause stillsteht.
- Die Level-Elemente zeigen ihren „+…“-Text selbst, im Spieler-Code ist dafür nichts nötig.
- Mengen und Dauer legen Merts Elemente fest (`[Export]`), sie werden hier nicht geändert.

---

## Out of Scope

- Änderungen in `scripts/level/` und `scripts/enemies/` (Mert).
- Anzeigen für Leben, Schild, XP oder Verlangsamung (Fabian).
- Wie viel XP, Leben und Schild die Elemente geben: Vorschläge gehören in Story 011.
- Sounds: Story 012.

---

## Files

- `scripts/Player/ExperienceSystem.cs`
- `scripts/Player/PlayerStats.cs`
- `scripts/Player/PlayerController.cs`
- `tests/integration/spieler/spieler_schnittstellen_test.gd` (neu)
- `production/qa/evidence/story-010-evidence.md` (neu)
- `production/qa/evidence/story-010-loot.png` (neu)

---

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above.*

---

## Test Evidence

*Governed by `qa.level`: at `qa.level: minimal` tests are waived (advisory).*

**Story Type**: Integration
**Required evidence**: `tests/integration/spieler/` oder dokumentierter Probelauf in `production/qa/evidence/`

**Status**: [x] Test und Screenshot vorhanden (`production/qa/evidence/story-010-evidence.md`), Probespielen bestätigt

---

## Dependencies

- Depends on: `production/epics/spieler-waffen/story-005-spieler-werte.md`, `production/epics/spieler-waffen/story-007-xp-level-system.md`
- Unlocks: `production/epics/spieler-waffen/story-011-balancing-durchgang-2.md` (Loot wirkt sich auf das Balancing aus)

---

## Completion Notes

**Completed**: 2026-12-02
**Criteria**: 9/9 passing (keine zurückgestellt)
**Deviations**: Nur Hinweise, keine außerhalb des Scopes. Merts Test `tests/headless/level_test.gd -- mensa` schlägt bei einer Prüfung fehl, weil er davon ausgeht, dass Heilen nichts bewirkt (Vorschlag an Mert in `production/qa/evidence/story-010-evidence.md`). Lose Pickups sind nicht einzeln automatisch getestet. Von Merts Suite liefen 14 Läufe, nicht alle.
**Test Evidence**: `tests/integration/spieler/spieler_schnittstellen_test.gd`, `production/qa/evidence/story-010-evidence.md`, `story-010-loot.png`; Probespielen vom Nutzer bestätigt
**Reviewed by**: self, no independent review
