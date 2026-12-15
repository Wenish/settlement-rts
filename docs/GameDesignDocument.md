
# Settlement RTS – Game Design Document

| Property | Value |
|---|---|
| Project | Settlement RTS |
| Studio | Voxel Core Lab GmbH |
| Version | 0.5 |
| Status | Initial Game Design |
| Genre | Settlement Building / Real-Time Strategy |
| Platform | PC |
| Distribution | Steam |
| Game Engine | Godot 4 |

---

# 1. Game Overview

## 1.1 Game Vision

Settlement RTS ist ein klassisches wirtschaftsorientiertes
Aufbau-Strategiespiel mit modernen Echtzeitstrategie-Mechaniken.

Der Spieler übernimmt die Kontrolle über eine kleine Siedlung
und entwickelt diese durch Rohstoffgewinnung, komplexe
Produktionsketten, Bevölkerungswachstum und territoriale
Expansion zu einer mächtigen Zivilisation.

Eine funktionierende Wirtschaft bildet die Grundlage für
militärischen Erfolg.

Im Vordergrund stehen eine lebendige Wirtschaftssimulation,
strategische Entscheidungen, langfristige Planung und
reaktionsschnelle militärische Einheitensteuerung.

Das Spiel verbindet den gemütlichen und komplexen
Siedlungsaufbau klassischer Aufbaustrategiespiele mit
der präzisen und responsiven Steuerung moderner RTS-Spiele.

## 1.2 Game References

### The Settlers IV (2001)

Primäre Referenz für:

- Wirtschaftssimulation
- Produktionsketten
- Physischer Warentransport
- Bevölkerungsmanagement
- Autonome zivile Einheiten
- Gebäudebau
- Territoriale Expansion
- Römisches Volk
- Zusammenhang zwischen Wirtschaft und Militär

### Age of Empires II

Primäre Referenz für:

- Einheitensteuerung
- Responsiveness
- Gruppenauswahl
- Militärisches Micro-Management
- Befehlsverarbeitung
- Kontrollgruppen
- Kampfdynamik
- Bewegungsverhalten
- Multiplayer-Skirmish

Die Referenzen dienen als Orientierung für das Game Design.
Das Spiel erhält eine eigenständige visuelle Identität,
eigene Assets und eine eigene Marke.

## 1.3 Game Properties

| Property | Value |
|---|---|
| Genre | Economy-driven RTS |
| Setting | Antike |
| Perspective | Isometrisch / 2.5D oder 3D |
| Playable Factions | 1 |
| Initial Faction | Romans |
| Game Modes | Skirmish |
| Singleplayer | Yes |
| Online Multiplayer | Yes |
| Cooperative Multiplayer | Yes |
| AI Opponents | Yes |
| Multiplayer Platform | Steam |
| Maximum Players | 8 (provisional) |
| Business Model | TBD |

## 1.4 Design Pillars

### Living Economy

Jede Ware wird tatsächlich produziert, transportiert,
gelagert und verarbeitet.

Die Wirtschaft soll innerhalb der Spielwelt sichtbar
und nachvollziehbar sein.

### Autonomous Settlement

Zivile Einheiten organisieren ihre Arbeit weitgehend
selbstständig.

Der Spieler steuert seine Wirtschaft primär durch
Gebäudeplatzierung, Prioritäten und Ressourcenverteilung.

### Meaningful Logistics

Transportwege, Gebäudeplatzierung und verfügbare
Arbeitskräfte beeinflussen die Effizienz der Wirtschaft.

### Economy First

Militärische Stärke entsteht durch eine funktionierende
und gut organisierte Wirtschaft.

### Strategic Expansion

Territoriale Expansion ermöglicht den Zugang zu neuen
Rohstoffen, Bauflächen und strategischen Positionen.

### Responsive Unit Control

Direkt steuerbare Einheiten reagieren schnell, präzise
und vorhersehbar auf Spielerbefehle.

Der Spieler soll jederzeit das Gefühl haben, die
vollständige Kontrolle über seine militärischen
Einheiten zu besitzen.

### Tactical Depth

Militärisches Micro-Management, Positionierung,
Einheitenzusammenstellung und taktische Entscheidungen
sollen einen relevanten Einfluss auf Kämpfe haben.

### Classic Economy, Modern RTS Controls

Die wirtschaftliche Komplexität klassischer
Aufbaustrategiespiele bleibt erhalten.

Bedienung, Einheitensteuerung, Benutzeroberfläche und
Multiplayer-Technologie werden modern umgesetzt.

### Fair Competition

Alle Spieler unterliegen denselben grundlegenden
Spielregeln.

Der Erfolg eines Spielers basiert auf wirtschaftlicher
Effizienz, strategischer Planung und taktischem Können.

---

# 2. Core Gameplay Loop

1. Rohstoffe erschliessen
2. Produktionsgebäude errichten
3. Bevölkerung vergrössern
4. Produktionsketten aufbauen
5. Logistik optimieren
6. Territorium erweitern
7. Neue Rohstoffvorkommen erschliessen
8. Werkzeuge und Waffen produzieren
9. Militär rekrutieren
10. Gegnerische Territorien angreifen und erobern
11. Die eigene Wirtschaft weiter ausbauen

Dieser Kreislauf wiederholt sich während der gesamten Partie.

## 2.1 Macro Gameplay

Das Macro Gameplay umfasst:

- Wirtschaftsplanung
- Gebäudebau
- Bevölkerungsmanagement
- Ressourcenmanagement
- Produktionsoptimierung
- Territoriale Expansion
- Militärproduktion
- Strategische Planung

## 2.2 Micro Gameplay

Das Micro Gameplay umfasst:

- Direkte Einheitensteuerung
- Positionierung militärischer Einheiten
- Fokusfeuer
- Kiting
- Rückzugsmanöver
- Kontrolle einzelner Einheiten und Gruppen
- Ausnutzen von Gelände und Engstellen
- Koordination verschiedener Einheitentypen

## 2.3 Game Pacing

Der wirtschaftliche Teil des Spiels soll ein ruhiges,
planungsorientiertes Spieltempo besitzen.

Militärische Auseinandersetzungen sollen hingegen eine
aktive und reaktionsschnelle Spielweise ermöglichen.

Eine responsive Einheitensteuerung bedeutet dabei nicht
automatisch eine hohe Bewegungsgeschwindigkeit.

Der Spieler soll zwischen entspanntem Wirtschaftsaufbau
und intensivem taktischem Gameplay wechseln können.

---

# 3. Playable Factions

## 3.1 Romans

In der ersten Version steht ausschliesslich ein
römisch inspiriertes Volk zur Verfügung.

Alle menschlichen Spieler und KI-Spieler verwenden
dieselben grundlegenden:

- Gebäude
- Einheiten
- Ressourcen
- Produktionsketten
- Fähigkeiten
- Wirtschaftsmechaniken
- Militärmechaniken

Dadurch entstehen symmetrische Spielbedingungen.

Unterschiede zwischen Spielern entstehen durch ihre
Strategie, wirtschaftliche Effizienz und Spielweise.

## 3.2 Faction Extensibility

Die technische Architektur soll so aufgebaut sein,
dass später weitere Völker hinzugefügt werden können.

Völkerspezifische Eigenschaften sollen möglichst
datengetrieben definiert werden.

Dazu gehören:

- Verfügbare Gebäude
- Verfügbare Einheiten
- Produktionsketten
- Gebäudekosten
- Einheitenkosten
- Fähigkeiten
- Visuelle Erscheinung
- Animationen
- Wirtschaftliche Besonderheiten

Weitere Völker sind nicht Bestandteil der ersten Version.

---

# 4. Population System

Jede zivile Einheit existiert als eigenständiger
Bewohner innerhalb der Spielwelt.

Die Bevölkerung stellt die Grundlage für Wirtschaft,
Logistik und militärische Rekrutierung dar.

## 4.1 Population Growth

Neue Einwohner werden durch den Bau von Wohnhäusern
generiert.

Es existieren drei Grössen von Wohnhäusern:

- Small Residence
- Medium Residence
- Large Residence

Die Anzahl generierter Einwohner sowie die Dauer des
Bevölkerungswachstums werden im Balancing definiert.

## 4.2 Basic Professions

| Profession | Responsibility |
|---|---|
| Free Settler | Verfügbare Arbeitskraft |
| Carrier | Transportiert Waren |
| Digger | Bereitet Bauflächen vor |
| Builder | Errichtet Gebäude |

## 4.3 Specialized Professions

Spezialisierte Berufe werden durch den Bedarf
entsprechender Produktionsgebäude besetzt.

Bestimmte Berufe benötigen ein entsprechendes Werkzeug.

Beispiele:

| Profession | Required Tool |
|---|---|
| Woodcutter | Axe |
| Miner | Pickaxe |
| Farmer | Scythe |
| Fisherman | Fishing Rod |
| Smith | Hammer |
| Forester | Shovel |

Die vollständige Zuordnung der Werkzeuge zu Berufen
wird in einer separaten Spezifikation definiert.

## 4.4 Workforce Management

Der Spieler kann die Verteilung seiner verfügbaren
Arbeitskräfte beeinflussen.

Dabei muss ein Gleichgewicht zwischen folgenden
Bereichen bestehen:

- Warentransport
- Gebäudebau
- Produktionsgebäude
- Spezialisten
- Militär

Eine zu geringe Anzahl an Trägern kann beispielsweise
zu erheblichen wirtschaftlichen Engpässen führen.

## 4.5 Controllable Specialists

Bestimmte zivile Spezialisten können direkt durch
den Spieler gesteuert werden.

Vorgesehene Spezialisten:

- Pioneer
- Geologist
- Thief
- Saboteur
- Priest

Direkt steuerbare Spezialisten unterliegen denselben
grundlegenden Anforderungen an Responsiveness wie
militärische Einheiten.

Der genaue Umfang der Spezialisten in Version 1.0
ist noch zu definieren.

---

# 5. Economy System

## 5.1 Physical Goods

Rohstoffe und Waren existieren physisch innerhalb
der Spielwelt.

Eine produzierte Ware wird nicht unmittelbar einem
globalen Inventar hinzugefügt.

Waren müssen zu ihrem jeweiligen Ziel transportiert
werden.

Mögliche Ziele:

- Produktionsgebäude
- Baustellen
- Militärgebäude
- Lagerhäuser
- Andere Verbraucher

Der Spieler kann jederzeit beobachten, welche Waren
innerhalb seiner Siedlung transportiert werden.

## 5.2 Resources and Goods

| Category | Resources |
|---|---|
| Construction | Logs, Planks, Stone |
| Agriculture | Grain, Water, Livestock |
| Intermediate Goods | Flour |
| Food | Bread, Meat, Fish |
| Mining | Coal, Iron Ore, Gold Ore |
| Metal | Iron Bars, Gold Bars |
| Religion | Wine, Mana |
| Tools | Profession-specific Tools |
| Weapons | Swords, Bows, Military Equipment |

Mana stellt eine Ausnahme vom physischen Warensystem dar.

Mana wird als abstrakte Ressource verwaltet und muss
nicht durch Träger transportiert werden.

## 5.3 Resource Properties

Jede Ware verfügt über definierbare Eigenschaften.

Dazu gehören beispielsweise:

- Resource ID
- Display Name
- Category
- World Representation
- Storage Rules
- Transport Rules
- Production Sources
- Consumers

Ressourcen sollen datengetrieben definiert werden.

## 5.4 Production Chains

Die nachfolgenden Produktionsketten bilden die
vorläufige Grundlage der römischen Wirtschaft.

Die vollständigen Rezepte, Warenmengen,
Gebäudekosten und Produktionszeiten werden
separat spezifiziert.

### Wood Production

Forester -> Trees

Woodcutter -> Logs

Logs -> Sawmill -> Planks

### Stone Production

Stonecutter -> Stone

Stone Mine -> Stone

### Bread Production

Grain Farm -> Grain

Grain -> Mill -> Flour

Waterworks -> Water

Flour + Water -> Bakery -> Bread

### Meat Production

Grain + Water -> Livestock Farm -> Livestock

Livestock -> Slaughterhouse -> Meat

### Fish Production

Fisherman -> Fish

### Mining

Minen benötigen Nahrung, um Rohstoffe zu produzieren.

Die bevorzugten Nahrungsmittel werden pro Minentyp
definiert.

Vorläufige Zuordnung:

| Mine | Preferred Food | Output |
|---|---|---|
| Coal Mine | Bread | Coal |
| Iron Mine | Meat | Iron Ore |
| Gold Mine | Fish | Gold Ore |
| Stone Mine | Bread | Stone |

### Iron Production

Iron Ore + Coal -> Iron Smelter -> Iron Bars

### Gold Production

Gold Ore + Coal -> Gold Smelter -> Gold Bars

### Tool Production

Iron Bars + Coal -> Tool Smith -> Tools

### Weapon Production

Iron Bars + Coal -> Weapon Smith -> Swords

Planks -> Weapon Smith -> Bows

### Mana Production

Winery -> Wine

Wine -> Small Temple -> Mana

## 5.5 Production Buildings

Produktionsgebäude besitzen definierte Eingangs-
und Ausgangswaren.

Ein Produktionsgebäude benötigt abhängig von seinem
Typ:

- Einen zugewiesenen Arbeiter
- Ein entsprechendes Werkzeug
- Eingangswaren
- Verfügbaren Ausgangsspeicher
- Gegebenenfalls Zugang zu natürlichen Ressourcen

Eine Produktion kann nur stattfinden, wenn alle
notwendigen Voraussetzungen erfüllt sind.

## 5.6 Logistics

Träger organisieren sich selbstständig innerhalb
des eigenen Territoriums.

Das Logistiksystem berücksichtigt:

- Warenangebot
- Warenbedarf
- Transportdistanz
- Verfügbare Träger
- Produktionsprioritäten
- Bauprioritäten
- Lagerkapazitäten
- Erreichbarkeit
- Ressourcenreservierungen

Ein festes Strassennetz ist für die zivile Logistik
nicht erforderlich.

## 5.7 Transport Jobs

Warentransporte werden durch Transportaufträge
innerhalb der Simulation verwaltet.

Ein Transportauftrag besteht mindestens aus:

- Resource Type
- Resource Amount
- Source
- Destination
- Priority
- Assigned Carrier
- Current State

Waren und Zielkapazitäten sollen reserviert werden,
um unnötige oder doppelte Transportaufträge zu vermeiden.

Wird ein Transportziel ungültig, muss der Auftrag
neu zugewiesen oder abgebrochen werden können.

## 5.8 Storage System

Lagerhäuser ermöglichen die gezielte Einlagerung
bestimmter Waren.

Der Spieler kann konfigurieren:

- Welche Waren eingelagert werden
- Welche Waren ausgelagert werden
- Welche Waren ignoriert werden
- Priorität der Einlagerung

Lagerhäuser dienen der wirtschaftlichen Organisation
und Ressourcenbevorratung.

## 5.9 Economic Management

Der Spieler kann seine Wirtschaft durch folgende
Einstellungen beeinflussen:

- Warenverteilung
- Produktionsprioritäten
- Bauprioritäten
- Werkzeugproduktion
- Waffenproduktion
- Berufsverteilung
- Lagerkonfiguration
- Aktivierung und Deaktivierung von Gebäuden

## 5.10 Economic Bottlenecks

Wirtschaftliche Engpässe sollen nachvollziehbar sein.

Mögliche Ursachen:

- Fehlende Eingangswaren
- Fehlende Werkzeuge
- Fehlende Arbeitskräfte
- Zu wenige Träger
- Zu lange Transportwege
- Volle Ausgangsspeicher
- Nicht erreichbare Transportziele
- Erschöpfte Rohstoffvorkommen

Die Benutzeroberfläche soll dem Spieler helfen,
diese Ursachen zu identifizieren.

---

# 6. Construction System

Gebäude werden grundsätzlich innerhalb des eigenen
Territoriums platziert.

## 6.1 Construction Lifecycle

Der Bau eines Gebäudes besteht aus mehreren Phasen:

1. Platzierung des Bauplans
2. Vorbereitung des Untergrunds
3. Lieferung der Baumaterialien
4. Konstruktion durch Bauarbeiter
5. Fertigstellung
6. Zuweisung eines Arbeiters
7. Aufnahme des Gebäudebetriebs

## 6.2 Building Placement

Bei der Platzierung eines Gebäudes werden folgende
Bedingungen berücksichtigt:

- Zugehörigkeit zum eigenen Territorium
- Verfügbarer Platz
- Geländeform
- Geländesteigung
- Kollisionen mit bestehenden Gebäuden
- Erreichbarkeit
- Gebäudespezifische Voraussetzungen
- Zugang zu benötigten natürlichen Ressourcen

Der Spieler erhält vor der Platzierung eine visuelle
Rückmeldung über die Gültigkeit des Bauplatzes.
Die Prototypvisualisierung muss Einheiten, Ressourcen,
Gebäude und baurelevante Zustände klar unterscheidbar
darstellen.

## 6.3 Building Categories

Die folgende Gebäudeliste stellt einen vorläufigen
funktionalen Umfang dar.

| Category | Buildings |
|---|---|
| Population | Small, Medium and Large Residence |
| Forestry | Woodcutter, Forester, Sawmill |
| Stone Production | Stonecutter, Stone Mine |
| Agriculture | Grain Farm, Waterworks, Livestock Farm |
| Food Production | Fisherman, Mill, Bakery, Slaughterhouse |
| Mining | Coal Mine, Iron Mine, Gold Mine |
| Metal Industry | Iron Smelter, Gold Smelter |
| Manufacturing | Tool Smith, Weapon Smith |
| Logistics | Storage Building |
| Military | Barracks, Small Tower, Large Tower, Castle |
| Religion | Winery, Small Temple, Large Temple |
| Support | Lookout Tower, Medical Building |
| Decoration | Decorative Buildings and Objects |
| Extended Logistics | Market, Donkey Farm, Vehicle and Ship Production |

## 6.4 Building States

Gebäude können verschiedene Zustände besitzen:

- Planned
- Preparing Terrain
- Awaiting Resources
- Under Construction
- Awaiting Worker
- Awaiting Tool
- Operational
- Missing Resources
- Output Storage Full
- Disabled
- Destroyed

## 6.5 Construction Management

Der Spieler kann:

- Baustellen priorisieren
- Baustellen abbrechen
- Gebäude abreissen
- Produktionsgebäude deaktivieren
- Produktionsgebäude reaktivieren

Die Regeln für die Rückerstattung von Baumaterialien
werden separat definiert.

---

# 7. Territory System

Die Spielwelt ist in neutrale und von Spielern
kontrollierte Territorien unterteilt.

Das kontrollierte Territorium bestimmt, in welchen
Bereichen ein Spieler Gebäude errichten und seine
Wirtschaft betreiben kann.

## 7.1 Territory Expansion

Territoriale Expansion erfolgt durch:

- Errichtung militärischer Gebäude
- Einsatz von Pionieren
- Eroberung gegnerischer Militärgebäude

Militärische Gebäude besitzen einen definierten
territorialen Einflussbereich.

## 7.2 Territory Conflict

Treffen die Einflussbereiche mehrerer Spieler
aufeinander, muss die Simulation eindeutig bestimmen,
welcher Spieler das jeweilige Gebiet kontrolliert.

Die genauen Regeln für konkurrierende Einflussbereiche
werden separat spezifiziert.

## 7.3 Territory Loss

Der Verlust militärischer Gebäude kann zu einer
Verkleinerung des eigenen Territoriums führen.

Dadurch können verloren gehen:

- Produktionsgebäude
- Rohstoffvorkommen
- Bauflächen
- Transportverbindungen
- Strategische Positionen

## 7.4 Territory Visualization

Territoriale Grenzen müssen jederzeit verständlich
innerhalb der Spielwelt dargestellt werden.

Die Darstellung verwendet unter anderem:

- Spielerfarben
- Grenzmarkierungen
- Minimap-Darstellung
- Bauplatzvalidierung

Im 3D-Prototyp sind Pfosten am Rand des Territoriums
sichtbar und als Grenzmarkierungen lesbar (DD-002).

---

# 8. Military System

Das Militärsystem kombiniert wirtschaftsabhängige
Rekrutierung mit direkter taktischer Einheitensteuerung.

## 8.1 Recruitment

Militärische Einheiten werden aus verfügbaren
Einwohnern rekrutiert.

Die Rekrutierung benötigt abhängig vom Einheitentyp:

- Einen verfügbaren Einwohner
- Eine entsprechende Waffe
- Gegebenenfalls zusätzliche Ressourcen
- Ein geeignetes Rekrutierungsgebäude

Dadurch steht die Rekrutierung in direkter Abhängigkeit
zur wirtschaftlichen Leistungsfähigkeit.

## 8.2 Military Units

Vorgesehene militärische Einheitentypen:

| Unit | Role |
|---|---|
| Swordsman | Melee Combat |
| Archer | Ranged Combat |
| Captain | Leadership and Military Support |
| Medic | Healing |
| Catapult | Siege Warfare |

Die vollständige Einheitenliste und der Umfang der
Unterstützungs- und Belagerungseinheiten werden
separat definiert.

## 8.3 Military Ranks

Reguläre Kampfeinheiten verfügen über drei Ränge.

### Level 1

Grundlegende militärische Einheit.

### Level 2

Verbesserte militärische Einheit.

### Level 3

Eliteeinheit.

Höhere Ränge benötigen zusätzliche Ressourcen
bei ihrer Rekrutierung.

Die Rangunterschiede können folgende Eigenschaften
beeinflussen:

- Health
- Attack Damage
- Defense
- Visual Appearance
- Recruitment Costs

## 8.4 Combat

Das Kampfsystem unterstützt:

- Nahkampf
- Fernkampf
- Angriffe auf einzelne Einheiten
- Angriffe auf militärische Gebäude
- Belagerung
- Eroberung militärischer Gebäude
- Einheitenunterstützung
- Heilung

Kampfberechnungen erfolgen innerhalb der
autoritativen beziehungsweise synchronisierten
Spielsimulation.

## 8.5 Combat Strength

Die militärische Stärke eines Spielers wird unter
anderem beeinflusst durch:

- Anzahl militärischer Einheiten
- Einheitentypen
- Einheitenränge
- Positionierung
- Taktische Steuerung
- Wirtschaftliche Entwicklung

Kämpfe innerhalb und ausserhalb des eigenen
Territoriums können unterschiedliche Auswirkungen
auf die Kampfkraft besitzen.

Die konkreten Berechnungsformeln werden im späteren
Game Design und Balancing definiert.

## 8.6 Tactical Depth

Der Spieler soll durch aktives Micro-Management
militärische Vorteile erzielen können.

Beispiele:

- Fokusfeuer auf einzelne gegnerische Einheiten
- Kiting mit Fernkampfeinheiten
- Gezielter Rückzug verletzter Einheiten
- Positionierung von Nahkampfeinheiten
- Schutz von Fernkampfeinheiten
- Nutzung natürlicher Engstellen
- Koordinierte Angriffe mehrerer Gruppen
- Aufteilung und Zusammenführung von Armeen

Taktische Kontrolle soll die wirtschaftliche
Leistungsfähigkeit ergänzen und nicht ersetzen.

---

# 9. Unit Control System

## 9.1 Design Goal

Die Einheitensteuerung ist eine zentrale Anforderung
an das Spielgefühl.

Die primäre Referenz für das gewünschte Verhalten
ist Age of Empires II.

Einheiten sollen sich direkt, präzise, responsiv
und vorhersehbar steuern lassen.

Der Spieler soll nicht gegen die Steuerung oder
das Bewegungsverhalten seiner eigenen Einheiten
arbeiten müssen.

## 9.2 Direct Control

Folgende Einheiten können direkt gesteuert werden:

- Military Units
- Pioneers
- Geologists
- Priests
- Other Controllable Specialists

Normale Arbeiter und Träger organisieren ihre
Aufgaben weiterhin autonom.

## 9.3 Selection

Das Auswahlsystem unterstützt:

- Auswahl einzelner Einheiten
- Auswahl mehrerer Einheiten
- Auswahl durch Selection Box
- Hinzufügen von Einheiten zur Auswahl
- Entfernen von Einheiten aus der Auswahl
- Auswahl sichtbarer Einheiten desselben Typs
- Erstellung von Kontrollgruppen
- Abrufen bestehender Kontrollgruppen
- Zentrieren der Kamera auf ausgewählte Gruppen

## 9.4 Unit Commands

| Command | Description |
|---|---|
| Move | Bewegung zu einer Zielposition |
| Attack | Angriff auf ein bestimmtes Ziel |
| Attack Move | Bewegung mit automatischem Angriff auf Gegner |
| Stop | Abbruch des aktuellen Befehls |
| Hold Position | Aktuelle Position halten |
| Patrol | Patrouillieren zwischen Positionen |
| Follow | Einer anderen Einheit folgen |
| Queue Command | Befehle in eine Warteschlange einfügen |

## 9.5 Command Priority

Neue direkte Spielerbefehle überschreiben
grundsätzlich bestehende Befehle.

Eine Ausnahme bilden Befehle, die bewusst in eine
Befehlswarteschlange eingefügt werden.

Automatische Entscheidungen einer Einheit dürfen
direkte Spielerbefehle nicht ungewollt überschreiben.

Beispielsweise soll eine Einheit, welche den Befehl
zum Rückzug erhalten hat, nicht selbstständig wieder
zum gegnerischen Ziel zurücklaufen.

## 9.6 Responsiveness

Einheiten sollen schnellstmöglich auf Spielerbefehle
reagieren.

Folgende Anforderungen gelten:

- Unmittelbare visuelle Befehlsbestätigung
- Schnelle Verarbeitung von Bewegungsbefehlen
- Schnelle Verarbeitung von Angriffsbefehlen
- Schnelle Verarbeitung von Rückzugsbefehlen
- Keine unnötigen Verzögerungen durch Animationen
- Keine unnötigen Verzögerungen durch Formationen
- Keine ungewollte Überschreibung von Spielerbefehlen
- Vorhersehbares Verhalten

Der Spieler soll jederzeit das Gefühl haben,
die Kontrolle über seine Einheiten zu besitzen.

## 9.7 Animation and Gameplay

Die Animation einer Einheit darf nicht grundsätzlich
bestimmen, wann ein Spieler einen neuen Befehl
erteilen kann.

Bewegungs- und Angriffsbefehle müssen abhängig von
den definierten Kampfregeln unterbrechbar sein.

Bereits verbindlich ausgelöste Angriffe folgen
weiterhin den festgelegten Kampfregeln.

Animationen müssen sich an den Zustand der
Simulation anpassen und nicht umgekehrt.

Visuelle Animationen dürfen die Responsiveness
der Steuerung nicht unnötig beeinträchtigen.

## 9.8 Unit Behaviour

Einheiten können unterschiedliche Verhaltensmodi besitzen.

### Aggressive

Die Einheit greift geeignete Gegner innerhalb
ihres Erfassungsbereichs selbstständig an.

### Defensive

Die Einheit reagiert auf Bedrohungen innerhalb
eines begrenzten Bereichs.

### Hold Position

Die Einheit hält ihre Position und verfolgt keine
Gegner ausserhalb ihres Angriffsbereichs.

Explizite Spielerbefehle besitzen grundsätzlich
Vorrang vor automatischen Verhaltensmodi.

## 9.9 Group Movement

Mehrere ausgewählte Einheiten sollen sich zuverlässig
als Gruppe bewegen können.

Dabei gelten folgende Anforderungen:

- Sinnvolle Verteilung von Zielpositionen
- Vermeidung unnötiger Überlappungen
- Vermeidung dauerhafter gegenseitiger Blockierung
- Zuverlässiges Passieren von Engstellen
- Dynamische Anpassung an Hindernisse
- Dynamische Anpassung an unterschiedliche Gruppengrössen

Einheiten sollen nicht unnötig stehen bleiben,
um starre Formationen herzustellen.

Die Einhaltung einer Formation darf die Ausführung
eines direkten Spielerbefehls nicht unverhältnismässig
verzögern.

## 9.10 Formations

Optionale Formationen können das taktische Gameplay
unterstützen.

Mögliche Formationen:

- Line Formation
- Column Formation
- Box Formation
- Loose Formation

Formationen stellen eine Unterstützung für den
Spieler dar und sollen keine unnötige Einschränkung
der Einheitensteuerung verursachen.

Der genaue Umfang der Formationen in Version 1.0
ist noch zu definieren.

## 9.11 Pathfinding

Das Pathfinding-System muss sowohl zivile als auch
militärische Einheiten effizient unterstützen.

Anforderungen:

- Navigation durch komplexe Siedlungen
- Navigation um Gebäude
- Navigation um natürliche Hindernisse
- Dynamische Anpassung an neue Gebäude
- Dynamische Neuberechnung von Routen
- Lokale Kollisionsvermeidung
- Effiziente Gruppenbewegung
- Umgang mit nicht erreichbaren Zielpositionen
- Vermeidung permanenter Deadlocks

Das System muss auch bei mehreren Tausend
gleichzeitig simulierten Einheiten performant bleiben.

## 9.12 Input Feedback

Jeder gültige Spielerbefehl soll unmittelbar
bestätigt werden.

Mögliche Feedback-Mechanismen:

- Movement Marker
- Attack Marker
- Selection Indicator
- Unit Voice Feedback
- Command Sound
- Target Indicator
- Command Queue Visualization

Das lokale Feedback muss nicht auf die Bestätigung
anderer Multiplayer-Teilnehmer warten.

Die tatsächliche Ausführung der Aktion erfolgt
weiterhin gemäss den Regeln der Spielsimulation.

## 9.13 Responsiveness Targets

Vorläufige technische Qualitätsziele:

- Lokales Eingabefeedback innerhalb eines Render-Frames
- Offline-Befehlsverarbeitung innerhalb von 50 bis 100 ms
- Keine unnötige animationsbedingte Eingabeverzögerung
- Zuverlässige Befehlsverarbeitung bei grossen Armeen
- Möglichst geringe zusätzliche Multiplayer-Latenz

Die konkreten Online-Latenzanforderungen werden
durch technische Prototypen definiert.

---

# 10. Religion and Magic System

## 10.1 Mana Production

Durch die Produktion und Opferung von Wein
wird Mana generiert.

Mana wird als abstrakte Ressource verwaltet.

## 10.2 Priests

Priester stellen direkt steuerbare Spezialisten dar.

Sie können Mana verwenden, um verschiedene
Fähigkeiten einzusetzen.

## 10.3 Abilities

Erste Version der Gebete (DD-005, Werte vorläufig):

| Gebet | Kategorie | Wirkung | Mana | Abklingzeit |
|---|---|---|---|---|
| Heal | Heilung | Heilt Einheiten im Bereich um 40 Lebenspunkte | 10 | 20 s |
| Blessing | Wirtschaft | Gebäude im Bereich produzieren 60 s lang 50 % schneller | 20 | 90 s |
| Transmute | Rohstoffe | Verwandelt einen Steinvorrat im Bereich in Eisenerz | 25 | 120 s |
| Growth | Umgebung | Bäume und Felder im Bereich wachsen sofort aus | 15 | 60 s |
| Courage | Militär | Eigene Soldaten im Bereich verursachen 20 s lang 25 % mehr Schaden | 20 | 60 s |

Mögliche Kategorien von Fähigkeiten:

- Heilung von Einheiten
- Unterstützung der Wirtschaft
- Veränderung von Rohstoffen
- Beeinflussung der Umgebung
- Militärische Unterstützung

Fähigkeiten besitzen definierbare Eigenschaften:

- Mana Costs
- Target Type
- Range
- Effect
- Duration
- Cooldown

Die konkrete Liste der Fähigkeiten und der Umfang
des Religionssystems in Version 1.0 sind noch offen.

---

# 11. Game Modes

## 11.1 Skirmish

Der Skirmish-Modus stellt den zentralen Spielmodus
der ersten Version dar.

Eine Partie kann mit menschlichen Spielern,
KI-Spielern oder einer Kombination aus beiden
gestartet werden.

## 11.2 Supported Match Types

| Match Type | Supported |
|---|---|
| Singleplayer vs AI | Yes |
| Online Player vs Player | Yes |
| Online Player vs AI | Yes |
| Cooperative vs AI | Yes |
| Team vs Team | Yes |
| Free for All | Yes |
| Mixed Human and AI Teams | Yes |

## 11.3 Match Configuration

Vor dem Start einer Partie können verschiedene
Spieleinstellungen konfiguriert werden.

Vorgesehene Einstellungen:

- Map
- Player Count
- Player Slots
- Player Colors
- Teams
- Starting Positions
- AI Difficulty
- Starting Resources
- Victory Conditions

## 11.4 Player Slots

Jeder Spielerslot kann abhängig von der
Lobby-Konfiguration folgende Zustände besitzen:

- Open
- Closed
- Human Player
- AI Player

KI-Spieler können individuell konfiguriert werden.

## 11.5 Team System

Spieler können unterschiedlichen Teams zugewiesen werden.

Spieler desselben Teams gelten als Verbündete.

Das Team-System berücksichtigt:

- Friendly Units
- Enemy Units
- Team Victory
- Team Defeat
- Shared Team Information
- Team Communication

Die konkreten Regeln zur gemeinsamen Sicht und
wirtschaftlichen Unterstützung werden separat definiert.

## 11.6 Victory Conditions

Die primäre Siegbedingung ist der militärische
Sieg über alle gegnerischen Spieler beziehungsweise Teams.

Die exakten Eliminierungsbedingungen werden
separat definiert.

Weitere mögliche Siegbedingungen für spätere Versionen:

- Economic Victory
- Territory Victory
- Resource Victory
- Time-based Victory

## 11.7 Match Results

Der Ergebnis-Screen bietet „Play Again“ als Hauptaktion,
vergibt jedem Spieler eine Auszeichnung und hebt neue
persönliche Bestwerte hervor (DD-006).

Nach dem Ende einer Partie wird eine
Ergebnisübersicht angezeigt.

Mögliche Statistiken:

- Match Duration
- Winner
- Buildings Constructed
- Buildings Lost
- Resources Produced
- Resources Consumed
- Units Recruited
- Units Lost
- Enemy Units Defeated
- Territory Controlled
- Population Development

---

# 12. Artificial Intelligence

## 12.1 AI Design Goal

Die KI soll eine vollständige Partie selbstständig
spielen können.

Sie muss dieselben grundlegenden Spielsysteme
verwenden wie menschliche Spieler.

Dazu gehören:

- Bevölkerungsmanagement
- Produktionsketten
- Gebäudebau
- Rohstoffgewinnung
- Logistik
- Territoriale Expansion
- Militärproduktion
- Verteidigung
- Angriffe
- Taktische Einheitensteuerung

## 12.2 Difficulty Levels

Die erste Version unterstützt vier
KI-Schwierigkeitsgrade.

| Difficulty | Description |
|---|---|
| Easy | Langsamer Aufbau, geringe Aggressivität und einfache Strategien |
| Medium | Ausgeglichene Wirtschaft, Expansion und regelmässige Angriffe |
| Hard | Effiziente Wirtschaft, schnelle Expansion und strategische Angriffe |
| Unbeatable | Höchste wirtschaftliche Effizienz, starke Anpassungsfähigkeit und optimierte militärische Entscheidungen |

Unbeatable beschreibt die höchste
Schwierigkeitsstufe und keine Garantie,
dass die KI nicht besiegt werden kann.

## 12.3 Difficulty Scaling

Schwierigkeitsgrade sollen primär durch Unterschiede
im Verhalten der KI umgesetzt werden.

Mögliche Parameter:

- Decision Frequency
- Economic Efficiency
- Construction Planning
- Expansion Speed
- Military Aggression
- Attack Timing
- Reaction Time
- Tactical Complexity
- Resource Planning
- Defensive Behaviour
- Strategic Adaptability

Versteckte Ressourcenboni sollen grundsätzlich
vermieden werden.

## 12.4 AI Architecture

Die KI wird in unterschiedliche Verantwortungsbereiche
unterteilt.

### Economy AI

Verantwortlich für:

- Wirtschaftliche Entwicklung
- Produktionsketten
- Ressourcenmanagement
- Identifikation wirtschaftlicher Engpässe

### Construction AI

Verantwortlich für:

- Gebäudeplatzierung
- Baureihenfolge
- Bauprioritäten
- Planung zukünftiger Gebäude

### Expansion AI

Verantwortlich für:

- Territoriale Expansion
- Erschliessung neuer Rohstoffe
- Identifikation strategischer Positionen

### Military AI

Verantwortlich für:

- Militärproduktion
- Zusammenstellung von Armeen
- Strategische Angriffe
- Einheitenverwaltung

### Tactical AI

Verantwortlich für:

- Positionierung von Einheiten
- Zielauswahl
- Fokusfeuer
- Rückzugsentscheidungen
- Unterstützung verbündeter Einheiten

### Defense AI

Verantwortlich für:

- Erkennung gegnerischer Bedrohungen
- Verteidigung wichtiger Gebäude
- Verteidigung strategischer Positionen

### Scouting AI

Verantwortlich für:

- Erkundung der Spielwelt
- Identifikation von Gegnern
- Identifikation strategischer Ressourcen

### Strategic AI

Verantwortlich für:

- Übergeordnete Spielstrategie
- Koordination der AI-Subsysteme
- Anpassung an den Spielverlauf

## 12.5 AI Commands

Die KI verwendet dieselbe Command-Schnittstelle
wie menschliche Spieler.

KI-Spieler sollen keine direkten Änderungen am
Spielzustand vornehmen, welche für menschliche
Spieler nicht möglich wären.

Dadurch können dieselben Validierungsregeln für
menschliche Spieler und KI-Spieler verwendet werden.

---

# 13. Online Multiplayer

## 13.1 Multiplayer Platform

Die erste Version verwendet Steam für die
Online-Multiplayer-Funktionalität.

Spieler benötigen kein zusätzliches Benutzerkonto.

Die Steam-Identität dient als Grundlage für die
Identifikation menschlicher Multiplayer-Teilnehmer.

## 13.2 Steam Integration

Vorgesehene Steam-Funktionalitäten:

- Steam Authentication
- Steam Matchmaking
- Steam Lobbies
- Steam Friends
- Steam Invitations
- Steam Networking
- Steam Rich Presence

## 13.3 Multiplayer Features

Die erste Version soll folgende Funktionen unterstützen:

- Öffentliche Lobbys
- Private Lobbys
- Lobby-Browser
- Freundeseinladungen
- Beitritt über Steam
- Lobby-Chat
- Ready-System
- Spielerauswahl
- Team-Auswahl
- Farbauswahl
- Kartenauswahl
- Individuelle KI-Konfiguration
- Synchronisierter Spielstart
- Synchronisierter Spielverlauf
- Ergebnisübersicht

## 13.4 Hosting

Für die erste Version wird ein
spielerbasierter Hosting-Ansatz vorgesehen.

Ein Spieler übernimmt die Rolle des Hosts
einer Partie.

Die Steam-Infrastruktur dient zur Lobby-Verwaltung
und Netzwerkkommunikation zwischen den Teilnehmern.

Eigene Dedicated Server sind nicht Bestandteil
der ersten Version.

Die konkreten Verantwortlichkeiten des Hosts
hängen von der finalen Netzwerkarchitektur ab.

## 13.5 Match Lifecycle

1. Lobby erstellen
2. Spieler einladen oder beitreten lassen
3. Karte auswählen
4. Spielregeln konfigurieren
5. KI-Spieler hinzufügen
6. Teams konfigurieren
7. Spieler bestätigen ihre Bereitschaft
8. Spielwelt laden
9. Synchronisierten Spielstart durchführen
10. Partie spielen
11. Siegbedingung erreichen
12. Ergebnisübersicht anzeigen
13. Zur Lobby zurückkehren

## 13.6 Connection Handling

Das Multiplayer-System muss mit folgenden
Situationen umgehen können:

- Player Disconnect
- Host Disconnect
- Connection Timeout
- Network Latency
- Packet Loss
- Synchronization Errors
- Incompatible Game Versions

Ein kontrollierter Abbruch einer Partie muss
jederzeit möglich sein.

Reconnect und Host Migration werden separat evaluiert.

## 13.7 Multiplayer Responsiveness

Die Multiplayer-Architektur darf die gewünschte
Responsiveness der Einheitensteuerung nicht
unverhältnismässig beeinträchtigen.

Insbesondere militärisches Micro-Management
muss auch im Online-Multiplayer zuverlässig
möglich sein.

Netzwerklatenz und Verzögerung durch die Simulation
müssen während der Entwicklung regelmässig
gemessen werden.

---

# 14. World and Maps

## 14.1 World Design

Die Spielwelt stellt eine natürliche Landschaft
dar, innerhalb welcher Spieler ihre Siedlungen
errichten und erweitern.

## 14.2 Terrain Types

Vorgesehene Geländetypen:

- Grassland
- Forest
- Mountains
- Rocks
- Sand
- Coast
- Rivers
- Lakes
- Sea

## 14.3 Natural Resources

Natürliche Ressourcen werden innerhalb der
Spielwelt platziert.

Dazu gehören:

- Trees
- Stone Deposits
- Coal Deposits
- Iron Deposits
- Gold Deposits
- Fish
- Fertile Land

Ressourcen beeinflussen die strategische
Entwicklung einer Siedlung.

Unterirdische Rohstoffvorkommen können durch
Geologen entdeckt werden.

## 14.4 Exploration

Spieler sollen die Spielwelt durch ihre
Einheiten erkunden können.

Vorgesehene Sichtmechaniken:

- Unexplored Terrain
- Explored Terrain
- Currently Visible Terrain
- Fog of War

Die konkreten Sichtregeln werden separat definiert.

## 14.5 Map Types

Vorgesehene Kartentypen:

- Open Land Maps
- Mountain Maps
- Maps with Natural Chokepoints
- Forest Maps
- Coastal Maps
- Island Maps
- Symmetrical Competitive Maps
- Asymmetrical Maps

Inselkarten sind abhängig von der Unterstützung
eines Seefahrts- und Transportsystems.

## 14.6 Starting Positions

Startpositionen definieren unter anderem:

- Starting Territory
- Starting Population
- Starting Resources
- Starting Buildings
- Nearby Natural Resources

Karten für kompetitive Partien sollen möglichst
faire Ausgangsbedingungen gewährleisten.

## 14.7 Map Editor

Ein interner Karteneditor beziehungsweise
Map-Authoring-Workflow soll die Erstellung
eigener Karten ermöglichen.

Vorgesehene Funktionen:

- Terrain Editing
- Resource Placement
- Starting Position Placement
- Object Placement
- Navigation Validation
- Map Validation
- Map Metadata Configuration

Ein öffentlich verfügbarer Karteneditor ist
nicht Bestandteil der ersten Version.

---

# 15. Camera System

## 15.1 Camera Perspective

Das Spiel verwendet eine erhöhte, isometrische
oder isometrisch angelehnte Kameraperspektive.

Die Spielwelt muss aus dieser Perspektive
gut lesbar sein.

## 15.2 Camera Controls

Vorgesehene Kamerafunktionen:

- Keyboard Movement
- Mouse Edge Scrolling
- Mouse Dragging
- Zoom In
- Zoom Out
- Minimap Navigation
- Focus Selected Units
- Focus Control Group
- Return to Starting Position

Eine frei rotierbare Kamera wird evaluiert.

## 15.3 Camera Responsiveness

Die Kamera soll direkt und präzise reagieren.

Kamerabewegungen dürfen nicht durch die
Tickrate der Spielsimulation eingeschränkt werden.

---

# 16. Art Direction

## 16.1 Visual Style

Der endgültige Art Style ist noch offen. Für die
3D-Prototypwelt gilt ein niedlicher, einfacher
Low-Poly-Look (DD-002).

Das Spiel soll eine eigenständige, stilisierte
Darstellung einer antiken römischen Welt besitzen.

Grundlegende Anforderungen:

- Hohe visuelle Lesbarkeit
- Klar erkennbare Gebäudetypen
- Klar erkennbare Einheitentypen
- Lebendige Siedlungen
- Sichtbare Waren
- Sichtbare Arbeitsprozesse
- Charmante statt fotorealistische Darstellung
- Verständliche Spielerfarben

Gebäude, Einheiten, Bäume, Steine und Karte sollen
bereits im Prototyp sauber gestaltet und auf den
ersten Blick lesbar sein.

## 16.2 Buildings

Gebäude sollen anhand ihrer Form, Silhouette
und visuellen Details unterscheidbar sein.

Produktionsgebäude sollen ihre Funktion möglichst
durch ihre visuelle Gestaltung kommunizieren.

Beispiele:

- Sichtbare Holzstämme beim Sägewerk
- Getreidefelder bei Bauernhöfen
- Rauch bei Schmelzen
- Waffen bei Waffenschmieden
- Warenstapel bei Lagerhäusern

## 16.3 Characters

Einheiten sollen trotz ihrer geringen
Darstellungsgrösse klar unterscheidbar sein.

Unterscheidungsmerkmale:

- Silhouette
- Clothing
- Equipment
- Tools
- Weapons
- Player Color
- Movement Behaviour

## 16.4 Animations

Vorgesehene Animationen:

- Idle
- Walking
- Carrying
- Working
- Construction
- Gathering
- Attacking
- Death

Animationen sollen die Simulation visuell
repräsentieren.

Sie dürfen die Einheitensteuerung nicht unnötig
verzögern oder einschränken.

## 16.5 Visual Identity

Das Spiel verwendet ausschliesslich eigene
oder entsprechend lizenzierte Assets.

Originalassets anderer Spiele werden nicht verwendet.

---

# 17. User Interface

Die UI wirkt handgemacht und passt zur niedlichen römischen Welt
(Pergament, Titelbänder, Wappenschilde), mit möglichst wenig Text
und ohne typische KI-Designmuster (DD-003). Entwürfe der Menüs
liegen in der Penpot-Datei `settlement-rts`.

## 17.1 Main Menu

„Play“ startet sofort eine Partie gegen die KI mit den
zuletzt verwendeten Einstellungen (DD-006).

Vorgesehene Menüpunkte:

- Play
- Singleplayer
- Multiplayer
- Settings
- Credits
- Exit

## 17.2 Multiplayer Menu

- Create Lobby
- Browse Lobbies
- Join Friends
- Lobby Configuration
- Player Slots
- Team Selection
- Map Selection
- Ready Status
- Lobby Chat

## 17.3 Ingame HUD

Aufbau (DD-004): Ressourcenleiste oben, Minimap unten links,
Kontextpanel unten in der Mitte (Baumenü ohne Auswahl, sonst
Auswahl-Infos und Befehle), Siedler-Übersicht unten rechts,
Benachrichtigungen oben rechts. Wirtschaft und Militär öffnen
als Fenster mit Tabs. Das Baumenü hat neun Kategorien
(Housing, Wood, Stone, Food, Mining, Crafts, Military, Temple,
Logistics) auf den Tasten Q–O, die Gebäude auf A–J.
Zifferntasten wählen Kontrollgruppen (DD-007).

Das Ingame HUD unterstützt:

- Minimap
- Construction Menu
- Building Information
- Unit Information
- Selected Units
- Resource Overview
- Population Overview
- Production Overview
- Notifications
- Military Overview
- Match Information

## 17.4 Economic Interface

Der Spieler erhält Zugriff auf:

- Resource Statistics
- Production Statistics
- Resource Distribution
- Construction Priorities
- Production Priorities
- Tool Production
- Weapon Production
- Workforce Distribution
- Storage Configuration

## 17.5 Building Information

Bei der Auswahl eines Gebäudes sollen relevante
Informationen angezeigt werden.

Beispiele:

- Building Type
- Assigned Worker
- Production State
- Input Resources
- Output Resources
- Production Progress
- Missing Resources
- Required Tools
- Construction Progress

## 17.6 Unit Information

Bei der Auswahl einer Einheit sollen relevante
Informationen angezeigt werden.

Beispiele:

- Unit Type
- Health
- Rank
- Attack Damage
- Current Command
- Behaviour Mode
- Available Abilities

## 17.7 Quality of Life

Vorgesehene Quality-of-Life-Funktionen:

- Konfigurierbare Tastaturbelegung
- Aussagekräftige Tooltips
- Gebäudeplatzierungsvorschau
- Anzeige fehlender Ressourcen
- Anzeige fehlender Werkzeuge
- Anzeige von Logistikengpässen
- Produktionskettenübersicht
- Kontrollgruppen
- Befehlswarteschlangen
- Bewegungszielanzeigen
- Karten-Pings für Teammitglieder
- Verständliche Fehlerzustände

Die Benutzeroberfläche soll komplexe Zusammenhänge
verständlich darstellen, ohne die wirtschaftliche
Komplexität des Spiels zu reduzieren.

## 17.8 Accessibility

Grundlegende Anforderungen:

- Skalierbare Benutzeroberfläche
- Gut lesbare Typografie
- Konfigurierbare Tastaturbelegung
- Verständliche Farbcodierung
- Relevante Informationen nicht ausschliesslich
  durch Farbe kommunizieren
- Konfigurierbare Audio-Lautstärken

---

# 18. Audio Design

## 18.1 Environmental Audio

Die Spielwelt soll durch Umgebungsgeräusche
lebendig wirken.

Beispiele:

- Wind
- Wasser
- Waldgeräusche
- Vögel
- Siedlungsgeräusche

## 18.2 Economic Audio

Produktionsprozesse sollen durch passende
Soundeffekte unterstützt werden.

Beispiele:

- Holzfällen
- Sägen
- Schmieden
- Gebäudebau
- Landwirtschaft
- Bergbau

## 18.3 Military Audio

Militärisches Gameplay benötigt verständliches
akustisches Feedback.

Beispiele:

- Unit Selection
- Command Confirmation
- Combat
- Attacks
- Unit Death
- Under Attack Notifications

## 18.4 Music

Die Musik soll das antike Setting und den
ruhigen wirtschaftlichen Aufbau unterstützen.

Während militärischer Konflikte kann die
musikalische Intensität angepasst werden.

---

# 19. Technical Architecture

## 19.1 Technology Stack

| Area | Technology |
|---|---|
| Game Engine | Godot 4 |
| Client | Godot |
| Programming Language | TBD |
| Rendering | Godot 2D or 3D, TBD |
| Steam Integration | Steamworks / GodotSteam |
| Lobby Management | Steam Matchmaking and Lobbies |
| Network Transport | Steam Networking Sockets |
| Simulation | Fixed-Tick Simulation |
| Networking Model | Deterministic Lockstep or Alternative, TBD |
| AI Architecture | Command-based AI |
| Content Definitions | Data-driven Architecture |

Die konkrete Godot-Version und die verwendeten
Integrationen werden zu Projektbeginn festgelegt.

## 19.2 Architectural Principles

Die Architektur folgt folgenden Grundprinzipien:

- Separation of Simulation and Presentation
- Data-driven Game Content
- Command-based Player Interaction
- Multiplayer-first Architecture
- Shared Gameplay Rules
- Testable Simulation
- Performance-oriented Entity Management
- Modular Gameplay Systems

## 19.3 Simulation Layer

Die Spielsimulation wird unabhängig von der
visuellen Darstellung implementiert.

Die Simulation verwaltet:

- Entities
- Units
- Buildings
- Population
- Resources
- Production
- Logistics
- Transport Jobs
- Construction
- Territory
- Navigation
- Combat
- AI
- Match Rules
- Victory Conditions

Die Simulation stellt die Grundlage für den
gültigen Spielzustand dar.

## 19.4 Presentation Layer

Die Präsentationsschicht ist für die visuelle
Darstellung und Benutzerinteraktion zuständig.

Verantwortungsbereiche:

- Rendering
- Animation
- Camera
- User Interface
- Audio
- Visual Effects
- Input Processing
- Selection Visualization
- Command Feedback

Die Präsentationsschicht darf keine eigenständigen
autoritativen Änderungen am Spielzustand vornehmen.

## 19.5 Command System

Spielerinteraktionen werden als Commands an die
Spielsimulation übergeben.

Beispiele:

- PlaceBuildingCommand
- DemolishBuildingCommand
- SetProductionPriorityCommand
- SetConstructionPriorityCommand
- RecruitUnitCommand
- MoveUnitsCommand
- AttackTargetCommand
- AttackMoveCommand
- StopUnitsCommand
- SetUnitBehaviourCommand

Commands werden durch die Spielsimulation validiert
und entsprechend der Netzwerkarchitektur verarbeitet.

Menschliche Spieler und KI-Spieler verwenden
dieselbe grundlegende Command-Schnittstelle.

## 19.6 Fixed-Tick Simulation

Die Spielsimulation wird mit einer definierten
Tickrate ausgeführt.

Die Simulationstickrate ist unabhängig von der
Rendering-Framerate.

Vorläufiges Entwicklungsziel:

- 20 bis 30 Simulation Ticks pro Sekunde

Subsysteme können abhängig von ihren Anforderungen
mit unterschiedlichen Aktualisierungsintervallen
ausgeführt werden.

Beispielsweise benötigen wirtschaftliche
Planungsprozesse nicht dieselbe Aktualisierungsrate
wie militärische Einheitenbewegungen.

## 19.7 Multiplayer Architecture

Als bevorzugter Ansatz wird eine deterministische
Lockstep-Simulation untersucht.

Bei diesem Ansatz werden primär Commands zwischen
den Teilnehmern synchronisiert.

Jeder teilnehmende Client simuliert den gleichen
Spielzustand anhand derselben Commands.

Mögliche Vorteile:

- Geringere Netzwerkbandbreite
- Unterstützung grosser Einheitenanzahlen
- Reproduzierbare Simulation
- Grundlage für Replay-Systeme

Zu untersuchende Herausforderungen:

- Deterministische Berechnungen
- Deterministisches Pathfinding
- Zufallszahlengenerierung
- Plattformkompatibilität
- Desynchronisation
- Input Delay
- Slow Clients
- Reconnect
- Multiplayer Security

Godot garantiert nicht automatisch eine
deterministische Spielsimulation.

Die Spielsimulation muss entsprechend unabhängig
von nicht deterministischen Engine-Systemen
aufgebaut werden, falls Lockstep verwendet wird.

## 19.8 Networking Evaluation

Die finale Netzwerkarchitektur wird anhand eines
technischen Prototyps entschieden.

Zu evaluierende Ansätze:

- Deterministic Lockstep
- Host-authoritative State Synchronization
- Hybrid Approaches

Entscheidungskriterien:

- Unit Responsiveness
- Simulation Performance
- Network Bandwidth
- Maximum Entity Count
- Development Complexity
- Desync Risk
- Multiplayer Security
- Reconnect Capabilities

Die gewünschte Responsiveness der militärischen
Einheitensteuerung besitzt eine hohe Priorität
bei dieser Entscheidung.

## 19.9 Multiplayer Input Feedback

Lokales Eingabefeedback wird unmittelbar dargestellt.

Spielrelevante Aktionen werden gemäss der
gewählten Netzwerkarchitektur verarbeitet.

Die visuelle Bestätigung eines Befehls darf nicht
mit seiner tatsächlichen synchronisierten
Ausführung verwechselt werden.

## 19.10 Data-driven Game Content

Spielinhalte sollen möglichst unabhängig von
der Implementierung der Spielmechaniken
definiert werden.

Dazu gehören:

- Resource Definitions
- Building Definitions
- Unit Definitions
- Profession Definitions
- Tool Definitions
- Weapon Definitions
- Production Recipes
- Ability Definitions
- Faction Definitions
- AI Difficulty Definitions
- Map Definitions

Dadurch sollen Balancing, Content-Erweiterungen
und zukünftige Völker einfacher umsetzbar sein.

## 19.11 Entity Management

Die Architektur muss eine grosse Anzahl
gleichzeitig existierender Einheiten und
Spielobjekte effizient unterstützen.

Nicht jede simulierte Einheit benötigt zwingend:

- Eine eigene vollständige Node-Hierarchie
- Ein eigenes Netzwerkobjekt
- Eine eigene Physiksimulation
- Eine Aktualisierung in jedem Render-Frame

Simulation, Visualisierung und Aktualisierungsfrequenz
sollen abhängig von den jeweiligen Anforderungen
optimiert werden.

## 19.12 Performance Targets

Vorläufige Entwicklungsziele:

| Metric | Target |
|---|---|
| Players per Match | Up to 8 |
| Units per Player | At least 1,000 |
| Total Simulated Units | Up to 8,000 |
| Rendering Framerate | 60 FPS on defined target hardware |
| Simulation Tickrate | 20–30 Hz |
| Local Input Feedback | Within one rendered frame |
| Offline Command Processing | 50–100 ms |
| Online Command Latency | TBD |

Diese Werte stellen vorläufige Entwicklungsziele dar.

Die finale Zielhardware und die verbindlichen
Performance-Anforderungen werden nach ersten
technischen Prototypen definiert.

## 19.13 Testing

Die Spielsimulation soll automatisiert getestet
werden können.

Vorgesehene Testbereiche:

- Production Chains
- Resource Consumption
- Resource Reservations
- Transport Jobs
- Building Construction
- Population Management
- Command Validation
- Unit Movement
- Combat Calculations
- Territory Changes
- Victory Conditions
- AI Behaviour
- Multiplayer Synchronization
- Simulation Performance

## 19.14 Debugging Tools

Vorgesehene interne Debugging-Werkzeuge:

- Simulation Tick Visualization
- Entity Inspector
- Resource Inspector
- Production Inspector
- Transport Job Visualization
- Pathfinding Visualization
- Navigation Visualization
- Territory Visualization
- AI Decision Inspector
- Network Latency Statistics
- Simulation Performance Metrics
- State Checksums
- Desync Detection

---

# 20. Initial Release Scope

## 20.1 Release Vision

Version 1.0 soll ein vollständig funktionsfähiges
Aufbau-RTS mit einem spielbaren Volk und einem
vollständigen Skirmish-Modus darstellen.

Das Spiel muss sowohl alleine gegen KI als auch
online gegen andere Spieler und gemeinsam mit
anderen Spielern gegen KI spielbar sein.

## 20.2 Must Have

### Gameplay

- One fully playable faction
- Population System
- Autonomous Workers
- Physical Goods
- Physical Resource Transportation
- Logistics System
- Storage System
- Building Construction
- Core Production Chains
- Resource Management
- Territory Expansion
- Military Recruitment
- Military Combat
- Responsive Unit Control
- Reliable Group Movement
- Reliable Pathfinding
- Military Micro-Management
- Victory and Defeat Conditions

### Artificial Intelligence

- Fully functional Economy AI
- Construction AI
- Expansion AI
- Military AI
- Tactical AI
- Defense AI
- Easy Difficulty
- Medium Difficulty
- Hard Difficulty
- Unbeatable Difficulty

### Game Modes

- Offline Skirmish
- Online Skirmish
- Player vs AI
- Player vs Player
- Cooperative Multiplayer
- Team vs Team
- Free for All
- Mixed Human and AI Teams

### Multiplayer

- Steam Integration
- Steam Lobbies
- Friend Invitations
- Lobby Browser
- Ready System
- Team Configuration
- AI Configuration
- Map Selection
- Synchronized Match Start
- Synchronized Gameplay
- Connection Error Handling
- Match Results

### Presentation

- Functional User Interface
- Camera System
- Minimap
- Building Visualization
- Unit Visualization
- Resource Visualization
- Basic Animations
- Audio Feedback
- Player Colors
- Match Statistics

### Technical

- Fixed-Tick Simulation
- Simulation and Presentation Separation
- Command System
- Data-driven Content Definitions
- Multiplayer Synchronization
- Simulation Testing
- Performance Monitoring
- Internal Map Authoring Workflow

## 20.3 Scope Pending

Die folgenden Systeme gehören zur erweiterten
Spielvision.

Es muss noch entschieden werden, ob diese bereits
in Version 1.0 vollständig enthalten sein sollen.

- Complete Religion System
- Magic Abilities
- Thieves
- Sabotage
- Captains
- Medics
- Siege Weapons
- Trade
- Market System
- Donkeys
- Transport Vehicles
- Naval Transportation
- Naval Combat
- Advanced Formations
- Decorative Buildings
- Multiplayer Reconnect
- Host Migration
- Save and Load
- Replay System
- Spectator Mode
- Alternative Victory Conditions

## 20.4 Out of Scope

Die folgenden Funktionen sind nicht Bestandteil
der initialen Version.

- Additional Playable Factions
- Story Campaign
- Mission System
- Quest System
- Ranked Matchmaking
- Competitive Seasons
- Dedicated Server Infrastructure
- Public Map Editor
- Modding Support
- Steam Workshop Integration
- Cross-platform Multiplayer outside Steam

---

# 21. Development Roadmap

## Phase 1 – Technical Foundation

Ziel dieser Phase ist die Validierung der
grundlegenden technischen Architektur.

Deliverables:

- Godot Project Setup
- Simulation Architecture
- Fixed-Tick Simulation
- Command System
- Basic Entity Management
- Steam Integration
- Steam Lobby Prototype
- Multiplayer Synchronization Prototype
- Basic Unit Movement
- Group Movement Prototype
- Responsive Unit Control Prototype
- Network Latency Tests
- Initial Performance Tests

Die Einheitensteuerung und Multiplayer-Architektur
müssen bereits in dieser Phase validiert werden.

## Phase 2 – World and Population

Deliverables:

- Terrain System
- Map Loading
- Camera System
- Navigation System
- Population System
- Basic Worker Entities
- Natural Resources
- Territory System

## Phase 3 – Construction and Logistics

Deliverables:

- Building Placement
- Construction Sites
- Diggers
- Builders
- Carriers
- Physical Goods
- Transport Jobs
- Storage System
- Resource Reservations

## Phase 4 – Economy

Deliverables:

- Production Buildings
- Production Recipes
- Worker Assignment
- Tool Requirements
- Resource Consumption
- Resource Production
- Core Roman Production Chains
- Production Priorities
- Resource Distribution
- Economic Statistics

## Phase 5 – Military and Combat

Deliverables:

- Military Recruitment
- Military Units
- Military Ranks
- Unit Selection
- Control Groups
- Combat System
- Attack Commands
- Attack Move
- Unit Behaviour
- Tactical Group Movement
- Military Buildings
- Territorial Conquest

## Phase 6 – Artificial Intelligence

Deliverables:

- Economy AI
- Construction AI
- Expansion AI
- Military AI
- Defense AI
- Tactical AI
- Easy Difficulty
- Medium Difficulty
- Hard Difficulty
- Unbeatable Difficulty

## Phase 7 – Complete Skirmish

Deliverables:

- Complete Match Configuration
- Offline Skirmish
- Online Skirmish
- Team System
- Player Slots
- AI Slots
- Map Selection
- Victory Conditions
- Defeat Conditions
- Match Statistics
- Match Results
- Complete Match Lifecycle

## Phase 8 – Polish and Optimization

Deliverables:

- Finalized Art Direction
- Improved User Interface
- Building Models
- Character Models
- Animations
- Sound Effects
- Music
- Visual Effects
- Performance Optimization
- Multiplayer Stability
- Balancing
- Bug Fixes
- Steam Release Preparation

---

# 22. Definition of Done – Version 1.0

Version 1.0 gilt als funktional vollständig,
wenn folgende Anforderungen erfüllt sind:

- Spieler können eine Siedlung von Grund auf errichten.
- Alle notwendigen wirtschaftlichen Produktionsketten funktionieren.
- Waren werden physisch produziert und transportiert.
- Die Bevölkerung organisiert ihre Arbeit selbstständig.
- Spieler können ihre Wirtschaft verwalten und optimieren.
- Spieler können ihr Territorium erweitern.
- Spieler können militärische Einheiten rekrutieren.
- Militärische Einheiten lassen sich direkt und responsiv steuern.
- Gruppenbewegung funktioniert auch bei grossen Armeen zuverlässig.
- Spieler können Gegner militärisch besiegen.
- Eine vollständige Skirmish-Partie kann gestartet und beendet werden.
- Die KI kann eine vollständige Partie selbstständig spielen.
- Alle vier KI-Schwierigkeitsgrade sind verfügbar.
- Einzelspielerpartien gegen KI funktionieren.
- Online-Partien über Steam funktionieren.
- Spieler können gegeneinander spielen.
- Spieler können gemeinsam gegen KI spielen.
- Menschliche Spieler und KI können gemischte Teams bilden.
- Alle Teilnehmer erhalten ein konsistentes Spielergebnis.
- Die Benutzeroberfläche ermöglicht die vollständige Spielsteuerung.
- Die definierten Performance- und Stabilitätsanforderungen werden erfüllt.

---

# 23. Open Design Decisions

Folgende Entscheidungen müssen im weiteren
Game Design beziehungsweise durch technische
Prototypen getroffen werden.

| Topic | Status |
|---|---|
| Final Commercial Game Name | Open |
| Final Art Style | Open |
| 2D, 2.5D or 3D Rendering | Open |
| Programming Language | Open |
| Multiplayer Synchronization Model | Open |
| Maximum Player Count | Provisional |
| Maximum Unit Count | Provisional |
| Simulation Tickrate | Provisional |
| Target Hardware | Open |
| Online Latency Requirements | Open |
| Exact Roman Building Definitions | Open |
| Exact Resource Definitions | Open |
| Exact Production Recipes | Open |
| Production Durations | Open |
| Construction Costs | Open |
| Unit Stats | Open |
| Combat Formulas | Open |
| Combat Strength Modifiers | Open |
| Final Victory Conditions | Open |
| Starting Resources | Open |
| Map Sizes | Open |
| Number of Release Maps | Open |
| Religion System Scope | Provisional (DD-005) |
| Naval Gameplay Scope | Open |
| Trading System Scope | Open |
| Multiplayer Reconnect | Open |
| Host Migration | Open |
| Save and Load | Open |
| Business Model | Open |

---

# 24. Further Design Documents

Dieses Dokument stellt das übergeordnete
Game Design Document des Projekts dar.

Detaillierte Spielsysteme werden in separaten
Dokumenten spezifiziert.

## Gameplay Specifications

- EconomySystem.md
- ResourceDefinitions.md
- ProductionChains.md
- BuildingDefinitions.md
- ConstructionSystem.md
- PopulationSystem.md
- ProfessionDefinitions.md
- LogisticsSystem.md
- StorageSystem.md
- TerritorySystem.md
- MilitarySystem.md
- UnitDefinitions.md
- UnitControlSystem.md
- CombatSystem.md
- ReligionSystem.md
- ArtificialIntelligence.md

## Game Mode Specifications

- Skirmish.md
- MatchConfiguration.md
- VictoryConditions.md

## Technical Specifications

- Architecture.md
- Simulation.md
- EntityManagement.md
- CommandSystem.md
- Networking.md
- SteamIntegration.md
- Pathfinding.md
- Performance.md
- Testing.md

## Design Specifications

- ArtDirection.md
- BuildingDesign.md
- CharacterDesign.md
- WorldDesign.md
- MapDesign.md
- UserInterface.md (`docs/design/UserInterface.md`, Screens in `docs/design/ui/`)
- AudioDesign.md

---

# 25. Document History

| Version | Description |
|---|---|
| 0.1 | Initial Game Design |
| 0.2 | Added modern unit control, tactical gameplay, responsiveness requirements and descriptive working title |
| 0.3 | Added prototype readability requirement (DD-001) |
| 0.4 | Defined cute low-poly prototype direction and visible territory posts (DD-002) |
| 0.5 | Defined UI style, in-game HUD layout, priest prayers, replay flow and hotkeys (DD-003 to DD-007); linked UI design docs |
