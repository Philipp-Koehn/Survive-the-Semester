# Story 012: Sounds im Spieler-Code aufrufen

> **Epic**: spieler-waffen
> **Status**: Blocked (Sound-Dateien und Einträge von Tim fehlen)
> **Layer**: Presentation
> **Type**: Integration
> **Estimate**: S
> **Manifest Version**: N/A (minimal — no control manifest)
> **Last Updated**: 2026-12-02

## Context

**GDD**: `design/game-brief.md`
**Requirement**: Vorgabe von Tim, Kommentare in `scripts/audio/SoundManager.cs`: Der Spieler-Bereich ruft seine Sounds selbst mit `SoundManager.Play("...")` auf.

**ADR Governing Implementation**: N/A (minimal — no ADRs)
**ADR Decision Summary**: N/A (minimal — no ADRs)
**ADR Version**: N/A (minimal — no ADRs)

**Engine**: Godot 4.7 (C#) | **Risk**: HIGH
**Engine Notes**: none (no ADR engine-compatibility analysis at minimal)

**Control Manifest Rules (this layer)**: N/A (minimal — no control manifest)

Namen, die Tim vorbereitet hat (alle noch auskommentiert, die Dateien gibt es noch nicht):

| Name | Vorgesehene Datei | Auslöser im Spieler-Code |
|---|---|---|
| `xp` | `assets/sounds/player/xp.ogg` | XP erhalten |
| `level_up` | `assets/sounds/player/level_up.ogg` | Level-Up |
| `schaden` | `assets/sounds/player/schaden.ogg` | Spieler getroffen |
| `kaffee` | `assets/sounds/weapons/kaffee.ogg` | Waffen-Sound (Beispiel, Zuordnung offen) |

---

## Acceptance Criteria

- [ ] XP, Level-Up und Treffer am Spieler spielen ihren Sound.
- [ ] Mit Tim ist geklärt, welche Waffen welchen Sound bekommen. Die geklärten Waffen-Sounds spielen beim Angriff.
- [ ] Ein noch fehlender Sound erzeugt keine Fehlermeldung in der Konsole.
- [ ] Häufige Sounds (XP, Waffen) stören beim Spielen nicht. Mit Tim im Spiel abgehört.

---

## Implementation Notes

- `SoundManager.Play` gibt für einen nicht eingetragenen Namen `GD.PrintErr` aus. Aufrufe erst einbauen, wenn Tim die Einträge angelegt hat, oder Tim bitten, eine öffentliche Methode anzubieten, die fehlende Sounds still überspringt.
- Derselbe Sound spielt höchstens alle 50 ms, mehrere Kills im selben Moment sind also abgefangen.
- Gegner-, Boss- und Semester-Sounds spielen automatisch, dafür ist nichts zu tun.

---

## Out of Scope

- Sound-Dateien, Lautstärken und Änderungen an `SoundManager.cs` (Tim).
- Sounds für Level-Elemente und Bossphasen (Tim und Mert).

---

## Files

- `scripts/Player/ExperienceSystem.cs`
- `scripts/Player/PlayerStats.cs`
- `scripts/Player/Weapons/Weapon.cs`

---

## QA Test Cases

*N/A — no qa-lead specs at this tier; implement against the Acceptance Criteria above.*

---

## Test Evidence

*Governed by `qa.level`: at `qa.level: minimal` tests are waived (advisory).*

**Story Type**: Integration
**Required evidence**: dokumentierter Probelauf in `production/qa/evidence/`

**Status**: [ ] Not yet created

---

## Dependencies

- Depends on: Sound-Dateien und `Eintragen(...)`-Zeilen von Tim
- Unlocks: None
