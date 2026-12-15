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

### DD-007 – Tastenbelegung im Spiel
- Datum: 2026-12-15
- Status: Gültig
- Entscheidung: Zifferntasten 1–9 wählen Kontrollgruppen, Strg+1–9 legt sie fest. Baukategorien liegen auf Q, W, E, R, T, Y, U, I, O, die Gebäude der offenen Kategorie auf A, S, D, F, G, H, J. Ist eine Armee gewählt, gelten M, A, S, H, P, F für Move, Attack, Stop, Hold, Patrol, Follow; bei einem Priester Q bis T für die Gebete; bei einem Gebäude P (Pause) und Entf (Abreissen). Shift reiht Befehle ein, R dreht die Bauvorschau, Alt+Klick setzt einen Ping. F1 öffnet das Wirtschaftsfenster, F2 das Militärfenster, Enter den Chat, Esc bricht ab bzw. öffnet das Pausenmenü. Alle Tasten sind frei belegbar.
- Begründung: Von Claude im Auftrag des Nutzers entschieden. Die vorherige Belegung hatte Konflikte (1–9 doppelt für Kategorien und Kontrollgruppen, M und E doppelt). Kontrollgruppen auf den Zifferntasten sind für schnelles Micro am wichtigsten; das Q/A-Raster lässt sich blind greifen.
- Betrifft: GDD §17.3, §17.7
- Ersetzt: Tastenbelegung aus DD-004

### DD-006 – Schneller Weg in die nächste Runde
- Datum: 2026-12-15
- Status: Gültig
- Entscheidung: „Play“ im Hauptmenü startet ohne weitere Schritte eine Partie gegen die KI mit den zuletzt verwendeten Einstellungen. Der Ergebnis-Screen hat „Play Again“ als Hauptaktion (gleiche Einstellungen bzw. gleiche Lobby), daneben „Back to Lobby“ und „Main Menu“. Jeder Spieler erhält dort eine Auszeichnung (z. B. Bester Baumeister, Grösste Armee, Fleissigste Träger), und neue persönliche Bestwerte werden hervorgehoben. Engpass- und Fehlerhinweise im Spiel bieten wo möglich eine direkte Lösung mit einem Klick (z. B. „Build Mill“).
- Begründung: Vom Nutzer an Claude delegiert mit dem Ziel, dass das Spiel möglichst viel Spass macht und Spieler eine weitere Runde spielen wollen.
- Betrifft: GDD §11.7, §17.1, §17.7
- Ersetzt: Keine

### DD-005 – Gebete der Priester (erste Version)
- Datum: 2026-12-15
- Status: Gültig
- Entscheidung: Priester wirken fünf Gebete, je eines pro Fähigkeitskategorie aus GDD §10.3. Werte sind vorläufige Balancing-Startwerte.

  | Gebet | Kategorie | Wirkung | Mana | Abklingzeit |
  |---|---|---|---|---|
  | Heal | Heilung | Heilt Einheiten im Bereich um 40 Lebenspunkte | 10 | 20 s |
  | Blessing | Wirtschaft | Gebäude im Bereich produzieren 60 s lang 50 % schneller | 20 | 90 s |
  | Transmute | Rohstoffe | Verwandelt einen Steinvorrat im Bereich in Eisenerz | 25 | 120 s |
  | Growth | Umgebung | Bäume und Felder im Bereich wachsen sofort aus | 15 | 60 s |
  | Courage | Militär | Eigene Soldaten im Bereich verursachen 20 s lang 25 % mehr Schaden | 20 | 60 s |
- Begründung: Vom Nutzer an Claude delegiert. Jedes Gebet hat eine sofort sichtbare Wirkung und lohnt Mana-Produktion.
- Betrifft: GDD §10.3, §23 (Religion System Scope)
- Ersetzt: Keine

### DD-004 – Aufbau des Ingame-HUD
- Datum: 2026-12-15
- Status: Gültig (Tastenbelegung superseded by DD-007)
- Entscheidung: Ressourcenleiste oben (Waren, Bevölkerung, freie Siedler, Spielzeit, Buttons für Wirtschaft, Militär, Chat, Menü). Minimap unten links. Unten in der Mitte ein Kontextpanel: ohne Auswahl das Baumenü, sonst Infos und Befehle zur Auswahl. Siedler-Übersicht unten rechts, Benachrichtigungen oben rechts. Grosse Werkzeuge öffnen als Fenster mit Tabs (Wirtschaft: Goods, Chains, Distribution, Tools, Workers, Storage; Militär). Das Baumenü hat neun Kategorien mit Zifferntasten 1–9: Housing (Residences), Wood (Woodcutter, Forester, Sawmill), Stone (Stonecutter, Stone Mine), Food (Fisher, Grain Farm, Mill, Bakery, Waterworks, Livestock Farm, Slaughterhouse), Mining (Coal, Iron, Gold Mine, Iron Smelter, Gold Smelter), Crafts (Tool Smith, Weapon Smith), Military (Barracks, Small Tower, Large Tower, Castle, Lookout Tower, Medical Building), Temple (Winery, Small Temple, Large Temple), Logistics (Storage Building). Gebäude im Menü haben Tasten Q bis U. Die Titelschrift ist Fraunces.
- Begründung: Vom Nutzer an Claude delegiert mit dem Ziel maximalen Spielspasses. Das HUD lässt die Welt frei und zeigt nur Details zur aktuellen Auswahl.
- Betrifft: GDD §17.3
- Ersetzt: Keine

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
