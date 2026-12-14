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

### DD-003 – Stil der Menü-Oberfläche
- Datum: 2026-12-15
- Status: Gültig
- Entscheidung: Die UI wirkt handgemacht und passt zur niedlichen römischen Welt: Pergament-Panels mit Rahmen, Titelbänder, Wappenschilde in Spielerfarbe. Titel-Schrift soll erwachsen und trotzdem charmant sein (aktuell Fraunces, Fliesstext Nunito); Cinzel wird nicht verwendet. Keine typischen KI-Designmuster (farbige Randstreifen an Karten, Akzent-Rahmen, gesperrte Grossbuchstaben-Labels) und keine KI-typischen Zeichen in Texten (Gedankenstriche, Mittelpunkte, Auslassungspunkte, Pfeile, Emojis). So wenig Text wie möglich.
- Begründung: Die Oberfläche soll aussehen, als wäre sie von einem Menschen mit Liebe gemacht.
- Betrifft: GDD §17
- Ersetzt: Keine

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
