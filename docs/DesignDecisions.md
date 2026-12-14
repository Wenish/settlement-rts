# Design Decisions

Zentrales Log aller festgelegten Game-Design- und Gameplay-Entscheidungen.
Die neueste Entscheidung steht oben. Entscheidungen werden nicht gelöscht, sondern
als `Superseded by DD-NNN` markiert.

Der jeweils gültige Stand wird zusätzlich in die GDD (`GameDesignDocument.md`)
oder in die zuständige Detail-Spezifikation übernommen.

## Format

```
### DD-NNN – <Titel>
- Datum: YYYY-MM-DD
- Status: Gültig | Superseded by DD-NNN
- Entscheidung: <was gilt>
- Begründung: <falls angegeben>
- Betrifft: GDD §x.y, <Spec-Datei>
- Ersetzt: <DD-NNN oder vorherige Annahme der GDD>
```

## Entscheidungen

### DD-001 – Lesbare Prototypvisualisierung
- Datum: 2026-12-14
- Status: Gültig
- Entscheidung: Die Prototypvisualisierung muss Einheiten, Ressourcen, Gebäude und baurelevante Zustände klar unterscheidbar darstellen.
- Begründung: Die aktuelle Darstellung ist schwer zu verstehen.
- Betrifft: GDD §6.2
- Ersetzt: Bisherige Annahme ohne ausdrückliche Lesbarkeitsanforderung
