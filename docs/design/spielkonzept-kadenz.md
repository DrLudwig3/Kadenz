# Kadenz — Spielkonzept (Arbeitstitel)

*Kooperatives 2-Spieler-Raumschiff-Roguelike. Der Pilot feuert Fähigkeiten, der Ingenieur baut im Maschinenraum die Token-Sequenzen dahinter. Der Clou: In einer Master-Sequenz überlappen sich viele kleinere Sequenzen — ein Auslöser zündet mehrere Fähigkeiten zugleich.*

> **Stand: 10.07.2026.** **Teil 1** = beschlossene Regeln, kompakt. **Teil 2 (Addendum)** = Begründungen, offene Fragen, Zukunftsideen. Verweise wie „(→ B4)" zeigen ins Addendum.
>
> *Hinweis (28.11.2026):* Einige offene Fragen aus diesem Dokument wurden inzwischen entschieden (z. B. C1 live bauen, C4 Slot-Snapping, Setting Luftschiff statt Raumschiff). Siehe `docs/design/DECISION_LOG.md` und `docs/design/implementation-plan-unity.md`.

---

# Teil 1 — Das Konzept

## 1. Kern-Loop

Jede Fähigkeit ist an eine Token-Sequenz gebunden (ähnlich den Stratagem-Eingaben in *Helldivers 2*). Ausgelöst wird eine **Master-Sequenz**; das Spiel erkennt darin **alle** enthaltenen Fähigkeits-Sequenzen — nicht nur eine. Synergie entsteht damit emergent aus der Form der Sequenzen, nicht aus Skilltrees.

Beispiel mit einfachem Angriff `L A L` (`L`/`R` neutral, `A` = Attack-Token): `L A L A L` enthält ihn zweimal (Pos. 1–3 und 3–5) — zwei Aktivierungen aus fünf Tokens statt sechs. Das **dichte Verschachteln** ist die Kunst, nicht das Aneinanderreihen.

## 2. Erkennungsregeln

1. **Nur zusammenhängend (Substring):** erkannt wird nur, was ununterbrochen vorkommt. Keine Lücken. (→ B1)
2. **Keine Verbrauchung:** ein Token darf zu mehreren Sequenzen zählen — Überlappung ist der Kern. (→ B2)
3. **Kein Rhythmus:** kein Timing/Beat; Fokus liegt aufs Komponieren. (→ B1)
4. Offen: feuert eine mehrfach enthaltene Fähigkeit einmal oder pro Vorkommen? (→ C2)

## 3. Token-Alphabet

Nur **zwei Grundarten**; Token-Typen sind für die Spieler **sichtbar** (Farb-/Icon-kodiert). (→ B5)

| Grundart | Rolle | Kernregel |
|---|---|---|
| **Neutral** (`L`, `R`, …) | Brücken & Andockränder | gehört keinem Typ; matcht nur sich selbst |
| **Typisiert** (`A` Attack, `S` Schild, …) | Identität & typinterne Synergie | in *jeder* Fähigkeit des Typs; steht **innen** (Trenner-Prinzip); matcht nur sich selbst |

Typisierte Tokens können ein optionales **Attribut** tragen: **Energiekosten** (vormals „Spezial") — das Token kostet bei jeder Aktivierung Energie und steckt nur in starken Sequenzen (§9). Das ist die einzige echte Engine-Eigenschaft.

Alles Weitere sind **Design-Konventionen**, keine Engine-Mechanik: Der Upgrade-Token `U` etwa ist ein ganz normaler Typ-Token — dass er „immer am Ende steht", ist nur die Art, wie wir Upgrade-Sequenzen gestalten (§5.3). Die Engine scannt stur nach Substrings und kennt keine Positionsregeln.

Ein **Garde-Token** ist kein eigener Typ, sondern ein *neutrales* Token in der Rolle des Typ-Token-Nachbarn in längeren Sequenzen (§6.3).

Zwei Dichte-Achsen: Das geteilte Typ-Token macht Überlappung **innerhalb eines Typs** leicht (alle Attacken teilen `A`); die **Alphabetgröße** hält sie **zwischen Typen** selten. Faustregel-Regler: mehr Alphabet / längere Mindestlänge = seltenere, bewusst konstruierte Überlappung. (→ B2)

## 4. Designphilosophie

- **Build-Crafting = Sequenz-Geometrie:** eine Fähigkeit aufnehmen heißt, eine *Form* in den Pool bringen, die passt oder nicht.
- **Die Eingabe formt den Build:** wer Bauteile meidet, schließt Fähigkeiten aus — ohne Zwang. (→ A)
- **Kein Effekt umgeht das System:** auch Ultimate-Power läuft durch Sequenzen. Ein Stage-Clear ist ein seltenes, kombiniertes Ergebnis, nie ein Standard-Button. (→ B4)

## 5. Sequenz-Design-Sprache

Ob eine Fähigkeit andockt, steckt in ihren **Rändern** (Suffix der einen ↔ Präfix der anderen). Anschlussfähigkeit ist ein gestaltbares Attribut — und eine Balancing-Währung: leicht kettbare Fähigkeiten dürfen pro Auslösung schwächer sein. Kennzahl **Grenzkosten = Länge − Überlappungstiefe** (Tokens je zusätzlicher Aktivierung).

### 5.1 Trenner-Prinzip

Typ-Tokens stehen **innen** (nicht zwingend zentriert). So bleiben die Ränder neutral und Überlappung kontrolliert; ein Typ-Token *am Rand* würde an jede Fähigkeit desselben Typs andocken und gratis mitfeuern. (Ausnahme: Combo-Sequenzen, §5.3.) (→ B3)

### 5.2 Grundformen

- **Selbst-Ketter — einfacher Angriff `L A L`:** symmetrisch, kettet mit sich selbst. Basics werden so gebaut.
- **Wählerischer Ketter — stärkerer Angriff `R A L`:** kein Selbst-Anschluss, kettet aber in `L A L` (`R A L A L` feuert beide).
- **Zyklus-Paare** (`R A L L` / `L L A R`): schließen sich gegenseitig über den neutralen Rand `L L` an (`R A L L A R` feuert beide). Haben eine **Leserichtung** (hier billig hin, teurer zurück) und eignen sich als Duo-Belohnung.

### 5.3 Combo-Sequenzen & Upgrades

**Combo-Sequenzen:** Typ-Token am Rand → docken überall an → **Effekt muss schwach sein**. **Upgrades** sind der designte Fall: ein eigener Typ-Token `U`, den wir per Design-Konvention **immer ans Ende** einer Upgrade-Sequenz setzen. Keine anderen Fähigkeiten nutzen `U` und keins beginnt damit → kein Fehlfeuern, keine Ketten. Kosten = **exakt 1 Token**, unabhängig von der Upgrade-Länge (sofern der Körper schon in der Sequenz liegt). Körperlänge = Zielgenauigkeit (spezifisch vs. generisch → generische Upgrades schwächer). Ein `U` segmentiert die Sequenz → Upgrades sind natürliche Finisher.

## 6. Bibliotheks-Regeln

*Überlappung* (geteilte Ränder) ist erwünscht; *Enthaltensein* (eine Fähigkeit ist komplett Teilstring einer anderen, z. B. `R A L` in `R A L L`) nicht — die kurze feuert dann gratis mit. (→ B6)

1. **Infix-Freiheit:** keine Fähigkeits-Sequenz ist Teilstring einer anderen. Ausnahmen nur bewusst eingepreist.
2. **Kurze Muster sind knapp:** bei 2 Neutralen + zentriertem Typ gibt es nur 4 Dreier-Muster. Gegenmittel: sparsam belegen oder Alphabet vergrößern.
3. **Garde-Token-Regel (Garantie):** ist **mindestens ein** Typ-Token-Nachbar ein neutrales Token außerhalb des Dreier-Alphabets (z. B. `H` in `H A L`), kann die Sequenz keine Dreier-Fähigkeit enthalten — die vier Dreier dürfen dann voll genutzt werden. Muster: **Typ + Garde = Kern, neutrale Außenränder = Andockzone.** („Garde" ist nur die Rolle eines neutralen Tokens, kein eigener Typ.)
4. **Durchsetzung:** ein **Linter** prüft automatisch Infix-Freiheit, Überlappungstiefen und Grenzkosten. Alternativ zur Laufzeit ein **Pool-Filter** (nur der Run-Pool bleibt infix-frei). (→ C6)

## 7. Setting & Rollen

- **Pilot:** löst **aktive Trigger** (Linksklick / Rechtsklick / Space) aus; entscheidet *wann*.
- **Ingenieur:** baut die Sequenzen (angedacht Factorio-artig), verdrahtet Trigger, steckt Slots um; entscheidet *was*.
- **Kernkonflikt:** Der Pilot will feuern, während der Ingenieur genau diese Sequenz umbaut. Kommunikation unter Druck ist das eigentliche Koop-Spiel.
- **Pilot-Vorschau:** vom Ingenieur konfigurierbar — Kommunikationsmittel *und* Vertrauensdynamik (ehrlich helfen oder trollen). Ton: verspieltes Party-Koop. (→ B5)

## 8. Trigger & Slots

**Trigger** lösen Sequenzen aus; gleiche Scan-Logik für beide Arten:

- **Aktiv:** Pilot-Eingaben.
- **Passiv:** Ereignisse („Gegner stirbt", Umwelt); der Ingenieur schaltet sie frei und verdrahtet sie (Automatisierung, eigene Wirkmacht).

Jeder Trigger hat eine **Standard-Sequenzlänge** (Basis + Cooldown). **Frequenz ↔ Länge:** häufige Trigger kurz, seltene lang. Mehr Länge → mehr Cooldown, aber mehr Kaskaden-Potenzial.

**Slots (Start: 3):** gemeinsamer Pool für aktiv *und* passiv — eine Automatik einzustecken kostet den Piloten eine aktive Fähigkeit (zentrale Build-Entscheidung). Deckelt Power **und** kognitive Last. (→ B7) Progression: Sequenzen/Trigger häufig als Belohnung, zusätzliche Slots sehr selten.

**Schutzregeln:** Kettenreaktionen brauchen ein Limit (Cooldown/Kettenzähler); automatische Feuerungen müssen fürs Team lesbar bleiben.

## 9. Energie

**Alles läuft über Sequenzen — auch Ressourcen:** „Energie erzeugen" ist eine Fähigkeit (Effekt „Utility up") und erbt Überlappung etc. Ein Trigger kann in einer Sequenz zugleich Schaden machen und Energie erzeugen.

**Kosten hängen an Typ-Tokens mit Energie-Attribut** („Spezial-Tokens"), nicht an Länge (→ B4):

- Länge/Dichte = Cadence & Combo-Tiefe → **gratis** (nur Cooldown).
- Energie-Typ-Tokens = Rohpower → kosten Energie **pro Aktivierung** (aktiv wie passiv). Aktivierung nur bei genug Vorrat.
- **Koop-Split:** Ingenieur macht den Preis (verbaute Energie-Tokens), Pilot zahlt ihn.

**Schutzregeln:** teure passive Trigger fressen Energie (netto lohnend bauen); die Rückkopplung Energie → Power → Energie braucht einen Regler (Deckel, steigende Kosten).

## 10. Beispiel-Loadout

- **Linksklick — Basic-Angriff:** `L A L`-Klasse, schnell, keine Energiekosten.
- **Space — Bombe:** lang (langsam) und teuer durch Typ-Tokens mit Energie-Attribut; kein eingebauter Screen-Wipe. (→ B4)
- **Passiv — Energie:** „pro 100 Schaden → Energie" (skaliert mit Gegner-Leben; Snowball deckeln).
- **(Optional) Dodge:** Mobilität, Länge 4 — eigener Token-Typ ist Scope-Frage.

## 11. Pacing & Struktur

Autobattler-Gefühl (Sequenzen in Ruhe bauen, dann nutzen) in einer Roguelike-Struktur (pro Run sammeln, zwischen Gefechten optimieren, im Gefecht adaptieren). Wie „live" im Kampf gebaut wird, ist offen (→ C1); ohne Pausen wandert das Ruhe-Bauen in die Meta-Ebene zwischen den Stages.

## 12. Nächste Schritte

1. **Bibliotheks-Linter bauen** (Infix, Überlappungstiefen, Grenzkosten; gleiche Logik wie der Prototyp). Startbestand: die Beispiele oben.
2. Mehrfachvorkommen-Regel festlegen (→ C2).
3. Prototyp: 4–6 Fähigkeiten, prüfen ob dichtes Verschachteln sich gut anfühlt und kurze Sequenzen genug Spielwiese bieten.
4. Maschinenraum-Bau skizzieren (→ C4) und Live-vs-geschützt (→ C1) durchdenken.

**Beschlossen:** Start mit **statischem** Sequenz-↔-Fähigkeits-Mapping und kleiner handgebauter Bibliothek; Dynamik ist ein späterer Skalierungspfad (→ C6).

---

# Teil 2 — Addendum

*Begründungen zu Entscheidungen (besonders den schwer gefallenen), offene Fragen und Zukunftsideen.*

## A. Ursprung

Die Idee entstand aus einem Podcast-Gespräch über eine „Kriegstrommel"-Mechanik: Fähigkeiten werden ausgelöst, indem Tasten in einem bestimmten Rhythmus gedrückt werden. Dom merkte an, dass so eine Eingabe-Mechanik indirekt die **Auswahl** der Fähigkeiten beeinflusst — er meidet Tasten, die er sich nicht zutraut. Aus diesem Gedanken — *die Eingabe formt den Build* — ist das Konzept gewachsen und später mit einer älteren Koop-Raumschiff-Idee verschmolzen.

## B. Begründungen zu Entscheidungen

### B1. Warum zusammenhängende Erkennung und kein Rhythmus

**Lücken-Erkennung (Subsequence) wurde verworfen**, weil sie unverständlich ist: Selbst dem Bauenden wäre nicht mehr klar, welche Sequenzen in einer Master-Sequenz stecken. Zusammenhängend bleibt lesbar und planbar. Dieses „Lesbarkeits-Prinzip" ist seither ein wiederkehrender Prüfstein (z. B. beim Joker, → D3).

**Rhythmus/Beat wurde verworfen**, obwohl der Ursprung eine Trommel war: Der Fokus soll auf dem Komponieren liegen, nicht auf Ausführungspräzision. Stattdessen Autobattler-Gefühl — in Ruhe bauen, dann nutzen.

### B2. Warum keine Token-Verbrauchung — und warum das nicht explodiert

Überlappung ist der Witz des Spiels; Verbrauch würde ihn zerstören. Die naheliegende Sorge — zu viele Fähigkeiten feuern gleichzeitig — löst sich über den Dichte-Regler: Die Menge möglicher Sequenzen ist `Alphabetgröße ^ Länge`. Mit nur `L`/`R` und Länge 2 gibt es 4 Muster, die überall zufällig auftauchen (Flut). Mit 4 Neutralen und Länge 3 sind es 64 — ein bestimmtes Muster erscheint zufällig nur noch ~1/64. Überlappung wird dadurch etwas, das man **konstruieren muss**, statt es geschenkt zu bekommen. Sweet Spot beachten: zu großes Alphabet / zu lange Sequenzen machen Verschachteln unauffindbar und frustrierend.

### B3. Warum Typ-Tokens innen stehen (Trenner-Prinzip) — Herleitung

Ursprünglich stand der Typ-Token gedanklich „in der Mitte". Das begrenzt aber die Überlappungstiefe kurzer Sequenzen auf 1. Die Korrektur: **innen, aber nicht zwingend zentriert** — mehrgliedrige neutrale Ränder (`L L`) erlauben tiefe Überlappungen (siehe Zyklus-Paar, Teil 1, 5.3), während der innenliegende Typ-Token weiter als Trenner triviale Überlappungen verhindert. Der bewusste Bruch der Regel (Typ am Rand) wurde nicht verboten, sondern als eigene Klasse mit erzwungen schwachen Effekten eingehegt (Combo-Sequenzen) und für Upgrades durch Exklusivität des `U`-Tokens sogar produktiv gemacht.

### B4. Warum der Basic-Angriff nicht zum Stage-Clear wird (schwierige Entscheidung)

Die Sorge: Wenn Stage-Clear und Normalangriff dieselbe Mechanik nutzen — warum wächst der Basic nicht einfach zum Clear? Ein erstes Argument („Energie kostet Länge, also bleibt der Basic kurz") **hielt nicht**: Der Basic braucht selbst Raum, um interessant zu sein; man kann ihn nicht mit Energiekosten kleinhalten. Die Auflösung kam in zwei Schritten:

1. **Es gibt keinen Standard-Stage-Clear.** Ein „lösche den Bildschirm"-Knopf widerspricht dem Sequenz-Konzept. Starke Effekte müssen durch Sequenzen laufen; ein echter Clear ist höchstens ein seltenes, klug kombiniertes Ergebnis. Das Konvergenz-Ziel existiert als Default gar nicht.
2. **Spezial-Tokens trennen „interessant" von „mächtig".** Interessant = Dichte aus billigen Tokens → gratis; der Basic bekommt seine Spielwiese ohne Energiekosten und darf lang und dicht werden. Mächtig = Spezial-Tokens → kosten immer Energie und lassen sich auf schnellen Triggern nicht spammen. Stützend: Länge treibt den Cooldown — eine clear-große Sequenz feuert im clear-Takt und ist kein schneller Angriff mehr.

Konsequenz fürs Energiemodell: Die Kosten wanderten von „pro Länge" zu „pro Spezial-Token". Damit sind zwei Achsen sauber getrennt: Länge/Dichte = Cadence & Tiefe (gratis), Spezial-Tokens = Power (gegated). Ein optionaler Reserve-Hebel (Maximallängen-Attribut pro Trigger) ist notiert, wird aber erst bei Bedarf ergänzt.

*Zwischenstand der Entwicklung (dokumentiert, weil mehrfach revidiert):* Energie war zunächst zweigeteilt gedacht (Gate für Ultimates vs. Baumaterial für Verlängerung), wurde dann zu „ein Verbrauch, immer für Länge" vereinfacht, und schließlich zum jetzigen Spezial-Token-Modell korrigiert, als klar wurde, dass Längen-Kosten den Basic ersticken würden.

### B5. Warum Token-Typen sichtbar sind und die Pilot-Vorschau konfigurierbar ist

Sichtbare Typen: (1) Die Pilot-Vorschau braucht sie, (2) die Maschinenraum-Visualisierung wird durch sichtbare Bedeutung deutlich lesbarer. Ein „Entdecke, was der Token tut"-Mysterium widerspräche dem Kern (bewusstes Konstruieren statt Rätselraten).

Konfigurierbare statt automatischer Vorschau: bewusste **Ton-Entscheidung** Richtung verspieltes Party-Koop. Der Ingenieur kann ehrlich unterstützen oder trollen — die Anzeige wird zum Ausdrucksmittel, die Beziehung zur Vertrauensdynamik. Die Rollenteilung bleibt gewahrt: grobe Info für den Piloten, der genaue Bau bleibt Handwerk des Ingenieurs.

### B6. Das Enthaltensein-Problem und seine drei Verteidigungslinien

Entdeckt am eigenen Beispiel: `R A L` (stärkerer Angriff) steckte versehentlich in `R A L L` — die kurze Fähigkeit feuert dann bei jeder Aktivierung der langen gratis mit. Die Kapazitätsrechnung verschärft das: Nur 4 Dreier-Muster existieren (bei 2 Neutralen, Typ zentriert), und jede längere Attacke mit beidseitig normalen Nachbarn enthält zwangsläufig eines. Drei kombinierbare Verteidigungslinien wurden entwickelt:

1. **Strukturell:** Garde-Token-Regel — ein einziger klassenfremder Nachbar des Typ-Tokens genügt als Garantie (die Verschärfung von „beide Nachbarn" auf „einer genügt" war eine spätere Verfeinerung); erlaubt volles Ausschöpfen der Dreier.
2. **Redaktionell:** Infix-Freiheit der Bibliothek, per Linter geprüft (elegante Regel *und* Tool schließen sich nicht aus: Regel = Absicht, Tool = Vollstrecker).
3. **Laufzeit:** Pool-Filter — nur der Pool pro Run bleibt infix-frei; das Belohnungssystem bietet nie Kollidierendes an. Weniger elegant, erlaubt aber eine reichere Gesamtbibliothek. Hängt an C6.

### B7. Warum Trigger-Slots (statt alle Trigger aktiv)

Ohne Deckel explodieren zwei Dinge: Menge/Power **und** die kognitive Last des Ingenieurs („wann passiert was?"). Der gemeinsame Slot-Pool für aktive und passive Trigger ist zugleich der Motor der Build-Entscheidungen: Jede eingesteckte Automatik kostet den Piloten eine aktive Fähigkeit — echte Opportunitätskosten. Startwert 3 ist justierbar; zusätzliche Slots als sehr seltene Belohnung, weil ein Slot mehr ein großer Sprung ist.

## C. Offene Designfragen

### C1. Wie „live" baut der Maschinenraum im Gefecht?

Zwei kombinierbare Ansätze:

- **Schaden korrumpiert Sequenzen:** Treffer beschädigen Sequenzen im Maschinenraum (Tokens entfernen oder — reizvoller — *vertauschen*; ein gekipptes Token kippt wegen der Überlappung mehrere Fähigkeiten zugleich). Schaden degradiert Fähigkeiten statt nur HP.
- **Endloser Scroll-Shooter (Shmup):** Vertikal scrollender Weltraum-Shooter ohne kampffreie Pausen — alles Umbauen unter Feuer. Koppelt die Rollen: Je besser der Pilot überlebt, desto mehr Luft hat der Ingenieur.

Zu bedenken: Ohne Pausen wandert das Ruhe-Bauen komplett in die Meta-Ebene; und je mehr Echtzeit-Druck, desto simpler müssen die Bau-Interaktionen sein (Spannung mit C4). Daran hängt auch: Darf man Slots mitten im Kampf umstecken?

### C2. Mehrfachvorkommen — einmal oder pro Vorkommen feuern?

Stapeln belohnt dichte Muster stärker (z. B. `L A L` 3× in einer Kette), kann aber überdrehen. Beeinflusst das Balancing stark; vor dem Prototyp festlegen.

### C3. *(geklärt)* Pilot-Tasten ↔ Slots ↔ Waffen

Aufgelöst: Pilot-Eingaben sind aktive Trigger in Slots; Slots sind das Loadout; Waffen sind das, was hinter aktiven Triggern steckt. Alles ein Modell.

### C4. Tiefe des Bau-Systems

Reines Zusammenstecken von Bauteilen oder echtes Factorio (Fluss, Platz, Layout)? Entscheidet, ob der Ingenieur ein Mini-Puzzle oder ein Aufbauspiel spielt — und limitiert, wie viel Echtzeit-Druck (C1) verträglich ist.

### C5. Repetitivität & Fehlzündungen der Typ-Tokens

Wenn ein Typ-Token in jeder Fähigkeit seines Typs steckt: Werden Sequenzen zu ähnlich? Lösen falsch platzierte Typ-Tokens ungewollt aus? Justierbar über das Verhältnis typisiert:neutral und die Mindestlänge. Prototyp-Frage.

### C6. Sequenz-↔-Fähigkeits-Mapping: statisch oder dynamisch?

- **Statisch:** Lernbarkeit, Meisterschaft, Community-Wissen, präzises Balancing; designte Duos brauchen fixe Formen.
- **Dynamisch:** Varianz, keine gelöste Meta, Pool-Filter wird natürlich (das Spiel kann Sequenzen passend zum Pool erzeugen, sogar gezielt synergetisch). **Und Erweiterbarkeit:** Der knappe Rohstoff ist der *Sequenzraum* (4 Dreier!), nicht die Fähigkeitsmenge. Statisch vergeben = für immer verbraucht; neuer Content ginge nur über lange Sequenzen oder Alphabetwachstum (verwässert Überlappungsdichte). Dynamisch teilen sich beliebig viele alternative Basisangriffe dieselben kurzen Muster: **Fähigkeiten werden Content, Sequenzen werden Slots.** Designte Duos bleiben möglich, wenn man die *Beziehungsgeometrie* fest designt und nur die Tokens pro Run instanziiert.
- **Hybrid (naheliegend):** Kern statisch, seltener Loot dynamisch generiert und per Linter-Logik gegen den Pool geprüft.

**Beschlossen:** Start mit statischem Mapping (einfach beginnen); Dynamik als Skalierungspfad nach Release.

## D. Zukunftsideen (außerhalb des Kern-Loops)

### D1. Weitere Kommunikationsebenen (asymmetrische Information)

Muster: Ein Spieler sieht Informationen, die der andere braucht. Beispiel: Der Pilot sieht die Umgebung (Wald, Wüste, …) und meldet sie; der Ingenieur schaltet die Phasen-/Frequenz-Einstellung der Waffen passend um und steigert die Wirkung. Wahrnehmung beim Piloten, Stellschrauben beim Ingenieur. Caveat: Das Aufmerksamkeitsbudget des Piloten ist knapp — sparsam dosieren.

### D2. Mehr Beschäftigung für den Ingenieur

Design-Wächter: Der Ingenieur hat kein Action-Gameplay — er braucht genug zu tun. Womöglich genügt das Bauen (plus die passiven Trigger, die diese Sorge bereits gut adressieren); falls nicht:

- **Spähen/Scouting:** sehen, was kommt, und reagieren (kurzfristig-reaktiv).
- **Forschung:** Bau-Möglichkeiten verbessern (langfristig-strategisch, passt in die Roguelike-Meta; als evtl. passendere Variante markiert).

### D3. Joker-Token (Wildcard) — sehr seltene Belohnung

Ein Token, das an seiner Position jedes beliebige Token vertritt (`A J M` matcht `A A M`, `A S M`, `A M M` …). Ermöglicht wilde Kombinationen, ideal fürs Eskalieren im Spätverlauf. Konflikt mit dem Lesbarkeits-Prinzip (B1) ist der bewusste Preis der Seltenheit. Zähmung: Das Bau-Interface zeigt live, was die aktuelle Joker-Platzierung auslöst; zusätzlich denkbar: max. ein Joker, oder typisierter Joker (vertritt nur Tokens eines Typs). Einordnung: Neutrale Tokens brücken, indem sie zu keinem Typ gehören; der Joker, indem er zu jedem Muster passt — die extremste Verbindung.

### D4. Dynamisches Mapping als Erweiterungspfad

Siehe C6 — nach Release der Weg, Gameplay-Vielfalt zu erweitern, ohne das Alphabet zu vergrößern oder mit Loot gegensteuern zu müssen.

---

*Lebendes Dokument. Teil 1 = beschlossener Stand; Teil 2 = Warum, Offenes, Später.*
