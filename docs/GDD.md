# Wood Workshop, Game Design Dokument

Stand: 8. Dezember 2026, Version 0.2. Lebendes Dokument, Entscheidungen werden hier geändert,
nicht in Nebendateien.

## Pitch

Du startest mit einer Handsäge in einer Garage und verkaufst handgedrechselte Holzdübel am
Straßenstand. Du endest als Besitzer einer Fabrik, in der Förderbänder, CNC-Drehautomaten und
Lehrlinge Buchen- und Eichendübel auf Paletten pressen, während du im Wald den nächsten Hektar
erschließt.

Genre: Incremental und Factory-Builder, First-Person, Online-Coop bis zehn Spieler.
Setting: moderne Holzwerkstatt am Waldrand. Kein Fantasy, kein Horror, keine Bedrohung.
Ton: ruhig, befriedigend, gelegentlich trocken-komisch.
Spielzeit bis alles läuft: 60 bis 100 Stunden. Das ist Absicht.

## Leitlinien

Drei Sätze, an denen jedes Feature gemessen wird. Was keinen davon erfüllt, kommt nicht rein.

1. Von Hand zu Maschine. Jede Tätigkeit durchläuft vier Stufen: mühsam von Hand, schnell von
   Hand mit besserem Werkzeug, halbautomatisch, vollautomatisch.
2. Nach der Automatisierung kommt die bessere Automatisierung. Sobald eine Stufe von allein
   läuft, geht die Arbeit nicht aus: dieselbe Stufe lässt sich beschleunigen, vervielfachen und
   sauberer versorgen. Der Spieler wandert vom Arbeiter zum Logistiker zum Unternehmer und
   kehrt nicht zur Handarbeit zurück.
3. Zusammen besser, allein möglich. Jede Aufgabe ist solo schaffbar. Mit Freunden teilt man
   Rollen auf, und alles läuft parallel statt nacheinander.

## Kern-Loop

```
WALD              SAEGEWERK           DREHEREI          VEREDELUNG        VERKAUF
Baum fällen   >   Stamm auftrennen >  Dübel drehen  >   schleifen,    >   Geld
   ^                   v                   v             riffeln           v
Forstrecht         Sägespäne           Ausschuss           v           Werkzeug, Maschinen,
kaufen             zu Briketts         zu Brennholz    Qualität        Raum, Lehrlinge
```

Sekunden: die Mausbewegung an der Drechselbank, ein Stamm auf der Schulter, eine Kiste leeren.
Minuten: zwanzig Rohlinge einmal durch die Werkstatt bringen und verkaufen.
Stunden: Maschine kaufen, Engpass verschiebt sich, nächsten Engpass lösen.
Tage: Halle erweitern, neue Holzart erschließen, Großauftrag erfüllen.

## Produktionskette

| Stufe | Eingang | Werkzeug und Maschinen | Ausgang | Nebenprodukt |
|---|---|---|---|---|
| 1 Fällen | Baum | Axt, Handsäge, Motorsäge, Harvester | Stamm, 2 bis 4 m | Äste zu Hackschnitzeln |
| 2 Ablängen | Stamm | Handsäge, Wippsäge, Ablängautomat | Rundling, 50 cm | |
| 3 Auftrennen | Rundling | Bandsäge, Blockbandsäge, Gatersäge | Kantholz | Schwarten, Späne |
| 4 Zuschnitt | Kantholz | Kreissäge, Formatkreissäge, Mehrblattsäge | Rohling | Späne |
| 5 Drehen | Rohling | Drechselbank, Halbautomat, Rundstabfräse, CNC | Rohdübel | Späne, Ausschuss |
| 6 Schleifen | Rohdübel | Schleifpapier, Bandschleifer, Durchlaufschleifer | Dübel geschliffen | Schleifstaub |
| 7 Riffeln | Dübel | Riffelpresse, Riffelautomat | Dübel geriffelt | |
| 8 Veredeln | Dübel | Wachsbad, Imprägnieranlage | Dübel gewachst | |
| 9 Verpacken | Dübel | von Hand, Zählwaage, Bündelmaschine, Palettierer | Bündel, Karton, Palette | |
| 10 Verkauf | Bündel | Verkaufsstand, Kasse, Automat, Versandrampe | Geld | Ruf |

Jede Stufe ist ein eigener Engpass. Der Reiz entsteht daraus, dass eine neue Maschine den
Engpass immer nur verschiebt. Genau wie in Factorio, nur kleiner und handgreiflicher.

### Produktvarianten

Ein Dübel ist nie einfach ein Dübel, sondern eine Kombination aus vier Eigenschaften.

Holzart: Fichte, Kiefer, Birke, Buche, Eiche, Esche, Nussbaum, Teak. Härteres Holz bringt mehr
Geld, nutzt Werkzeug schneller ab, braucht längere Bearbeitung und ab Eiche bessere Maschinen.

Durchmesser 6, 8, 10, 12, 16, 20 mm. Länge 30, 40, 50, 60, 80 mm.

Qualität: Ausschuss, Roh, Geschliffen, Geriffelt, Gewachst.

Verpackung: einzeln, 50er-Bündel, Karton, Palette.

Maschinen werden auf Durchmesser und Länge umgerüstet, das kostet zwischen zehn und sechzig
Sekunden. Darum baut man später getrennte Linien pro Sorte statt einer Maschine für alles.
Der Preis rechnet sich multiplikativ aus Basispreis, Holzfaktor, Qualitätsfaktor,
Verpackungsbonus, Marktlage und Ruf.

Die dreißig Größen stehen als eigene Waren im Inhalt, sechs Durchmesser mal fünf Längen. Dicker
und länger heißt mehr Holz, mehr Zeit und mehr Geld: ein 6x30 braucht knapp zwei Drittel der
Zeit eines 8x40 und bringt vier Cent, ein 20x80 dauert dreieinhalb mal so lang und bringt
achtundsechzig. Die beiden dicksten Durchmesser verlangen eine Bank mit Antrieb, von Hand geht
bis 12 mm. Dünne Größen lassen mehr Sägemehl übrig als dicke, weil mehr Holz danebenfällt.

Am Gerät steht, worauf es eingestellt ist, und ein Druck schaltet auf die nächste Größe, die
diese Maschine überhaupt drehen kann. Wer mitten im Lauf umrüstet, verliert die Rüstzeit, und
der Markt rechnet jede Größe für sich: dreißig Sorten fallen langsamer im Preis als eine.

Die Verpackung hat ihre eigene Leiter. Fünfzig Dübel sind ein Bündel, zehn Bündel ein Karton,
zwanzig Kartons eine Palette, also zehntausend Dübel in einem Stück. Von Hand bündelt man an
der Werkbank, die Zählwaage nimmt einem das Zählen ab, die Bündelmaschine braucht niemanden
mehr, und Kartonpresse und Palettierer stehen am teuersten Ende der Halle. Eine Palette trägt
niemand mit den Händen, dafür sind die Bänder da.

## Welt und Raum

Draußen liegen Hof, Verkaufsstand, Holzlagerplatz, Versandrampe und der Waldweg.

Der Wald besteht aus prozedural erzeugten Sektoren und ist praktisch unendlich. Jeder Sektor
wird als Forstrecht gekauft, das ist eine Geldsenke, die nie versiegt. Sektoren unterscheiden
sich in Holzart, Baumdichte, Stammdurchmesser und Laufweg. Gefällte Bäume wachsen in zwanzig bis
vierzig Minuten nach. Wer maßvoll schlägt, bleibt in seinem Sektor. Wer rodet, muss weiter laufen.

Ein Baugitter gibt es nicht, eine Maschine ist Material und steht da, wo du sie hinstellst. Sie
rastet dabei weich ein, an der Kante der Nachbarmaschine und an der Richtung der Bänder, solange
du nicht bewusst daneben zielst. Das ist Aufräumhilfe, kein Raster.

Die Halle wächst in Stufen, Vorbild ist Waterpark Simulator.

Die Maße sind die gebauten, von außen gemessen, und die Fläche ist das, worauf eine Maschine
wirklich stehen kann. Eine Maschine braucht mit Gasse und Kistenanteil etwa fünf Quadratmeter.

| Stufe | Raum | Werkstatt danach | Fläche | Maschinen | Freischaltung |
|---|---|---|---|---|---|
| 1 | Garage | 6 x 6 m | 38 m² | 7 | Start |
| 2 | Anbau | 12 x 6 m | 76 m² | 15 | Wanddurchbruch |
| 3 | Scheune | 12 x 11 m | 107 m² | 21 | Nachbargrundstück |
| 4 | Halle | 12 x 12 m | 144 m² | 28 | Neubau |
| 5 | Halle II | 24 x 12 m | 220 m² | 44 | Westwand |
| 6 | Halle III | 24 x 22 m | 380 m² | 76 | Großauftrag |
| 7 | Zwischenboden | 24 x 22 m auf zwei Ebenen | 492 m² | 98 | Stahlbau |
| 8 | Sägewerk | eigenes Gebäude, 9 x 9 m | 575 m² | 115 | Endgame |

Dazu kommen draußen der Hof und zwei Stücke Grund, gepflastert und ohne Dach, auf denen eine
Maschine mit Abschlag arbeitet. Alle acht Stufen stehen.

Der Zwischenboden ist die einzige Stufe, die nicht in die Breite geht. Halle III wird dafür doppelt
so hoch, und über ihre nördliche Hälfte kommt ein Bretterboden mit Geländer und einer Treppe an
der Westwand. Unten bleibt alles begehbar, oben stehen Maschinen, und wer hinauf will, nimmt die
Treppe. Material kommt mit dem Aufzug nach oben: ein Abschnitt, der nicht in die Länge trägt,
sondern in die Höhe, unten angenommen und oben abgegeben. Ohne ihn stehen zwei Linien
übereinander, die nichts voneinander wissen.

Das Sägewerk ist die einzige Stufe, die kein Durchbruch ist. Es steht als eigenes Gebäude in der
Ecke zwischen Halle III und dem östlichen Grund, fünf Meter hoch, mit einem Tor von drei Metern
sechzig und einem überdachten Weg zur Halle. Drinnen stehen die beiden Maschinen, für die
anderswo kein Platz ist: die Blockbandsäge auf drei mal sechs Metern und die Gattersäge auf vier
mal sechs. Sie sind nicht nur schneller, sie holen mehr aus demselben Stamm, fünf und sechs
Kanthölzer statt drei. Das ist die Antwort auf den Wald, der langsamer nachwächst, als ein Werk
mit Drehautomaten ihn verbraucht.

Platzmangel ist ein echter Widerstand. Eine Blockbandsäge frisst drei auf sechs Meter, also muss
man umbauen und nicht nur dazukaufen. Abriss gibt achtzig Prozent zurück, später lassen sich
fertige Linien als Bauplan speichern und für Material wieder aufstellen.

### Draußen bauen

Maschinen müssen nicht in die Halle. Ohne Dach arbeitet eine Maschine im Freien ein Viertel
langsamer, bringt höchstens die Güte "geschliffen" und wird doppelt so schnell
wartungsbedürftig. Für Sägen, Spalter und die Brikettpresse ist das ein guter Handel, für
Wachsbad und Bündelmaschine nicht.

Das Vordach hebt alle drei Nachteile auf. Es steht auf Pfosten, gibt es in zwei Größen, kostet
wenig und rastet auf dem halben Meter: Kante an Kante mit dem nächsten Vordach, bündig an die
Hallenwand. Aus mehreren wird so ein durchgehendes Dach.

Drinnen ist dafür das Licht ein Thema. Jeder Raum hat seine Lampen, draußen scheint die Sonne,
aber die hintere Ecke einer großen Halle liegt im Dunkeln. Dort verschneidet eine Hand doppelt
so viel und von Hand arbeitet es sich langsamer. Eine Arbeitslampe auf dem Mast kostet so gut
wie nichts, ein Strahler leuchtet eine ganze Ecke aus, und wer die Werkstatt einmal verkabeln
lässt, hat das Thema für immer erledigt.

Gras ist kein Baugrund. Die Fläche draußen wächst wie die Halle in gekauften Stufen.

| Stufe | Fläche | Freischaltung |
|---|---|---|
| 1 | Hof vor der Garage | Start |
| 2 | Hof gepflastert | Pflasterarbeiten |
| 3 | Freifläche Nord | Grundstück Nord |
| 4 | Freifläche Ost | Grundstück Ost |

## Handarbeit

Wenn die Handarbeit sich schlecht anfühlt, scheitert die halbe Spielidee. Deshalb steht sie hier
vor allem anderen.

### Drechselbank

Das Herzstück. Der Rohling dreht sich und liegt in Seitenansicht vor dir, das grüne Band zeigt
den Solldurchmesser.

Der Beitel liegt auf einer eingestellten Spantiefe, so wie an einer echten Auflage. Mit dem
Mausrad stellst du diese Tiefe eine Stufe tiefer, mit waagerechten Mausbewegungen führst du den
Beitel über die Länge. Holz geht nur ab, solange die Maus sich bewegt, und nur oberhalb der
Linie. Unter die Linie schneidet er nie. Genau das macht einen geraden Dübel möglich: Tiefe
setzen, einmal durchziehen, Tiefe tiefer setzen.

Zwei Stufen auf einmal gehen noch, drei reißen das Holz aus, und eine Linie unter der roten
Markierung bricht den Rohling. Die Qualität kommt aus der Gleichmäßigkeit, nicht aus der
Genauigkeit: ein Dübel, der überall gleich dick ist, ist sauber, auch wenn er einen halben
Millimeter neben dem Sollmaß liegt.

Die Tiefe hängt am Mausrad und nicht an der Mausbewegung, weil sonst jedes Zittern der Hand im
Holz landet und nichts gerade wird.

Zwei Eigenschaften tragen das Minispiel. Das Beitel nimmt von hohen Stellen mehr mit als von
tiefen, deshalb lässt sich ein verzogener Rohling wieder geradeziehen. Und es läuft über beide
Enden hinaus, sonst bekämen die Enden nur den halben Biss und gleichmäßige Arbeit wäre unmöglich.

Die Qualität entsteht nicht aus dem getroffenen Durchmesser, sondern aus der Gleichmäßigkeit:
die Arbeit endet, sobald die dickste Stelle das Band erreicht, und gewertet wird der Abstand
zwischen dickster und dünnster Stelle. Ruhige Züge geben einen Dübel, der das Schleifen gar nicht
mehr braucht. Grobe geben einen rauen. Ruckartige brechen das Holz.

Die Regeln liegen in `LatheJob` im Spielkern und werden ohne Unity simuliert, damit sich am
Minispiel schrauben lässt, ohne es hundertmal von Hand zu spielen.

Die zweite Bank kommt vor allem anderen. Eine Bank hält sechsunddreißig von fünfundsechzig
Arbeitssekunden pro Stamm, und ab drei Leuten steht deshalb immer einer daneben und wartet. Sie
ist billig, sie steht an der Westwand, und sie ist die erste Anschaffung, die sich im Coop sofort
bemerkbar macht.

Fortschritt heißt hier: Schablone (grünes Band wird breiter), Schnellspannfutter (Wechselzeit
sinkt), Mehrfachspanner (vier Rohlinge gleichzeitig), Halbautomat (Taste halten statt bewegen),
CNC (gar nichts mehr tun).

### Werkzeug gehört dir

Axt, Beitel und Fuchsschwanz sind Gegenstände im Rucksack, keine dauerhafte Freischaltung. Sie
wiegen nichts, damit niemand wegen seines Werkzeugs langsamer geht. Sie
wirken nur, solange du sie dabei hast. Die Axt muss in der Hand liegen, weil du sie schwingst.
Beitel und Säge reichen im Rucksack, weil an der Station die Hand das Werkstück hält.

Ohne Axt fällst du mit der Faust. Das geht, nur langsam. Werkzeug kann liegen bleiben, verloren
gehen oder weitergegeben werden, und dann verkauft die Tafel es wieder. Mannschaftssachen sind
das Gegenteil: eine Schulung gilt für alle in der Lobby, dauerhaft, und kann nicht verloren
gehen. Darum hängen beide auf derselben Tafel, aber in getrennten Blöcken.

### Fällen, Tragen, Schärfen

Beim Fällen wandert ein Sweet Spot am Stamm, Treffer darin zählen doppelt. Jeder Treffer macht
den nächsten schwerer: das grüne Band wird schmaler, der Marker läuft schneller. Ein Baum, an
dem du schon arbeitest, verlangt also mehr als ein frischer, und wer nur hämmert kommt mit
einfachen Treffern langsam ans Ziel. Das gilt für jedes Quick Time Event im Spiel.

Der erste Hieb ist frei und weckt den Takt erst auf. Ein Marker auf einem Baum, an dem niemand
arbeitet, ist nur Flimmern.

Über den Kerbschnitt wählst du die Fallrichtung. Falsch gefällt hängt der Baum im Nachbarbaum,
das kostet Zeit und ist zu zweit schneller gelöst. Der gefallene Baum zerfällt in Stämme, die
als lose Körper weiterrollen, statt an Ort und Stelle zu stehen.

Auf dem Stumpf steht sofort ein Setzling und wächst sichtbar zu einem neuen Baum. Harte Hölzer
brauchen länger als weiche, von zweieinhalb Minuten bei Fichte bis zu knapp acht bei Teak. Wer
das Gute zuerst abräumt, wartet später darauf. Der Wald geht nie aus, aber er geht aus, wenn man
ihn zu schnell abräumt, und das ist der Unterschied.

### Jede Station fragt etwas anderes

Warten auf einen Fortschrittsbalken ist keine Handarbeit. Jede Station von Hand verlangt etwas,
und zwar nicht überall dasselbe:

| Station | Was du tust | Was schiefgeht |
|---|---|---|
| Baum | Maustaste im Takt auf das grüne Band | daneben, Axt klemmt, Band wird wieder weiter |
| Sägebock | links und rechts abwechselnd ziehen, gleichmäßig | gleiche Seite zweimal oder zu schnell, Säge verkantet |
| Werkbank | Maustaste auf die Marke, die nach jedem Treffer springt | daneben, Werkzeug klemmt |
| Drechselbank | Mausrad für die Tiefe, Maus für den Zug | zu tiefer Span reißt aus, zu weit gesenkt bricht |

Gemeinsam ist allen die Eskalation: jeder gute Treffer macht den nächsten schwerer, jeder
Fehlschlag macht ihn wieder leichter. Damit sucht sich die Schwierigkeit die Person, die spielt,
statt für alle gleich zu sein.

### Zu mehreren

Wie viel eine Mannschaft von Hand schafft, rechnet `tools/balance-runner` aus. Bis zwei Leute
verdoppelt sich das Tempo einfach. Ab drei ist die eine Drechselbank dicht, weil sie allein
sechsunddreißig Sekunden Arbeit pro Stamm hält, der Sägebock dreizehn und die Werkbank sechzehn.
Deshalb kostet die zweite Bank nur zwölf Euro und die dritte vierundzwanzig. Zu viert steht damit
niemand daneben und schaut zu.

Drei Bänke sind aber auch das Ende der Handarbeit. Die Leiter am Drehen geht darum weiter:
Halbautomat für fünfundsiebzig Euro, der dreht und nur noch eingelegt werden will, Rundstabfräse
für zweihundertzwanzig, die niemanden mehr braucht, und der CNC-Drehautomat für
vierhundertachtzig, der vier auf einmal nimmt. Erst damit hängt die Decke des Werks an Fläche,
Strom und Holz statt an ein paar Händen.

### Tragen

Der Spieler hat neun Fächer und ein Traggewicht. Was hineinpasst, entscheidet das Gewicht, nicht
die Fächerzahl: ein Stamm füllt dich aus, zweihundert Dübel nicht. Das Fach in der Hand ist das,
was Stationen annehmen und was auf dem Stand landet, gewählt über die Zifferntasten oder das
Mausrad.

Je voller, desto langsamer, bis auf etwas über vierzig Prozent Tempo. Was eine Station fertigt
und nicht mehr in den Rucksack passt, bleibt in ihrer Ablage liegen und wird dort abgeholt. Es
verschwindet nie und es fällt auch nicht auf den Boden.

Danach kommen Schubkarre, Handwagen, Quad mit Anhänger, Seilwinde und Förderband aus dem Wald.
Sie erhöhen das Traggewicht, statt das Tempo zurückzugeben.

Wer nicht allein steht, trägt das Doppelte. Sobald jemand aus der Mannschaft oder ein Geselle
in Reichweite steht, zählt das Traggewicht zweifach, und damit geht der zweite Stamm, der allein
nicht geht. Das ist die Stufe zwischen bloßen Händen und dem Handwagen und der einfachste Grund,
nebeneinander statt nacheinander zu arbeiten.

Schneidwerkzeug wird stumpf. Am Schleifstein hältst du den Winkel, später übernimmt eine
Schärfstation, am Ende läuft es automatisch. Stumpfes Werkzeug arbeitet langsamer und liefert
schlechtere Qualität, damit wird Wartung zu einer eigenen Automatisierungsebene.

### Verkaufsstand

Verkauft wird ausschließlich, was auf dem Stand liegt. Du legst es selbst aus, Lager und
Rucksack rührt der Stand nicht an. Das hält den Verkauf zu einer Entscheidung statt zu einem
Knopf, der alles abräumt, und es ist die Handarbeitsstufe einer Kette, die später die
Versandrampe übernimmt.

Ein Kunde kommt, nennt seinen Wunsch, du suchst zusammen und kassierst. Später gibt es
Selbstbedienung mit Kasse, dann einen Automaten, dann den Großhandel über die Versandrampe.

## Automatisierung

Stufe 1 ist besseres Werkzeug, schneller von Hand. Stufe 2 sind Vorrichtungen, die weniger
Präzision verlangen. Stufe 3 ist der Halbautomat, der läuft, solange jemand daneben steht und
nachlegt. Stufe 4 ist der Vollautomat mit Eingangs- und Ausgangskiste, Taktzeit, Stromverbrauch
und Wartungsbedarf.

### Mehr Durchsatz heißt mehr Maschinen

Eine Maschine wird nicht beliebig schnell. Wer das Doppelte schaffen will, stellt eine zweite
hin, und die dritte kostet so viel wie die erste. Begrenzt wird das durch Fläche, Strom und
Wege, nicht durch einen Preis, der ins Unermessliche steigt. Am Ende stehen sechzig bis achtzig
Maschinen im Werk, und die eigentliche Aufgabe ist, sie alle versorgt zu halten.

Aufgerüstet wird die einzelne Maschine, nicht die Bauart, in drei Linien zu je drei Stufen.

| Linie | Was sie bringt |
|---|---|
| Antrieb | schneller, etwa fünfzehn Prozent je Stufe |
| Führung | weniger Ausschuss, kürzeres Umrüsten |
| Lager | größerer Puffer am Eingang und am Ausgang |

Die Stufen hängen an der Maschine. Wer sie umstellt, trägt sie mit, wer sie verkauft, verliert
sie und bekommt die Hälfte des Maschinenpreises. Verschleiß ist keine Upgradelinie, sondern
Wartung, und dagegen hilft ein Dach über dem Kopf.

Umrüsten kostet Zeit. Jede Maschine steht für ein Rezept, ein Holz und eine Güte eingerichtet,
und jeder Wechsel kostet Sekunden, in denen nichts entsteht. Eine Linie, die sauber getrennt
läuft, ist deshalb schneller als eine, die alles durch dieselbe Maschine schiebt. Das ist der
Grund, Sortierer zu bauen, und nicht nur Platz.

Die Güte eines Dübels ist der Weg durch die zweite Hälfte der Kette: roh, geschliffen, geriffelt,
gewachst. Jede Stufe hat ihre Maschine, jede bringt mehr Geld, und wer fünfzig gleiche Dübel
bündelt, verkauft ein Bündel, das die Güte behält. Ausschuss von der Drechselbank ist kein
Verlust, sondern geht in die Brikettpresse.

Späne fallen bei jedem Schnitt an und sind zuerst nur im Weg: sie belegen ein Fach in der
Maschine, und eine volle Maschine steht. Die Absauganlage zieht sie heraus in die Kiste, die
Brikettpresse macht aus zwanzig Spänen ein Brikett, und damit ist der Abfall die zweite
Einnahme. Lagerregale geben der Kiste mehr Platz, sichtbar an der Nordwand.

Platz ist das zweite, was knapp wird. Die Halle fasst die ersten Maschinen und ein paar Bänder,
dann steht alles im Weg. Die Scheune hinter der Nordwand kostet, was eine gute Woche einbringt,
und verdoppelt beinahe die Fläche. Gekauft wird sie im Katalog, die Wand öffnet sich von selbst.

Werkzeug wird stumpf, und zwar vom Arbeiten. Die Axt nach zehn Bäumen, der Beitel nach einer
Handvoll Dübeln, harte Hölzer schneller. Eine halb stumpfe Axt gibt die Hälfte von dem, was sie
gekostet hat, eine ganz stumpfe gar nichts. Am Schleifstein neben der Tür kommt die Schneide
zurück. Ein Druck auf die Taste reicht, geschliffen wird, was in der Hand liegt.

### Transport wird gezogen, nicht gemalt

Kein Bauplanmodus, kein Gitter, keine Linie, die man mit der Maus hinzieht und die dann einfach
läuft. Ein Förderband ist Material: du kaufst Abschnitte, trägst sie einzeln hin, sie sind
schwer, und du stellst sie dort hin, wo sie stehen sollen. Was du gebaut hast, steht da, wo du
es hingeschleppt hast, und das sieht man.

Daraus kommt die Stufenleiter des Transports:

| Stufe | Mittel | Was du dafür tun musst |
|---|---|---|
| 1 | Rucksack | selbst laufen, langsam wenn schwer |
| 2 | Rutsche | Gefälle bauen, läuft nur abwärts, kostet keinen Strom |
| 2 | Karren auf Schiene | selbst ziehen, zu zweit schneller, Schiene vorher legen |
| 3 | Kurbelband | läuft nur solange jemand kurbelt, einer kurbelt, einer legt nach |
| 4 | Motorband | läuft allein, braucht Strom, kann verstopfen und klemmen |
| 5 | Aufzug | hebt auf die Ebene darüber, braucht Strom und einen Zwischenboden |

Dazu die drei Knotenpunkte, kurze Stücke mit einem farbigen Pfosten obendrauf: Zusammenführung
nimmt mehrere Linien auf, Weiche teilt eine Linie in zwei, Sortierer liest, was vorbeifährt.
Eingestellt wird am Gerät, ein Druck je Gegenstand, und was eingestellt ist, steht im Hinweis.

Das Ziehen ist der Kern und kommt von der Seilwinde her: ein beladener Karren hat Masse, zieht
gegen dich, rollt an einer Steigung zurück und wird zu zweit deutlich leichter. Wer gemeinsam
zieht, kommt schneller, und das ist der eigentliche Coop-Moment vor allem anderen.

Der eigene Dreh gegen die Vorbilder: die Werkstatt ist die Fabrik. Es gibt kein leeres Feld, auf
dem man frei baut, sondern einen Raum, in dem schon Werkbank, Sägebock und Kiste stehen. Jedes
Band muss daran vorbei, und ein Band, das schlecht liegt, zu hoch, zu weit vom nächsten
Abschnitt weg, wirft die Ware auf den Boden. Dort liegt sie dann wirklich, man stolpert darüber
und muss sie aufsammeln. Die Strafe für schlechte Planung ist Unordnung, nicht eine rote
Fehlermeldung.

Später räumt die Versandrampe die Auslage ab, und derselbe Mechanismus greift: ein Band in die
Rampe ist dann die Automatisierung des Verkaufs.

Stufe 5 ist Logistik, und hier entsteht das Fabrikgefühl: Förderbänder, Weichen, Sortierer nach
Durchmesser und Qualität, Lagerregale, Absauganlage für Späne, Rohrpost für Kleinteile.

Stufe 6 sind Lehrlinge. Sie machen genau die Handarbeiten, die auch Spieler machen, kosten Lohn
pro Stunde, haben ein Fertigkeitsniveau und bauen Mist, wenn sie schlecht sind. Sie tragen auch
den Schichtbetrieb: Ist niemand im Spiel, läuft die Produktion gedrosselt weiter, abhängig von
Lehrlingen, Materiallager und Strom, begrenzt auf acht angesammelte Stunden. Das ist das
Idle-Element, ohne dass man etwas verpassen kann.

Stufe 7 sind Module, also gespeicherte Linien, die sich gegen Material wieder aufbauen lassen.

Strom, Absaugung, Lagerplatz und Hallenfläche begrenzen das Ganze. Ohne diese vier Grenzen würde
man einfach fünfzig Maschinen hinstellen, und das Spiel wäre vorbei. Stromausbau geht vom
Hausanschluss über Starkstrom und Trafo bis zu Generator und Solar. Fehlende Absaugung kostet
Qualität und erhöht das Unfallrisiko.

## Zeit

Es gibt keinen Tag-Nacht-Wechsel und keine Uhr, die irgendetwas schließt. Zeit existiert nur,
wo sie gebraucht wird: für Auftragsfristen, Taktzeiten, Nachwachsen des Waldes und
Lehrlingslöhne.

Auftragsfristen laufen in Spielzeit der Firma, also nur, während wenigstens ein Spieler im Spiel
ist. Wer das Spiel schließt, verliert keinen Auftrag.

## Progression

Vier Akte. Richtwerte für den Spielstand des Hosts solo, im Coop geht es entsprechend schneller.

| Akt | Dauer | Inhalt | Gefühl |
|---|---|---|---|
| I Garage | 2 bis 4 h | Handsäge, Drechselbank, Verkaufsstand, Fichte | Ich mache jeden Dübel selbst |
| II Erste Maschinen | 5 bis 15 h | Bandsäge, Kreissäge, Strom, Buche, Halbautomaten | Es geht voran, aber ich renne ständig |
| III Die Linie | 15 bis 40 h | Förderbänder, Vollautomaten, Lehrlinge, Eiche, Aufträge | Ich baue, statt zu arbeiten |
| IV Das Werk | ab 40 h | CNC, Palettierer, Harvester, Exoten, Großhandel, Halle II | Ich optimiere mein Werk |

Jede Upgradestufe kostet mehr als die vorherige, am Ende am deutlichsten. Die frühen Stufen
liegen dicht beieinander, zwischen dem 1,1- und dem 2-fachen, weil dort viele kleine Käufe
hintereinander kommen. Die letzten drei springen um das 2,1-, 2,4- und 1,4-fache und kosten
zusammen einundsechzigtausend Euro: Stahlboden, Blockheizkraftwerk und Sägewerk tragen Akt IV
allein. Ein Werk mit voller Linie verdient zweieinhalbtausend Euro die Stunde, in Eiche das
Dreifache, und hätte sonst nach vier Stunden nichts mehr zu kaufen. Der Ertrag wächst nicht über
Klicktempo, sondern über Qualität, Holzart, Durchmesser und Verpackung. So bleiben die Zahlen
lesbar, niemand jongliert mit Quadrillionen, und Vertiefung zahlt sich mehr aus als Wiederholung.

Kein Prestige-Reset. Der würde Coop-Spielstände zerstören. Endlos skaliert wird über Aufträge,
Exportmärkte und Meisterbrief-Perks, also kleine dauerhafte Boni für erreichte Meilensteine.

Drei harte Taktvorgaben: Der erste verkaufte Dübel liegt unter drei Minuten nach Spielstart. Die
erste Maschine, die mitarbeitet, steht allein nach rund einer Dreiviertelstunde, der erste
Vollautomat vor dem Ende von Akt II. Danach darf zwischen zwei Momenten, in denen etwas Neues von allein läuft, nie mehr als zwei
Stunden liegen.

Holz kaufen statt holen wird in Akt III freigeschaltet, bleibt aber immer teurer als selbst
fällen. Es ist eine Bequemlichkeit für Spieler, die lieber in der Halle bleiben, keine Abkürzung.

Erklärt wird einmal und dann nicht mehr. Die acht Schritte des ersten Tages beginnen am Baum:
mit den Händen fällen, sägen, Rohlinge, drehen, verkaufen, dann erst die Axt, dann Maschine und
Band. Danach ist Ruhe. Was eine Maschine tut, steht bei ihr im Baumenü, woran man gerade
arbeitet, steht auf dem Zielbrett. Keine Wegweiser am Bildschirmrand, keine Hinweise, die
wiederkommen.

### Das Zielbrett

Auf Tab hängt ein Anschlag an der Wand. Oben der laufende Akt mit seinen Anforderungen, darunter
die ganze Leiter aus Freischaltungen, Räumen und Maschinen, das Gesperrte eingegraut mit dem
Grund daneben.

| Akt | Anforderungen |
|---|---|
| I Garage | erste Maschine, erstes Band, hundert Dübel verkauft |
| II Erste Maschinen | Anbau gekauft, Strom auf sieben Kilowatt, Schleifen läuft ohne Hand |
| III Die Linie | Scheune, erster Lehrling, zehn Maschinen, zweite Holzart |
| IV Das Werk | Halle, vierzig Maschinen, Großauftrag, vollautomatisch bis zum Bündeln |

Dauerhaft im Bild stehen vier Dinge: Geld, Dübel pro Stunde, Anteil ohne dich und das Ziel des
laufenden Akts mit einem dünnen Balken. Der Anteil ohne dich ist der Teil der Produktion, der
ohne Handgriff entsteht. Er steigt mit jeder Maschine, die versorgt wird, und fällt, sobald eine
neue Stufe aufmacht, die noch an keinem Band hängt.

## Der Meisterbrief

Ruf ist nicht nur die Tür zu besseren Aufträgen. Ab einer gewissen Höhe lässt der Handel mit sich
reden, und dann kann man kaufen, was vorher nicht zu kaufen war: schnelleres Umrüsten, angelernte
Leute, die weniger verschneiden, Stammkunden, die besser zahlen, einen Frachtvertrag, der die
Rampe fast auf Standpreis bringt. Geld allein reicht dafür nie.

## Die Rampe

Der Stand ist Handarbeit: hinlegen, Knopf drücken, Geld nehmen. Irgendwann ist das die letzte
Handarbeit, die übrig ist, und dann kauft man die Rampe im Hof. Was darauf liegt, wird abgeholt
und bezahlt, ohne dass jemand etwas drückt, auch nachts.

Sie zahlt 86 Prozent von dem, was der Stand zahlt. Damit ist die Entscheidung echt: wer Zeit hat,
geht zum Stand, wer eine Linie hat, lässt sie auf die Rampe laufen. Ein Band darf dort enden,
und damit läuft der Betrieb zum ersten Mal von der Säge bis zum Geld ohne eine Hand.

## Was der Handel heute zahlt

Der Preis steht nicht fest. Jede Ware hat eine Laune, die alle zwei Stunden neu ist, zwischen
82 und 124 Prozent, und am Stand steht, wie es gerade aussieht. Das allein wäre nur Rauschen,
deshalb gibt es den zweiten Teil: wer zwölftausend Dübel auf einmal abgibt, bekommt für die
letzten davon die Hälfte. Unter fünfundvierzig Prozent geht es nie, und der Handel vergisst die
Menge wieder, Runde um Runde, aber nicht sofort.

Die Zahl ist mit Absicht so hoch, dass ein ganzes Werk sie erreicht und eine Werkstatt nicht.
Wer von Hand dreht, verkauft zum Tagespreis. Wer vier Automaten laufen lässt, drückt den Preis
selbst und muss etwas dagegen tun.

Damit ist Lagern eine Entscheidung. Eine Kiste voll Ware ist kein toter Bestand, sondern etwas,
das man in Portionen abgibt, oder über einen Auftrag, der seinen Preis schon zugesagt hat.

Verpacken ist kein Trick am Markt vorbei. Ein Bündel drückt den Preis wie die fünfzig Dübel
darin, eine Palette wie zehntausend. Dafür zahlt der Handel für die Arbeit: ein Bündel bringt
gut zwölf Prozent mehr als seine Dübel einzeln, ein Karton neunzehn, eine Palette vierundzwanzig.
Und zehntausend Dübel trägt niemand von Hand zur Rampe.

## Leute, die man bezahlt

Irgendwann ist die halbautomatische Maschine der Flaschenhals, und der Flaschenhals ist man
selbst: sie läuft nur, solange jemand daneben steht. Dann stellt man jemanden an. Der Lehrling
ist billig, hält eine Maschine am Laufen, holt und bringt selbst, und verschneidet jedes zwölfte
Stück. Der Geselle kostet mehr die Stunde und verschneidet kaum etwas.

Der Lohn läuft stündlich weiter, ob gearbeitet wird oder nicht, und auch nachts, während die
Schicht läuft. Eine Werkstatt, die über Nacht Geld verdient, zahlt über Nacht auch Lohn. Ist am
Morgen nichts mehr in der Kasse, ist auch niemand mehr da.

Sie laufen wirklich. Von der Kiste zur Maschine, mit einer Tracht auf den Armen, und zurück mit
dem, was herauskam. Solange jemand unterwegs ist, steht seine Maschine, also lohnt sich jeder
Meter, den die Werkstatt kürzer wird. Eine Maschine am Band braucht niemanden, der läuft, und das
ist der Grund, Bänder zu bauen, statt Leute einzustellen.

## Coop

Ein Spieler hostet, bis zu neun weitere kommen über Lobbycode oder Freundeseinladung dazu. Der
Host ist autoritativ, die Fabrik rechnet ausschließlich dort.

Die Firma gehört zum Spielstand des Hosts: Geld, Maschinen, Forschung, Halle, Lager,
freigeschaltete Kosmetik. Mitspieler besitzen nichts davon und nehmen nichts mit.

Wer mitspielt, darf alles: kaufen, bauen, verkaufen. Es ist ein gemeinsames Konto, und wer etwas
damit tut, steht mit Namen in einer Zeile auf jedem Bildschirm.

Die eigene Werkstatt eines Gastes bleibt unangetastet liegen, solange er woanders ist. Geht der
Host, ist der Abend für alle zu Ende: seine Firma ist gespeichert, und die Gäste stehen mit einer
klaren Meldung wieder im Hauptmenü.

Charaktere gehören ebenfalls zum Spielstand. Wer einer Lobby zum ersten Mal beitritt, legt einen
neuen Charakter an. Beim nächsten Besuch derselben Firma ist genau dieser Charakter wieder da,
mit Namen, Aussehen, Kleidung, Statistik und persönlichem Spind. In einer anderen Firma fängt man
neu an. Dadurch gehört jede Werkstatt ihrer eigenen Belegschaft, und niemand marschiert mit
einem fremden Endgame-Charakter in eine Startwerkstatt.

Rollen ergeben sich von selbst: Waldarbeiter, Säger, Drechsler, Logistiker, Verkäufer.
Unterstützt wird das durch eine Tafel, auf der man seine Rolle markiert, ein Markiersystem im
Raum, eine Aufgabenliste und ein Ausgabenprotokoll fürs Firmenkonto.

Echte Coop-Vorteile statt reiner Parallelarbeit: Stämme zu zweit tragen, hängende Bäume lösen,
die Gatersäge braucht zwei Bediener, und eine Menschenkette ersetzt in Akt II das Förderband,
das man noch nicht bezahlen kann.

Das Markiersystem ist eine Taste. Wo du stehst, steht danach ein Pfosten mit farbigem Kopf und
deinem Namen daran, und er sagt eines von vier Dingen: hier, das hier holen, kaputt, meine Ecke.
Nochmal drücken sagt das nächste, einmal mehr nimmt ihn weg. Jeder hat vier davon, nach ein paar
Minuten gehen sie von selbst, und wer die Werkstatt verlässt, nimmt seine mit. Gespeichert wird
nichts davon: was den Abend überlebt, gehört auf die Tafel und nicht in den Raum.

## Charakter und Optik

First-Person mit sichtbarem Körper, Mitspieler voll sichtbar mit Namensschild.

Der Editor startet mit Presets: vier Körpertypen, acht Gesichter, Haut-, Haar- und Augenfarbe,
Frisuren, Bärte. Darauf lässt sich frei feinjustieren. Kleidung hat Slots für Oberteil, Hose,
Schürze, Handschuhe, Stiefel, Kopf, Augen und Ohren, alles einfärbbar. Freigeschaltet wird über
Meilensteine der Firma, gekauft wird nichts.

Arbeitskleidung tut etwas, aber wenig. Taschen tragen ein paar Kilo mehr, der Gehörschutz nimmt
dem verhauenen Hieb die Sperre, der Helm bringt Biss am Baum, die Meisterschürze ein paar
Prozent an der Hand. Keines dieser Stücke entscheidet ein Spiel. Sie sind der Grund, die
verdiente Schürze auch anzuziehen statt sie im Spind zu lassen.

Stil: stilisiert-realistisch. Echte PBR-Holztexturen, bei denen man Fichte von Eiche
unterscheidet, dazu vereinfachte Formen, warmes Licht, Staub in der Luft, Späne auf dem Boden.

Die Halle ist kein Kasten. Satteldach mit Überstand, Rinne und Fallrohr, Bretter um den Sockel,
Fenster, durch die die Sonne auf den Boden fällt, Balken unter der Decke, Lampen mit
Emailschirm am Kabel. Maschinen tragen Farbe nach ihrer Stufe, mit Tischen aus Guss. Draußen ein Holzstapel, ein Zaun zur Straße, eine Bank neben der Tür, eine Regentonne
unter dem Rohr. Nichts davon tut etwas, alles sagt, dass hier jemand arbeitet.

Eine Holzart erkennt man am Baum, bevor man davorsteht: die Fichte steht spitz und dunkel, die
Kiefer trägt Schirme auf rotem Stamm, die Birke ist weiß und schmal, die Buche grau und rund, die
Eiche breit auf dickem Stamm. Esche, Nussbaum und Teak haben ihren eigenen Wuchs, und der Stamm in
der Hand zeigt noch dieselbe Rinde.

Laufende Maschinen drehen ihr Blatt, Bänder ziehen sichtbar mit, Bäume stehen im Wind. Die
Lehrlinge gehen zu Fuß durch die Halle und tragen, was sie holen.

Der Sound trägt die halbe Befriedigung. Jede Maschine hat ihren eigenen Takt, eine laufende
Fabrik muss nach etwas klingen. Mit dem Automatisierungsgrad wird es lauter, und damit bekommt
der Gehörschutz seine Funktion.

Die Töne sind Aufnahmen, keine Rechnerei. Was in `StreamingAssets/sounds` liegt, schlägt den im
Code geschriebenen Ton mit demselben Namen, ohne dass etwas neu gebaut wird. Der geschriebene
Ton ist nur das Netz darunter, damit nie etwas stumm bleibt.

### Oberfläche

Gebaut mit UI Toolkit, Aufbau aus Code, Gestaltung in USS. Dunkle Platten, ruhige Flächen, ein
warmes Orange als einzige Akzentfarbe, große Zahlen, wenige Rahmen. Vier Abstände und zwei
Schriftgrößen, überall dieselben, damit nichts zusammengewürfelt wirkt.

Händler und Baumenü sind Kataloge mit Seiten. Eine Seite zeigt zuerst, was man jetzt kaufen kann,
als Karten mit Bild und Preis, das Billigste vorn. Was später kommt und was man schon hat, steht
darunter in kurzen Zeilen. Das Zielbrett nimmt den ganzen Bildschirm und ordnet in Spalten. Einzelne Dinge wie Maschine, Kiste und Stand bleiben eine Karte in der Mitte. IMGUI
gehört nur noch der Entwicklerkonsole auf F3.

### Ton der Texte

Das Spiel nimmt sich nicht ganz ernst, es albert aber auch nicht herum. Der Witz liegt in den
Rändern: der Zeile unter dem Titel, der Bemerkung neben einer Einstellung, dem Satz über einer
Seite. Nicht auf den Knöpfen. Ein Knopf heißt "Spiel hosten", weil jeder sofort weiß, was dann
passiert, und darunter darf dann stehen, dass du rechnest und die anderen sägen. Ein Schieber
sagt erst, wie schnell die Maus steht, und dann, dass bei Vollgas ein Kaffee zu viel im Spiel
war.

Der Humor kommt aus der Werkstatt selbst: Dübel, Toleranzen, Sicherheitsschuhe, die niemand
trägt, Kunden mit Meinungen. Nichts davon zwinkert dem Spieler zu.

## Sicherheit und Unfälle

Lärm ohne Gehörschutz bringt einen Tinnitus-Effekt. Staub ohne Absaugung kostet Qualität. Wer
an der Kreissäge die Schutzhaube abschraubt, verletzt sich irgendwann am Daumen.

Ein Unfall kippt kurz den Bildschirm, kostet die laufende Charge und hinterlässt einen Zähler in
der Betriebsstatistik. Das Erste-Hilfe-Kit am Schrank behebt es in wenigen Sekunden, und danach
geht es weiter. Kein Blut, keine Verletzungsdarstellung, kein Spielabbruch. Es ist ein Running
Gag, der der Schutzausrüstung einen Sinn gibt. Abschaltbar in den Lobby-Optionen, standardmäßig an.

## Mods

Wird eingeplant, aber nicht vorgezogen. Weil Holzarten, Maschinen, Rezepte und Preise ohnehin in
JSON-Dateien liegen, reicht später ein Ordner, aus dem zusätzliche Inhalte geladen werden, plus
eine Prüfung, dass Host und Gäste dieselben Dateien haben. Steam Workshop kommt obendrauf, wenn
das Spiel steht, und bleibt optional.

## Steam und direkter Beitritt

Steam ist der normale Weg in eine Lobby: acht Zeichen Code, Einladung an Freunde, Beitritt aus
der Freundesliste. Steam übernimmt dabei auch die Verbindung durch fremde Router, ohne dass ein
eigener Server nötig wäre. Bis zur Store-Seite kostet das nichts, weil die Entwicklung auf der
öffentlichen Test-App von Valve läuft.

Daneben bleibt der direkte Beitritt über Adresse und Port. Er ist für LAN, für Testläufe und für
Spieler ohne laufendes Steam. Das Spiel startet, läuft und speichert ohne Steam, ein fehlender
Client bedeutet nie mehr als eine ausgegraute Schaltfläche im Menü.

## Das Buch

In der Pause liegt ein Buch. Oben stehen die Zahlen der Werkstatt: gespielte Zeit, Dübel von
Hand und von der Maschine, verkauft, geliefert, gefällt, eingenommen, verschnitten, dazu was an
Maschinen, Bändern, Räumen, Lampen und Lehrlingen da ist. Darunter stehen dreißig Erfolge, jeder
mit einer Zeile dazu und entweder als geschafft markiert oder mit dem Stand davor, damit sichtbar
ist, wie weit es noch ist.

Ein Erfolg verlangt nie, etwas auf eine bestimmte Art zu tun. Er zählt mit, was ohnehin passiert,
und die Reihen gehen von Handarbeit bis Vollautomatik: der erste Dübel, hundert von Hand,
fünftausend ohne dich, hunderttausend, während du woanders warst. Geschafft wird einmal und bleibt
geschafft, auch wenn alle Maschinen wieder verkauft sind. Wenn einer fällt, steht er für ein paar
Sekunden im Bild, danach nur noch im Buch.

## Was nicht ins Spiel kommt

Kein PvP, kein Permadeath, keine Gegner, kein Hunger, Durst oder Schlaf, keine
Mikrotransaktionen, kein Prestige-Reset, keine Fahrzeugphysik, keine echte Baumphysik, keine
Tageszeit, die etwas verschließt. Keine Wegweiser am Bildschirmrand und kein Erklärfaden, der
nach dem ersten Tag weiterläuft. Keine Handarbeit, die nach der Vollautomatik wieder anfängt.

## Noch offen

Wie viele Dübelsorten gleichzeitig nachgefragt werden sollen, bevor die Auftragsverwaltung
nervt. Ob Lehrlinge eigene Namen und Eigenheiten bekommen oder anonym bleiben. Ob der
Verkaufsstand im Endgame ganz verschwindet oder als Nostalgie-Einnahmequelle bleibt.
