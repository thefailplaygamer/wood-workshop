# Verteilen

Freunde brauchen eine Datei: `WoodWorkshopLauncher.exe`. Sie legen sie irgendwohin, wo sie
liegen bleiben darf, und starten sie. Der Launcher holt das Spiel selbst, legt es in einen
Unterordner `spiel` und startet es. Bei jedem weiteren Start fragt er GitHub, ob es etwas
Neueres gibt, und holt es, bevor er startet. Kein Installer, keine Laufzeitumgebung, kein Konto.

Spielstände liegen nicht im Spielordner, sondern unter
`%USERPROFILE%\AppData\LocalLow\Lurybu\Wood Workshop\Saves`. Darum kann der Launcher den ganzen
Spielordner austauschen, ohne dass jemand seine Werkstatt verliert.

## Eine neue Version herausgeben

```
powershell -ExecutionPolicy Bypass -File tools/release.ps1 -Version 0.2.0 -Notes "Maschinen" -Push
```

Das baut das Spiel, packt es, baut den Launcher und hängt beides an eine Veröffentlichung mit
dem Namen `v0.2.0`. Ohne `-Push` wird nur gebaut und gepackt, damit man vorher hineinsehen kann.

Die Versionsnummer wandert dabei in die Projekteinstellungen, der Launcher vergleicht sie mit
dem Namen der neuesten Veröffentlichung. Darum muss der Name immer `v` plus Versionsnummer sein.

## Was der Launcher nicht tut

Er aktualisiert sich nicht selbst. Wenn am Launcher etwas geändert wird, muss jeder die neue
Exe einmal von Hand herunterladen. Das steht dann in den Notizen der Veröffentlichung.

## Der Shader-Anker

Die Werkstatt wird aus Code gebaut, deshalb zeigt in einem Build kein Asset auf einen Shader,
und Unity wirft alle Shader weg, die niemand braucht. Im Editor fällt das nicht auf, im Build
stand die Halle ohne eine einzige Oberfläche da. `Assets/_Project/Resources/lit_vorlage.mat`
hält den URP-Shader fest. Wer die Datei löscht, baut ein unsichtbares Spiel. Neu anlegen lässt
sie sich im Editor über das Menü `Wood Workshop/Shader festnageln`.
