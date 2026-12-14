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

### DD-002 – Niedliche, gut lesbare 3D-Prototypwelt
- Datum: 2026-12-14
- Status: Gültig
- Entscheidung: Die 3D-Prototypwelt erhält einen niedlichen, einfachen Low-Poly-Look. Gebäude, Einheiten, Bäume, Steine und Karte sollen sauber gestaltet und auf den ersten Blick lesbar sein. Territoriumsgrenzen sollen durch sichtbare Pfosten am Rand erkennbar sein.
- Betrifft: GDD §7.4, §16.1
- Ersetzt: Keine; konkretisiert DD-001 für die 3D-Welt.

### DD-001 – Lesbare Prototypvisualisierung
- Datum: 2026-12-14
- Status: Gültig
- Entscheidung: Die Prototypvisualisierung muss Einheiten, Ressourcen, Gebäude und baurelevante Zustände klar unterscheidbar darstellen.
- Begründung: Die aktuelle Darstellung ist schwer zu verstehen.
- Betrifft: GDD §6.2
- Ersetzt: Bisherige Annahme ohne ausdrückliche Lesbarkeitsanforderung
