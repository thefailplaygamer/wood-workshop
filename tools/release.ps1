# Baut das Spiel, packt es ein und haengt es an eine GitHub-Veroeffentlichung.
# Der Launcher der Freunde sieht sie beim naechsten Start und holt sie sich.
#
#   powershell -ExecutionPolicy Bypass -File tools/release.ps1 -Version 0.2.0 -Notes "Maschinen"
#
# Ohne -Push wird nur gebaut und gepackt, nichts geht ins Netz.

param(
    [Parameter(Mandatory = $true)][string]$Version,
    [string]$Notes = "",
    [switch]$Push,
    [string]$Unity = "C:\Program Files\Unity\Hub\Editor\6000.3.24f1\Editor\Unity.exe"
)

$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$dist = Join-Path $root "dist"
$game = Join-Path $dist "win64"
$zip = Join-Path $dist "wood-workshop-win64.zip"
$launcher = Join-Path $dist "launcher"

if (-not (Test-Path $Unity)) { throw "Unity liegt nicht unter $Unity" }

Write-Host "Version $Version"

# --- das Spiel ---------------------------------------------------------------
if (Test-Path $game) { Remove-Item $game -Recurse -Force }

$log = Join-Path $dist "build.log"
New-Item -ItemType Directory -Force -Path $dist | Out-Null

# Das Protokoll vom letzten Mal muss weg, sonst steht der Erfolg von gestern darin und die
# Pruefung unten ist zufrieden, bevor Unity ueberhaupt gebaut hat.
if (Test-Path $log) { Remove-Item $log -Force }

Write-Host "Baut das Spiel, das dauert eine Minute."
# Unity ist ein Fenster-Programm. Beim Aufrufoperator laeuft die naechste Zeile schon los,
# waehrend Unity noch baut, darum Start-Process mit -Wait. Start-Process haengt die Argumente
# ungeschuetzt aneinander, also kommen die Anfuehrungszeichen um jeden Pfad von Hand, sonst
# bricht der Projektpfad am Leerzeichen.
$call = @(
    "-batchmode", "-quit", "-nographics",
    "-projectPath", "`"$root`"",
    "-executeMethod", "WoodWorkshop.EditorTools.BuildTools.Windows",
    "-wwVersion", $Version,
    "-wwOut", "`"$game`"",
    "-logFile", "`"$log`"",
    "-accept-apiupdate")
Start-Process -FilePath $Unity -ArgumentList $call -Wait -NoNewWindow

# Unity gibt auch nach einem gelungenen Build eine Eins zurueck, wenn die Lizenz beim
# Herunterfahren meckert. Was zaehlt, ist das Protokoll und was im Ordner liegt.
$said = $false
for ($i = 0; $i -lt 40; $i++) {
    try {
        $text = Get-Content -LiteralPath $log -Raw -ErrorAction Stop
        if ($text -and $text.Contains("[Build] Succeeded")) { $said = $true; break }
    } catch { }
    Start-Sleep -Milliseconds 500
}

if (-not $said) { throw "Der Build ist schiefgegangen, siehe $log" }
# Die frischen Dateien sind manchmal eine Sekunde lang nicht zu sehen, waehrend der
# Virenscanner sie anfasst.
function Wait-ForFile($path, $what) {
    for ($i = 0; $i -lt 20; $i++) {
        if (Test-Path -LiteralPath $path) { return }
        Start-Sleep -Milliseconds 500
    }
    throw $what
}

Wait-ForFile (Join-Path $game "WoodWorkshop.exe") "Keine Exe im Build"
Wait-ForFile (Join-Path $game "version.txt") "Keine Version im Build"

# Unity sagt selbst, dass das nicht mitgeliefert werden soll.
Get-ChildItem $game -Filter "*BurstDebugInformation_DoNotShip" -Directory -ErrorAction SilentlyContinue |
    ForEach-Object { Remove-Item $_.FullName -Recurse -Force }

Write-Host "Packt ein."
Add-Type -AssemblyName System.IO.Compression.FileSystem
if (Test-Path $zip) { Remove-Item $zip -Force }
[System.IO.Compression.ZipFile]::CreateFromDirectory(
    $game, $zip, [System.IO.Compression.CompressionLevel]::Optimal, $false)

# --- der Launcher ------------------------------------------------------------
Write-Host "Baut den Launcher."
& dotnet publish (Join-Path $root "launcher\WoodWorkshopLauncher") -c Release -o $launcher --nologo
if ($LASTEXITCODE -ne 0) { throw "Der Launcher ist schiefgegangen" }

$exe = Join-Path $launcher "WoodWorkshopLauncher.exe"

"{0} MB Spiel, {1} MB Launcher" -f [int]((Get-Item $zip).Length / 1MB), [int]((Get-Item $exe).Length / 1MB) |
    Write-Host

# --- veroeffentlichen --------------------------------------------------------
if (-not $Push) {
    Write-Host ""
    Write-Host "Fertig gepackt, nichts hochgeladen. Mit -Push geht es raus."
    exit 0
}

$title = "Wood Workshop $Version"
if ($Notes -ne "") { $title = "$title, $Notes" }

$text = @"
Zum Spielen reicht der Launcher. Einmal herunterladen, hinlegen, wo er liegen bleiben darf, und
starten. Er holt sich das Spiel selbst und von da an auch jede neue Version.

Das Zip ist das Spiel allein, falls jemand lieber ohne Launcher auspackt.
"@

Write-Host "Laedt hoch."
& gh release create "v$Version" $zip $exe --title $title --notes $text
if ($LASTEXITCODE -ne 0) { throw "gh hat nicht gewollt" }

Write-Host "Draussen als v$Version."
