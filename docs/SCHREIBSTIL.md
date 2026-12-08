# Schreibstil

Gilt für alles Geschriebene in diesem Projekt: Readme, Dokumentation, Commit-Nachrichten,
Code-Kommentare, Log-Ausgaben, Menütexte, Tooltips, Auftragstexte, Erfolge, Steam-Store-Texte.

Grund: Texte sollen nicht nach Maschine klingen. Wer das Spiel spielt oder das Repo öffnet,
soll den Eindruck haben, dass da jemand sitzt, der Holz mag und weiß, wovon er redet.

## Verbotene Zeichen

| Zeichen | Statt dessen |
|---|---|
| Gedankenstrich `-` `–` `—` als Satzeinschub | Komma, Doppelpunkt, Punkt oder Klammer |
| Mittelpunkt `·` als Trenner | Komma oder Zeilenumbruch |
| Auslassungspunkte `...` | Satz zu Ende schreiben |
| Ausrufezeichen in UI-Texten | Punkt |
| Emoji in Dokumentation, Überschriften, UI | nichts |

Bindestriche in zusammengesetzten Wörtern sind normal und bleiben: Dübel-Fräse, Coop-Modus,
First-Person. Verboten ist der Strich als Ersatz für einen Nebensatz.

## Verbotene Floskeln

Deutsch: In der heutigen Zeit, Es ist wichtig zu beachten, Es sei angemerkt, Zusammenfassend
lässt sich sagen, Letztendlich, Darüber hinaus, Nicht zuletzt, Zu guter Letzt, Tauchen wir ein,
auf das nächste Level, eine echte Reise, die Welt von, spannende Möglichkeiten, nahtlos,
robust, umfassend, ganzheitlich, revolutionär, maßgeschneidert, kinderleicht.

Englisch (Code-Kommentare, Commits): delve, leverage, seamless, robust, comprehensive,
elevate, unleash, harness, navigate the landscape, testament to, it is worth noting,
that said, in conclusion, dive in.

Satzmuster, die rausfliegen: "Nicht nur X, sondern auch Y". Dreierketten aus Gewohnheit
("schnell, einfach und zuverlässig"). Der Schlussabsatz, der nur wiederholt, was oben steht.
Übergangswörter am Satzanfang, die nichts verbinden.

## Form

Satzlängen wechseln. Ein kurzer Satz nach einem langen tut gut. Absätze dürfen
unterschiedlich lang sein, drei gleich lange Blöcke hintereinander klingen generiert.

Listen nur, wenn es wirklich eine Liste ist. Wo zwei Sätze reichen, keine Bullets.
Tabellen für Zahlen und Daten, nicht für Argumente.

Fettschrift sparsam. Nicht jeder Listenpunkt braucht ein fettes Stichwort am Anfang.

## Nichts Selbstverständliches erklären

Die größte Quelle für Maschinentext ist überflüssige Erklärung. Wer ein Spiel startet, weiß,
wie eine Tür funktioniert.

| Falsch | Richtig |
|---|---|
| "Drücke E, um mit der Drechselbank zu interagieren und so den Drehvorgang zu starten." | "[E] Drechselbank" |
| "Klicke auf Kaufen, um den Artikel für 450 Euro zu erwerben." | "450 Euro" |
| "Dieses Upgrade erhöht die Geschwindigkeit, wodurch du schneller produzieren kannst." | "Vorschub plus 25 Prozent" |
| "Herzlichen Glückwunsch, du hast deinen ersten Dübel hergestellt." | "Erster Dübel" |

Kurze Tastenhinweise sind erwünscht: "[E] Werkbank öffnen", "[F] Licht", "[Halten] Schleifen".
Sie sagen in drei Worten, was passiert. Verboten ist der ausformulierte Satz, der dieselbe
Information auf zwei Zeilen breittritt.

Erklärt wird nur, was man nicht raten kann: Umrüstzeiten, Qualitätsstufen, warum eine Maschine
stillsteht.

## Ton im Spiel

Werkstattsprache. Knapp, sachlich, gelegentlich trocken. Keine Begeisterung, kein Lob für
Selbstverständliches, keine Anrede als Kunde.

Auftrag: "Tischlerei Brand, 500 Buchendübel 8x40, geschliffen. Zahlt 340 Euro. Drei Tage."
Nicht: "Ein spannender neuer Auftrag wartet auf dich."

Maschine blockiert: "Rohlinge fehlen." Nicht: "Diese Maschine kann aktuell leider nicht
produzieren, da keine Materialien im Eingang vorhanden sind."

Unfall: "Daumen. Erste Hilfe am Schrank." Nicht: "Autsch, das hat wehgetan."

## Logs und Fehlermeldungen

Was passiert ist, was betroffen ist, fertig. Keine Entschuldigung, kein Vorschlag, den sich
niemand gewünscht hat.

```
[Save] woodworkshop_01.json geschrieben, 1,4 MB, 412 ms
[Content] machines.json Zeile 88: Rezept verweist auf unbekanntes Item "dowel_14"
[Net] Spieler Jonas verbunden, Lobby 7 von 10
```

## Commits und Repo

Commit-Nachrichten auf Englisch, knapp, im Imperativ: `add lathe minigame`, `fix save migration
for schema 3`. Keine Fließtexte, keine Signaturen, keine Werbung für benutzte Werkzeuge.

Niemals wird eine KI als Autor, Contributor, Co-Author oder in den Credits genannt.
Autor ist Lurybu.
