# Roadmap

Die Reihenfolge ist so gewählt, dass nach jedem Meilenstein etwas spielbar ist. Zeitangaben sind
grobe Richtwerte für Soloentwicklung, keine Zusagen.

## M0 Fundament, erledigt

Unity-Projekt auf `6000.3.24f1` mit URP, Assembly-Struktur Core, Net, Game, UI, Dev, Tests.
First-Person-Steuerung mit sichtbarem Körper, Garage mit Hof und Waldrand, alles aus Code
gebaut. Tragen und Ablegen, Lagerkiste, Verkaufsstand. Debug-Konsole auf F3 mit sechzehn
Befehlen, Overlay auf F11. Content-Loader mit Prüfung, Spielstand mit Migration und Backups,
zwanzig Core-Tests, balance-runner für die Zahlen.

Offen aus M0: Unity-Lizenz aktivieren, dann einmal im Editor starten.

## M1 Vertical Slice, fertig

Die ganze Kette einmal von Hand, allein: Baum fällen, Stamm tragen, ablängen, Rohling sägen,
Dübel an der Drechselbank drehen, am Stand verkaufen, ein Upgrade kaufen, das spürbar schneller
macht.

Gebaut: Bäume mit Rhythmus-Treffer, der mit jedem guten Treffer enger wird, Stämme als rollende
Körper, Sägebock und Werkbank als Haltestationen mit Ablage, Rucksack mit neun Fächern und
Traggewicht, Drechsel-Minispiel mit drehendem Rohling auf der Bank und Gleichmäßigkeit als
Qualität, Verkaufsstand, der nur ausgelegte Ware verkauft, Werkzeugkatalog mit fünf Upgrades.
Die Regeln des Minispiels liegen in `LatheJob` im Kern und werden ohne Unity simuliert.

Dazu: Werkzeug als Gegenstand im Rucksack, nachwachsende Bäume, pro Station ein eigenes
Minispiel, Umlagern per Ziehen, Töne aus Dateien mit geschriebenem Ersatz.

Offen bleibt das Urteil: macht es zwanzig Minuten lang Spaß.

Fertig, wenn zwanzig Minuten Spielzeit Spaß machen. Macht das Drechseln keinen Spaß, wird hier
gestoppt und das Minispiel umgebaut, nicht weitergebaut. Dieser Meilenstein entscheidet über das
ganze Spiel.

Dauer: Wochen.

Vor M2 steht eine Rechnung, die schon gemacht ist: ab drei Spielern ist die eine Drechselbank
die Engstelle, weil sie sechsunddreißig von fünfundsechzig Arbeitssekunden pro Stamm hält. Eine
zweite Drechselbank gehört deshalb früh und billig ins Spiel, vor jedem anderen Ausbau. Sie
steht: vierundzwanzig Euro im Katalog, nach dem Kauf an der Westwand, mit eigenem Namen im Netz.

## M2 Coop, angefangen

Zuerst der direkte Beitritt über Adresse und Port, weil er ohne Steam testbar ist. Danach die
Steam-Lobby mit Code und Freundeseinladung.

Steht: Protokoll und Sitzungen ohne Unity, TCP-Transport über Adresse und Port, Loopback mit
Verzögerung und Verlust, host-autoritative Werkstatt, Schnappschüsse nur bei Änderung, Beitritt
im laufenden Spiel, Belegschaft mit eigenen Rucksäcken im Spielstand, Mitspieler als Körper mit
Namensschild und sichtbarer Last, Prüfung der Inhaltsdateien beim Beitritt, Lobbycodes statt
Adressen, alle Stationen für Gäste samt Drechselbank, Kiste, Stand und Tafel, Reichweitenprüfung
auf dem Host, `net host`, `net join`, `net code`, `net lag`, `net fakeclients`.

Der Steam-Transport ist geschrieben und liegt hinter `WW_STEAM`. Facepunch.Steamworks liegt
seit dem 23. Dezember 2026 im Projekt, eine Lobby ging damit auf und wieder zu. Zu zweit über
Steam gespielt wurde noch nicht.

Dazu steht das Hauptmenü: Titel mit Blick in die Werkstatt, Einstellungen für Lautstärke und
Maus, Hosten und Beitreten ohne Konsole, mehrere Spielstände mit Datum und Papierkorb, ein neues
Spiel mit eigenem Namen, und dieselben Seiten als Pause auf Escape.

Steht: zu zweit tragen. Wer jemanden aus der Mannschaft oder einen Gesellen in Reichweite hat,
trägt das Doppelte, und damit geht der zweite Stamm, der allein nicht geht. Der Host zählt
einmal je Takt, wer neben wem steht, der Kern verdoppelt an einer einzigen Stelle, und der
Rucksack merkt nur, dass mehr hineinpasst.

Steht: das Markiersystem. Eine Taste stellt einen Pfosten dorthin, wo du stehst, mit farbigem
Kopf und deinem Namen daran. Vier Arten, nochmal drücken sagt die nächste, einmal mehr nimmt ihn
weg. Vier je Person, nach ein paar Minuten sind sie von selbst wieder fort, und wer geht, nimmt
seine mit.

Steht: der Spielstand beim Beitritt. Die Willkommensnachricht trägt die ganze Werkstatt, Geld,
Lager, Maschinen mit ihrer Einstellung, Bänder, Aufträge, Mannschaft und die Zeichen im Raum. Ein
Testlauf stellt einen Gast mitten in eine laufende Schicht und vergleicht, was er sieht.

Offen: Steam wirklich einmal laufen lassen, dafür braucht es einen zweiten Rechner.

Getestet wird mit AppID 480, der Spacewar-Test-App von Valve. Eine eigene Steam-AppID und die
hundert Dollar dafür kommen erst in M8.

Fertig, wenn zwei Rechner dieselbe Werkstatt stundenlang ohne Desync bespielen.

Dauer: Wochen.

## M3 Bauen und Maschinen

Hinstellen, Abriss, Shop, Stromnetz, Verschleiß und Schärfen. Halbautomaten für Säge und
Drechselbank mit Eingangs- und Ausgangskiste. Raumerweiterung bis zur Scheune.

Hier stand einmal "Bauraster". Das Design sagt an der Stelle das Gegenteil, nämlich kein
Bauplanmodus und kein Gitter: eine Maschine ist Material, du trägst sie hin und stellst sie dort
hin, wo sie stehen soll. Das Design gilt, die Zeile hier war älter. Dazugekommen ist ein weiches
Einrasten an der Nachbarmaschine und an der Bandrichtung, das sich übergehen lässt. Das ist
Aufräumhilfe und kein Raster, der Unterschied ist, dass nichts erzwungen wird.

Ein hartes Raster gibt es trotzdem an einer Stelle, beim Vordach im Hof. Das rastet auf dem
halben Meter, weil zwei Dächer nur so ohne Lücke aneinanderstoßen. Ein Dach ist ein Bauwerk und
keine Maschine, und was einmal steht, steht, also widerspricht das der Zeile darüber nicht.

Steht: Maschinen sind Einträge in einer Liste, die in einem Durchlauf getaktet wird, mit
Eingangs- und Ausgangsfächern, Taktzeit aus Rezept und Holzhärte, Strombedarf, Verschleiß und
Wartung. Platz wird über Grundflächen geprüft, nicht über Felder. Maschinen stehen im
Spielstand, Version 5. Gekauft werden sie im Katalog, geliefert in den Hof, hingetragen mit F,
gedreht mit R, abgestellt mit E, weggestellt für die Hälfte des Preises. Bandsäge und Kreissäge
laufen, solange jemand daneben steht, die Bandsäge mit Vorschub läuft allein. Der Stromkasten
verdoppelt den Hausanschluss. Gäste sehen alles, greifen in die Kisten und schieben mit.

Damit ist die Ziellinie von M3 erreicht: die erste Maschine produziert ohne Spieler.

Steht auch: Schärfen. Werkzeug wird von der Arbeit stumpf, harte Hölzer nehmen mehr mit, und der
Bonus läuft gleichmäßig mit dem Schliff. Am Schleifstein neben der Tür kommt er zurück, der
Schleifbock aus dem Katalog verdoppelt das Tempo. Spielstand Version 8.

Steht auch: die Scheune. Achtzehnhundert Euro öffnen die Nordwand, dahinter liegen fünf Meter
Halle, und in der Tür darf ein Band quer stehen.

Steht auch: die Ausbaustufen. Neunzig Euro für den Anbau hinter der Ostwand, hundertachtzig für
die Scheune, fünfhundertzwanzig für die Halle in der Ecke dahinter, die beide Räume voraussetzt.
Jeder Raum ist ein Rechteck in einer Tabelle, und dieselbe Tabelle entscheidet, wo eine Maschine
stehen darf und wo kein Baum wächst. Sechs Räume, der Hof und zwei Stücke Grund, mit
Konsolenbefehl `raum`. Halle II liegt hinter der Westwand für vierzehnhundert, Halle III nördlich
der Halle für zweiunddreißighundert, und die beiden Stücke Grund sind Pflaster ohne Dach.

Steht auch: der Stromausbau. Starkstrom, Trafo, Generator, ein Dach voll Module, ein Akkuraum und
zuletzt ein Heizkraftwerk, das die eigenen Späne verbrennt, bauen auf dem Stromkasten auf. Voll
ausgebaut tragen sie hunderteinundvierzig Kilowatt, genug für zweiundachtzig Maschinen
gleichzeitig.

Fertig, wenn die erste Maschine ohne Spieler weiterproduziert.

Dauer: Wochen.

## M4 Automatisierung und Logistik

Vollautomaten für alle zehn Produktionsstufen, Förderbänder, Weichen, Sortierer, Lagerregale.
Absauganlage, Späne zu Briketts, Ausschuss zu Brennholz. Qualitätsstufen, Umrüstzeiten,
Produktvarianten.

Steht: Transport. Abschnitte sind Einträge in einer Liste, getaktet im selben Durchlauf wie die
Maschinen, Pakete rücken in ganzen Fächern vor. Rutsche, Kurbelband und Motorband mit Gefälle,
Kurbel und Strom als Bedingung. Ein Abschnitt zieht aus der Ausgangskiste einer Maschine und
gibt an den nächsten Abschnitt, in eine Maschine, in die Kiste oder auf den Boden. Gekauft im
Katalog, geliefert in den Hof, getragen mit F, gedreht mit R, in der Höhe verstellt mit T und Z.
Transport steht im Spielstand, Version 6, und geht als Momentaufnahme an die Gäste.

Steht: die Knotenpunkte. Zusammenführung nimmt von mehreren Linien im selben Takt, Weiche gibt
abwechselnd auf zwei Linien, Sortierer schickt das Eingestellte gerade weiter und den Rest zur
Seite. Eingestellt wird am Sortierer selbst, ein Druck je Gegenstand. Spielstand Version 7.

Damit läuft die erste Linie: Säge, Band, Kiste, und niemand steht dabei.

Steht: Lagerregale, Absauganlage, Brikettpresse. Die Späne gehen mit der Absaugung aus jeder
Maschine in die Kiste, die Regale geben der Kiste die Hälfte mehr Platz, und die Presse macht
aus zwanzig Spänen ein Brikett, das mehr bringt als die Späne wert waren.

Steht: die zweite Hälfte der Kette. Schleifen von Hand und mit Bandschleifer oder
Durchlaufschleifer, Riffeln mit Presse oder Automat, Wachsbad, Bündelmaschine. Alle vier
arbeiten am selben Dübel und unterscheiden ihn an der Güte. Ausschuss geht in die Brikettpresse,
Schwarten werden am Sägebock zu Brennholz. Spielstand Version 9.

Steht: Umrüstzeiten. Ein anderes Rezept, ein anderes Holz oder eine andere Güte kostet erst
Sekunden, dann läuft der Durchgang. Spielstand Version 10.

Steht: Anschlüsse. Jede Maschine hat einen Auswurf vorne und einen Einwurf hinten, als Rutsche
und als Blech zu sehen, und eine Strecke rastet mit beiden Enden darauf ein, auf Kisten, Regal,
Stand, Rampe und Polter genauso. Die Anzeige sagt, was sie verbindet, die Strecke ist eine ganze
Zahl von Abschnitten, und wer am Lager anfängt, zapft es ohne Schraubenschlüssel an. Auf dem
Band liegt die Ware selbst.

Damit ist M4 fertig.

Fertig, wenn eine Linie vom Rohling bis zur Palette ohne Spieler durchläuft.

Dauer: Monate.

## M4.5 Oberfläche, Ton und Maßstab

Nach 0.3.0 stand ein Urteil im Raum: Die Teile sind da, das Spiel fühlt sich trotzdem nicht an
wie das Spiel, das gemeint war. Kein klarer Faden, nichts, worauf man sichtbar hinarbeitet,
Fenster wie aus dem Editor, und Töne aus dem Rechner. Drei Blöcke, in dieser Reihenfolge.

Zuerst die Oberfläche. Fünfzehn Fenster und dreieinhalbtausend Zeilen IMGUI wandern in einem Zug
nach UI Toolkit, das alte System fliegt ganz raus und bleibt nur der Konsole auf F3. Dunkle
Platten, ein warmes Orange, vier Abstände, zwei Schriftgrößen. Neu dabei: ein HUD mit Geld,
Dübeln pro Stunde, Anteil ohne dich und dem Ziel des laufenden Akts, das Zielbrett auf Tab mit
der ganzen Leiter samt gesperrter Einträge, und ein Satz zu jeder Maschine im Baumenü, der sagt,
was sie tut.

Steht: die Oberfläche. Alle Fenster liegen in UI Toolkit, das alte System ist weg bis auf
die Konsole, und HUD, Zielbrett und Maschinenbeschreibungen sind drin.

Dann der Ton. Die geschriebenen Töne bleiben als Netz darunter, davor kommen echte Aufnahmen:
Schritte drinnen und draußen, Wind, Raumton, Säge, Beitel, Motor. Nur frei nutzbares Material,
Quelle und Lizenz in `CREDITS.md` neben den Dateien.

Steht: der Ton. Sieben Aufnahmen liegen im Build, drei davon von Mixkit und vier unter CC0, mit
Quelle und Lizenz in `CREDITS.md` im Hauptordner. Der Hallenton ist der Hofton hinter einem
Tiefpass, alle Maschinen teilen sich eine Motorschleife und laufen je Art in eigener Tonhöhe.
Sechs weitere Aufnahmen kamen nach: Bruch, Sturz, Anlauf, Aufnehmen, Ablegen und Deckel, vier
davon CC0 und zwei von Mixkit. Der Sturz ist eine Aufnahme, die beim Urheber "tree chop fall
thud" heißt, also Rauschen im Geäst und dann der Aufschlag. Damit kommt jeder Ton im Spiel aus
einer Aufnahme, bis auf die Maschinenart-Schleifen, die sich eine teilen.

Offen bleibt die Kasse. Die `coin.wav` im Streaming-Ordner klingt besser als alles, was sich
unter CC0 finden ließ, und bleibt deshalb drin, obwohl ihre Herkunft nicht festgehalten ist. Sie
ist die letzte Datei ohne Nachweis, `crash.wav` und `lid.wav` sind ersetzt.

Dann der Maßstab. Durchsatz kommt über die Anzahl der Maschinen, nicht über ihr Tempo, also
bleibt der Preis je Maschine gleich und die Grenze sind Fläche, Strom und Wege. Jede einzelne
Maschine bekommt drei Upgradelinien zu je drei Stufen, Antrieb, Führung und Lager, Spielstand
Version 20 mit Migration. Maschinen dürfen in den Hof, mit Abschlag auf Tempo, Güte und Wartung,
solange kein Vordach darüber steht. Das Vordach steht im Katalog, rastet auf dem halben Meter
und wächst Kante an Kante. Der Hof wächst in gekauften Stufen, die Halle bis vierundzwanzig mal
zweiundzwanzig Meter, Zielgröße sechzig bis achtzig Maschinen.

Steht: der Maßstab. Jede Maschine hat drei Linien zu je drei Stufen, Antrieb, Führung und Lager,
und die Stufen hängen an der einen Maschine, nicht an der Firma. Spielstand 20 mit Migration, eine
alte Maschine kommt ohne Stufen zurück. Maschinen dürfen in den Hof: dort laufen sie ein Viertel
langsamer, verschleißen doppelt so schnell und bringen höchstens geschliffen, feinere Arbeit wartet
auf ein Dach. Das Vordach gibt es in zwei Größen, es rastet auf dem halben Meter und zwei davon
stoßen ohne Lücke aneinander. Die Halle wächst um Halle II, der Hof um Pflaster und zwei Stücke
Grund, alles gekaufte Stufen.

Steht: die Zielgröße. Halle III liegt nördlich der Halle, sechzehn Meter mal zehn, und bringt die
Werkstatt auf vierundzwanzig mal zweiundzwanzig Meter und dreihundertachtzig Quadratmeter, also
Platz für etwa achtzig Maschinen. Der Strom war dabei die Grenze, die vor der Fläche gegriffen
hätte: Akkuraum und Späneheizkraftwerk heben den vollen Ausbau von neunundfünfzig auf
hunderteinundvierzig Kilowatt. Die Stufentabelle im Entwurf steht jetzt auf den gebauten Maßen.

Dabei fiel auf, dass das Laufgitter fest auf zwanzig mal zweiundzwanzig Meter verdrahtet war und
Halle II gar nicht enthielt. Es deckt jetzt die ganze Werkstatt, und ein Test vergleicht jeden
Platz aus der Tabelle gegen seine vier Zahlen.

Fertig, wenn ein Spieler ohne Nachfrage sagen kann, woran er gerade arbeitet und was er als
Nächstes kauft.

Dauer: Wochen.

## M5 Wald und Holzarten

Steht: Sektoren als Ringe aus `sectors.json`, vier Stück, acht Holzarten verteilt. Forstrechte
als Kauf, ohne Recht bleibt der Baum stehen und sagt das auch. Rechte geben die Holzarten frei.
Nachwachsen behält den Sektor. Motorsäge als Werkzeug. Holzzukauf im Katalog, fünf Stämme in die
Gasse, achtzig Prozent über Wert.

Steht: der Wald liegt aus einer Saat. Jedes Band bekommt zwei Stücke, Ort, Radius und Holzarten
fallen aus Saat und Bandnummer, also sieht jede Werkstatt anders aus und Host und Gäste sehen
dieselbe. Ein Stück in der Zufahrt dreht eine Vierteldrehung weg. Spielstand Version 17.

Steht: die Kette aus dem Wald. Am Stück baut man einen Sammelplatz, der Stämme annimmt und sie
an Schubkarre oder Förderband weitergibt, und dazu einen Harvester, der im eigenen Stück fällt
und auf den Sammelplatz stapelt, bis er voll ist. Ohne Recht am Band läuft nichts, ohne
Sammelplatz gibt es keinen Harvester.

Damit ist die Holzbeschaffung vollständig automatisierbar: Hand, Motorsäge, Sammelplatz,
Harvester.

Fertig.

## M6 Lehrlinge, Aufträge, Schichtbetrieb

Steht: Schichtbetrieb. Der Spielstand weiß, wann er geschrieben wurde, und beim Laden läuft die
Werkstatt die Zeit nach, gekappt bei acht Stunden. Vollautomaten und Transport laufen, Handarbeit
steht. Spielstand Version 11.

Steht: die Auftragstafel neben der Tür. Angebote kommen von allein, mit Frist in Spielzeit und
Zuschlag auf den Standpreis, angenommen wird am Brett, abgeliefert aus der Kiste. Ruf steigt mit
jeder Lieferung und fällt mit jeder versäumten Frist, und die besseren Arten kommen erst mit Ruf.
Spielstand Version 12.

Steht: Leute. Angestellt am Brett, an eine Maschine gestellt im Maschinenfenster. Wer dort steht,
ist die Hand, auf die eine halbautomatische Maschine wartet, holt sich Material aus der Kiste und
bringt zurück, was herauskommt. Lohn stündlich, auch nachts, und ohne Lohn geht er. Der billige
verschneidet jedes zwölfte Stück, der Geselle kaum etwas. Spielstand Version 13.

Steht: Marktpreise. Jede Ware hat eine Laune, die alle zwei Stunden neu gezogen wird, und wer
alles auf einmal abgibt, drückt den Preis dieser Ware selbst. Spielstand Version 14.

Steht: die Versandrampe im Hof. Ein Kauf, der in die Welt gebaut wird, nimmt alles ab, was darauf
liegt, zahlt 86 Prozent vom Standpreis und verlädt auch nachts. Ein Band darf darauf enden.
Spielstand Version 15.

Steht: Meisterbriefe. Vier Einträge, die Ruf brauchen und Geld kosten: schnelleres Umrüsten,
angelernte Leute, Stammkunden, Frachtvertrag.

Steht: Wegfindung. Ein Gitter aus halben Metern über Halle und Hof, die Maschinen herausgestanzt,
A-Stern darüber. Die Leute laufen zwischen Kiste und Maschine hin und her, tragen sichtbar, und
wer unterwegs ist, hält nichts am Laufen. Körper aus Kisten, Beine im Takt der gelaufenen Meter.
Spielstand Version 16.

Damit ist M6 fertig.


Lehrlinge mit Wegfindung, Lohn, Fertigkeitsniveau und Fehlern. Auftragstafel mit Fristen in
Spielzeit, Ruf, Marktpreise, Versandrampe für den Großhandel. Schichtbetrieb für die Zeit, in der
niemand spielt, begrenzt auf acht Stunden. Meisterbrief-Perks.

Fertig, wenn man das Spiel schließen, am nächsten Tag starten und Fortschritt vorfinden kann.

Dauer: Monate.

## M7 Politur

Steht: Optionen und Tastenbelegung. Jede Taste ist umlegbar und liegt in den Einstellungen des
Rechners, nicht im Spielstand. Das Bild hat drei Stufen, die Schatten, Sichtweite und Windweite
setzen, dazu einen Schalter für den ganzen Bildschirm.

Steht: jede Maschinenart brummt ihre eigene Schleife, gebaut aus Name und Stufe, laut beim
Arbeiten und still beim Warten. Staub hängt in der Halle und wird dichter, je mehr läuft. Ein
fallender Baum stößt die Kamera an, je näher, desto stärker.

Steht: der Figureneditor. Neun Zahlen für Statur, Haut, Haar, Schnitt, Bart, Hemd und Hose,
daneben eine Schürze und etwas für den Kopf. Die Kleidung kommt aus `cosmetics.json` und öffnet
mit dem, was die Firma erreicht hat. Das Aussehen reist im Hallo-Paket und im Weltzustand mit und
steht im Spielstand beim Mann, also sehen alle denselben Menschen.

Steht: die Einführung. Sieben Schritte von der Axt bis zum ersten Förderband, eine Zeile unter dem
Geld, Punkte für den Fortschritt. Nichts ist gesperrt, jeder Schritt geht von allein weiter, und
wer schon alles kann, bekommt nichts gesagt. Spielstand Version 18.

Steht: ein kaputter Spielstand fällt auf die neueste Sicherung zurück und sagt es im Protokoll.
Migration und Balance laufen als Test und als Durchlauf mit dem balance-runner.

Steht: gebaut wird auf B, überall in der Werkstatt, aus der gemeinsamen Firmenkasse. Maschinen,
Förderbänder und die Kette draußen im Wald liegen in diesem Fenster. Werkzeug, was die Mannschaft
lernt, und Holz per Lieferung kauft ein Händler im Hof. Eine Bandstrecke wird in der Welt gezogen,
zwei Klicks, und kostet so viele Abschnitte wie hineinpassen. Ein Schraubenschlüssel dreht einen
Abschnitt um oder schaltet den Anzapf an Kiste, Stand und Sammelplatz. Spielstand Version 19,
Protokoll 3.

Steht: die Welt hat einen Rand. Eine Bergkette mit Schnee auf den hohen Gipfeln steht um das Tal,
dahinter eine unsichtbare Wand bei 112 Metern, damit niemand herausfällt. Bäume haben eine Hitbox
und lassen sich auch ohne Axt fällen. Der Holzstapel im Hof ist ein Lagerplatz und zeigt, was an
Stämmen da ist. Werkbank und Sägebock sind gebaut statt geklotzt, die Säge bewegt sich mit den
Zügen. Jedes Stück Holz fängt an der Werkbank beim gleichen Takt an. Schritte und Umgebungston,
drinnen anders als draußen. Die Einstellungen passen wieder auf ihre Karte, der Spielername wird
vor dem Hosten oder Beitreten gesetzt. Das Spiel hat ein eigenes Symbol in der Taskleiste. Die
Konsole liegt in jedem Build, bleibt aber ohne Hinweis auf F3.

Vorgezogen: die Oberfläche. Sie stand hier als Politur, aber poliert ist nichts, solange jedes
Fenster wie ein Editorwerkzeug aussieht. Der Umbau nach UI Toolkit liegt deshalb in M4.5.

Steht: Vorlagen im Figureneditor. Sechs fertige Figuren liegen in `content/looks.json`, dazu
drei Plätze, in die man sein eigenes Aussehen legt. Die Plätze stehen in den Einstellungen des
Rechners und nicht im Spielstand, weil das Gesicht zur Person gehört und nicht zur Firma. Was
eine Vorlage an Kleidung nennt, die Werkstatt aber noch nicht verdient hat, bleibt beim
Anziehen weg.

Steht: Arbeitskleidung wirkt. Jedes Stück trägt eine Wirkung aus `cosmetics.json`.
Leinenschürze und Lederschürze tragen zwei und fünf Kilo mehr, die Meisterschürze macht
Handarbeit zwölf Prozent schneller, der Gehörschutz halbiert die Sperre nach einem verhauenen
Hieb, der Schutzhelm bringt ein Fünftel mehr Biss am Baum, der Strohhut fünf Prozent an der
Hand. Gezählt wird nur, was die Firma erreicht hat: eine Meisterschürze ohne Ruf sieht gut aus
und tut nichts.

Steht: Licht am Arbeitsplatz. Jeder Raum bringt seine Lampen mit, und viereinhalb Meter um eine
Lampe herum sieht man genug zum Arbeiten. In Garage, Anbau, Scheune und Halle reicht das, die
beiden großen Hallen haben dunkle Enden. Draußen reicht der Tag. Wer weiter weg steht, steht
im Dunkeln, und das kostet: eine Hand verschneidet dort doppelt so viel auf dem Weg zur
Maschine, Handarbeit geht ein Zehntel langsamer, und die Maschinenkarte sagt es. Dagegen steht
die Arbeitslampe für sechzehn Euro, der Strahler für achtundvierzig, beide frei aufstellbar,
und am Ende die Verkabelung für neunhundertfünfzig, nach der in jedem Raum alle paar Meter eine
Lampe hängt. Die Zahlen liegen in `lamps.json` und `light.json`, Spielstand Version 21.

Steht: die Mannschaft läuft um die Wände herum. Das Laufgitter stanzt neben den Maschinen auch
die Wände und die Möbel aus, und was eine Wand ist, entscheidet ihre Höhe: der Sturz über einer
Tür heißt Wand und ist trotzdem ein Weg, also bleibt jede Tür offen, ohne dass jemand die Türen
aufzählt. Ein gekaufter Raum nimmt eine Wand weg, danach wird das Gitter neu gebaut. Der Befehl
`wege` sagt, ob der Platz begehbar ist, und läuft einen Weg zur Probe ab.

Steht: Vordächer und Lampen reisen im Weltzustand mit. Ein Gast sah vorher weder das eine noch
das andere und las zu einer Maschine unter dem Dach, sie stehe im Freien. Gelesen wird nur, was
sich geändert hat, sonst würde bei jedem Paket jedes Dach abgerissen und neu gebaut.

Vorgezogen: Deutsch und Englisch. Jeder Text liegt als Schlüssel in `content/lang/`, Englisch ist
der Standard, Deutsch die zweite Tabelle. Das stand hier, weil Politur am Ende kommt, ging aber
vor, weil jeder Satz, der später dazukommt, sonst zweimal geschrieben werden müsste.

Dauer: Monate.

## M8 Fertig werden

Steht: das Buch. In der Pause liegt eine Seite mit allem, was die Werkstatt getan hat, und
darunter dreißig Erfolge. Die Zahlen stehen unter Namen in `Scores`, und Buch wie Erfolg fragen
dieselbe Stelle, damit eine Zahl an beiden Orten dasselbe heißt. Ein Erfolg fällt, sobald seine
Zahl erreicht ist, und bleibt liegen, auch wenn die Zahl wieder sinkt: er sagt, was war. Er
gehört der Firma und nicht der Person, reist im Weltzustand mit, und wer gerade im Raum ist,
liest dieselbe Zeile. Ein Gast, der einer gewachsenen Werkstatt beitritt, liest die alten nicht
nach. Die Erfolge liegen in `awards.json`, Spielstand Version 22.

Kein Verkauf über Steam. Eine eigene AppID kostet einmalig hundert Dollar, eine Store-Seite
kostet Arbeit und Geld obendrauf, und das ist nicht das Ziel. Das Spiel bleibt kostenlos, wird
über GitHub verteilt und spielt über die öffentliche Test-App oder den direkten Beitritt. Die
Erfolge liegen deshalb im Spielstand und nicht bei Valve, wo sie ohne eigene AppID gar nicht
liegen könnten.

Steht: der Zwischenboden. Der Stahlbau hebt Halle III auf fünf Meter achtzig und legt über
die nördlichen sieben Meter einen Bretterboden in zwei Meter neunzig Höhe. Darunter bleibt die
Halle begehbar, darüber kommen Maschinen hin. Das Laufraster hat seitdem zwei Ebenen
übereinander, und die einzige Verbindung ist das oberste Feld der Treppe an der Westwand: wer
hinauf will, geht hinauf. Eine Maschine kennt ihre Ebene, zwei dürfen übereinander stehen, und
abgestellt wird dort, wo der Spieler steht. Bänder bleiben vorerst unten, der Aufzug kommt
später. Spielstand Version 23, alles Ältere steht unten.

Steht: der Aufzug. Ein Abschnitt mit gesetztem `Lifts` nimmt unten an und gibt eine Ebene höher
ab, Mast und Korb baut die Welt. Bänder kennen seitdem ihre Ebene, zwei Linien übereinander sind
zwei Linien, und der Aufzug ist die einzige Verbindung. Steht oben nichts, was annimmt, staut er
sich, statt die Pakete in die Halle zu werfen. Zu kaufen gibt es ihn erst, wenn der Stahl steht.

Steht: Beitritt über Steam ohne Code. Der Gastgeber lädt über das Steam-Fenster ein, der Gast
sieht im Menü die Freunde mit offener Werkstatt und geht hin. Eine angenommene Einladung reicht
auch bei geschlossenem Spiel, weil `+connect_lobby` beim Start gelesen wird. Die Bibliothek liegt
seit dem 23. Dezember 2026 im Projekt, `WW_STEAM` steht, und eine echte Lobby ist auf- und
wieder zugegangen. Ein Spiel zu zweit über Steam steht noch aus, dafür braucht es zwei Rechner.

Steht: die Leiter am Drehen. Bis hierher machte nur der Spieler selbst Dübel, an einer von zwei
Bänken, und damit hing die Decke des ganzen Werks an zwei Paar Händen. Jetzt stehen Halbautomat,
Rundstabfräse und CNC-Drehautomat in `machines.json`, mit eigenen Rezepten, steigendem Preis,
steigendem Strombedarf und sinkender Zeit je Dübel. Die vier Stufen von Hand bis Vollautomatik
gibt es damit auch für das Produkt, das dem Spiel den Namen gibt.

Steht: die Preise des Handels liegen im Inhalt. `market.json` hält Güte-Faktoren, Marktrahmen,
Menge bis zur Halbierung, Boden, Rampenabschlag und Lieferaufschlag. Die Menge bis zur
Halbierung steht jetzt bei sechstausend statt sechshundert Stück: vorher lag der Preis nach einer
halben Stunde Handarbeit auf dem Boden und blieb dort für den Rest des Spiels, jetzt antwortet
der Handel bis hinauf zu fünftausend Stück die Stunde. Die Aufträge nehmen das Vier- bis
Fünffache ab, damit das besser zahlende Ventil nicht nur Zierde ist.

Steht: das Sägewerk. Die achte und letzte Ausbaustufe, und die einzige, die keine Wand
durchbricht: ein eigenes Gebäude in der Ecke zwischen Halle III und dem östlichen Grund, neun mal
neun, fünf Meter hoch, mit einem Tor und einem überdachten Weg hinüber. Die Ostwand der dritten
Halle bekommt dafür eine Tür, und sie bekommt sie auch dann wieder, wenn der Stahlbau die Halle
danach noch einmal neu hochzieht. Drinnen stehen Blockbandsäge und Gattersäge, die einzigen
Maschinen, für die anderswo kein Platz ist, und sie holen fünf und sechs Kanthölzer aus dem
Stamm statt drei.

Steht: das obere Ende der Preisleiter. Alles Kaufbare zusammen kostete fünfzigtausend Euro, und
ein Werk mit voller Linie verdient das in sechs Stunden. Stahlboden, Blockheizkraftwerk und
Sägewerk kosten jetzt neun-, zweiundzwanzig- und dreißigtausend statt vier-, acht- und
neuntausend, und die Bündelmaschine neunhundert statt zweihundertvierzig, weil sie den Ertrag
eines großen Werks allein verdreifacht. Akt IV dauert damit rund vierundzwanzig Stunden statt
vier.

Steht: der Dübel hat eine Größe. Sechs Durchmesser mal fünf Längen stehen als eigene Waren im
Inhalt, mit Zeitfaktor, Preis und Sägemehl je Größe, und die beiden dicksten verlangen eine Bank
mit Antrieb. Am Gerät schaltet ein Druck auf die nächste Größe, die diese Maschine drehen kann,
und mitten im Lauf kostet das Rüstzeit. Der Markt rechnet jede Größe für sich, also fallen
dreißig Sorten langsamer im Preis als eine.

Steht: die Verpackung bis zur Palette. Fünfzig Dübel sind ein Bündel, zehn Bündel ein Karton,
zwanzig Kartons eine Palette, also zehntausend Dübel in einem Stück. Von Hand an der Werkbank,
dann Zählwaage, Bündelmaschine, Kartonpresse und Palettierer, und eine Palette trägt niemand mit
den Händen. Der Handel zählt Stücke, darum hält jede Stufe den Preis weiter oben.

Steht: der Durchgang vor dem ersten Abend mit Freunden, Version 0.4.5. Alles einmal geprüft und
gerichtet, was die Teile bisher trennte. Türen und Durchgänge sind offen, Bäume und Lose auf dem
Boden gehören dem Kern und stehen im Spielstand, die ersten Stunden sind auf Handarbeit
ausgelegt, Verpacken umgeht den Markt nicht mehr, dicke Dübel kosten mehr Holz, und Fristen
stehen, solange das Spiel zu ist. Spielstand Version 25.

Steht: Coop neu gebaut. Boden, Ablagen, Bäume, Stationen, Töne und Hände sind für alle dieselben.
Ein Gast behält seine eigene Firma und in jeder fremden seinen Rucksack, und wenn der Host geht,
steht im Menü warum. Geprüft mit einem Host und drei Gästen als vier laufende Spiele auf einem
Rechner.

Steht: der neue Anstrich. Lampen mit Schirm statt weißer Würfel, Farbe an den Maschinen, Wald und
Berge mit Kanten, Gras, und keine überbelichtete Halle nach dem Laden.

Steht: die erste Liste aus dem eigenen Spielen. Der Holzstapel im Hof hat sein eigenes Lager,
Getragenes liegt vor dem Körper und nicht darin, die Figuren haben Gesichter, jede Holzart hat
ihren eigenen Baum, Hinweise stehen oben statt in der Mitte, und Händler und Baumenü sind neu
gebaut, mit Seiten, Karten und Bildern. Spielstand Version 26, Protokoll 6.

Steht: die zweite Liste aus dem eigenen Spielen. Minispiele antworten beim Gast sofort, ins Netz
geht nur noch, was sich geändert hat, und E wird einmal gedrückt statt gehalten. Die Axt schwingt
sichtbar, in den Kisten lässt sich ziehen, über jedem Fach steht der Name. Die Auftragstafel hängt
beschriftet innen und außen, und gut dreihundert Knöpfe und Hinweise sagen jetzt, was sie tun.
Protokoll 7. Von Hand gedrehte Dübel lassen sich schleifen, Spielstand Version 27.
Beide Listen zusammen sind Version 0.4.6.

Offen: der erste Abend mit Freunden und was er zeigt, ein Spiel zu zweit über Steam, Inhalte für
die Zeit nach der Vollautomatik, eine Geldsenke, die nicht endet, Mod-Ordner.

Dauer: Monate.

## Einordnung

So wie beschrieben ist das ein Mehrjahresprojekt. Die Reihenfolge ist die Versicherung dagegen:
Nach M1 weißt du innerhalb weniger Wochen, ob der Kern trägt, und nach M2 kannst du mit Freunden
spielen. Alles danach ist Ausbau und kein Risiko mehr.

Wenn der Umfang zu groß wird, wird in dieser Reihenfolge gekürzt: M8, dann die Politur aus M7,
dann die Zahl der Holzarten, dann Lehrlinge, dann Halle II. Nie gekürzt werden das
Drechsel-Minispiel, die vier Automatisierungsstufen und Coop.
