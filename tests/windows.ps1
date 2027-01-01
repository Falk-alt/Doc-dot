# Essai complet de DocDot.exe sur un vrai Windows : installation, clic droit, desinstallation, memoire.
# Concu pour la machine jetable de GitHub Actions. NE PAS lancer sur un PC ou DocDot est deja installe.
param([Parameter(Mandatory)][string]$Programme)
$ErrorActionPreference = 'Stop'
if (-not $env:GITHUB_ACTIONS) { throw 'Reserve a GitHub Actions : ce script installe puis desinstalle DocDot.' }
$env:DOCDOT_MUET = '1'
$env:DOCDOT_LANGUE = 'en'
$Base = Join-Path $env:LOCALAPPDATA 'DocDot'
$exe  = Join-Path $Base 'DocDot.exe'
$menu = 'HKCU:\Software\Classes\Directory\shell\DocDot'
$script:echecs = 0

function Verifier([string]$nom, [bool]$condition) {
    if ($condition) { Write-Host "OK   $nom" } else { $script:echecs++; Write-Host "::error::ECHEC $nom" }
}
function Attendre([scriptblock]$condition, [int]$secondes = 15) {
    $fin = (Get-Date).AddSeconds($secondes)
    while ((Get-Date) -lt $fin) { if (& $condition) { return $true }; Start-Sleep -Milliseconds 100 }
    return $false
}
function Lancer([string]$fichier, [string]$arguments) {
    $p = Start-Process -FilePath $fichier -ArgumentList $arguments -PassThru
    if (-not $p.WaitForExit(120000)) { throw "Bloque : $fichier $arguments" }
    return $p
}
# Execute la ligne de commande exactement comme l'Explorateur la lit dans le registre.
function Cliquer([string]$numero, [string]$dossier) {
    $ligne = (Get-ItemProperty -LiteralPath "$menu\shell\$numero\command").'(default)'
    if ($ligne -notmatch '^"([^"]+)"\s+(.*)$') { throw "Commande illisible : $ligne" }
    [void](Lancer $Matches[1] ($Matches[2].Replace('%1', $dossier)))
}
function Libelle([string]$numero) { (Get-ItemProperty -LiteralPath "$menu\shell\$numero").MUIVerb }
function Ini([string]$d) { $f = Join-Path $d 'desktop.ini'; if (Test-Path -LiteralPath $f) { Get-Content -Raw -Force -LiteralPath $f } else { '' } }
function Memoire([string]$nom, $p) {
    $p.Refresh()
    Write-Host ("::notice::Memoire {0} : {1:N0} Mo utilises ({2:N0} Mo prives)" -f $nom, ($p.WorkingSet64 / 1MB), ($p.PrivateMemorySize64 / 1MB))
}

$essai = Join-Path $env:RUNNER_TEMP 'Dossier d''été'
New-Item -ItemType Directory -Force $essai | Out-Null
Add-Type -AssemblyName System.Drawing
$image = New-Object Drawing.Bitmap 400, 300; $g = [Drawing.Graphics]::FromImage($image); $g.Clear([Drawing.Color]::SteelBlue); $g.Dispose()
$image.Save((Join-Path $essai 'photo.png')); $image.Dispose()
[IO.File]::WriteAllBytes((Join-Path $essai 'gros.bin'), (New-Object byte[] 3000000))

# --- Installation
Verifier 'installation' ((Lancer (Resolve-Path $Programme) 'installer').ExitCode -eq 0)
Verifier 'programme copie' (Test-Path -LiteralPath $exe)
Verifier 'police et licence' ((Test-Path "$Base\Inter-SemiBold.ttf") -and (Test-Path "$Base\Inter-LICENCE.txt"))
Verifier 'icones du menu' (@(Get-ChildItem "$Base\icones\*.ico").Count -eq 7)
Verifier '11 entrees au clic droit' (@(Get-ChildItem -LiteralPath "$menu\shell").Count -eq 11)
Verifier 'menu en anglais' ((Libelle '01') -eq 'Red' -and (Libelle '11') -eq 'Remove dot')
Verifier 'demarrage avec Windows' ((Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run').DocDot -eq "`"$exe`" agent")
Verifier 'applications installees' ((Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\DocDot').DisplayVersion -eq '7.0.0')
Verifier 'application en fond lancee' (Attendre { Get-Process DocDot -ErrorAction SilentlyContinue })

# --- Clic droit
$chrono = [Diagnostics.Stopwatch]::StartNew()
Cliquer '05' $essai
Verifier 'clic Bleu : pastille posee' (Attendre { (Ini $essai) -match '_Bleu_' })
Write-Host ("::notice::Couleur posee en {0} ms apres le clic" -f $chrono.ElapsedMilliseconds)
Verifier 'icone creee' (((Ini $essai) -match 'IconResource=(.+\.ico),0') -and (Test-Path -LiteralPath $Matches[1]))
[IO.File]::WriteAllBytes((Join-Path $essai 'ajout.bin'), (New-Object byte[] 48000000))
Verifier 'poids mis a jour tout seul' (Attendre { @(Get-ChildItem "$Base\apercus\*.sig" | Where-Object { (Get-Content -Raw $_) -match '\|49 MB\|' }).Count -eq 1 })
Start-Sleep -Seconds 20
$agent = Get-Process DocDot | Select-Object -First 1
Memoire 'version .exe' $agent
$autre = Join-Path $env:RUNNER_TEMP 'Dossier voisin'
New-Item -ItemType Directory -Force $autre | Out-Null
Cliquer '04' $autre
Verifier 'clic Vert sur un autre dossier' (Attendre { (Ini $autre) -match '_Vert_pastille_' })
Cliquer '10' $essai
Verifier 'style : le dossier clique passe en couleur' (Attendre { (Ini $essai) -match '_Bleu_plein_' })
Start-Sleep -Seconds 3
Verifier 'style : le voisin ne bouge pas' ((Ini $autre) -match '_Vert_pastille_')
Cliquer '11' $autre
Verifier 'clic Retirer sur le voisin' (Attendre { -not (Test-Path -LiteralPath (Join-Path $autre 'desktop.ini')) })
Cliquer '11' $essai
Verifier 'clic Retirer' (Attendre { -not (Test-Path -LiteralPath (Join-Path $essai 'desktop.ini')) })
Cliquer '01' $essai
Verifier 'clic Rouge' (Attendre { (Ini $essai) -match '_Rouge_' })

# --- Reinstallation en francais par-dessus
$env:DOCDOT_LANGUE = 'fr'
# La police reste tenue comme par une ancienne application qui n'a pas fini de se fermer.
$tenue = [IO.File]::Open((Join-Path $Base 'Inter-SemiBold.ttf'), 'Open', 'Read', 'Read')
Verifier 'reinstallation' ((Lancer (Resolve-Path $Programme) 'installer').ExitCode -eq 0)
$tenue.Close()
Verifier 'menu en francais' ((Libelle '01') -eq 'Rouge' -and (Libelle '11') -eq 'Retirer la pastille')
# [char] : l'attendu reste juste quel que soit l'encodage de ce fichier.
$accents = @("Actualiser l'aper$([char]0xE7)u", "Pastille ou dossier color$([char]0xE9)")
Verifier 'menu en francais : accents' ((Libelle '09') -eq $accents[0] -and (Libelle '10') -eq $accents[1])
Verifier 'poids en francais' (Attendre { @(Get-ChildItem "$Base\apercus\*.sig" | Where-Object { (Get-Content -Raw $_) -match '\|49 Mo\|' }).Count -eq 1 })

# --- Desinstallation, lancee comme depuis la liste des applications
[void](Lancer $exe 'desinstaller')
Verifier 'fichiers supprimes' (Attendre { -not (Test-Path -LiteralPath $Base) } 30)
Verifier 'menu retire' (-not (Test-Path -LiteralPath $menu))
Verifier 'demarrage retire' ($null -eq (Get-ItemProperty 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Run' -ErrorAction SilentlyContinue).DocDot)
Verifier 'liste des applications nettoyee' (-not (Test-Path 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\DocDot'))
Verifier 'dossier rendu' (-not (Test-Path -LiteralPath (Join-Path $essai 'desktop.ini')))

# --- Comparaison : la memoire de l'ancienne application en PowerShell, dans les memes conditions
Remove-Item -LiteralPath (Join-Path $essai 'ajout.bin')
$scripts = Join-Path $env:RUNNER_TEMP 'scripts'
New-Item -ItemType Directory -Force $scripts | Out-Null
Copy-Item app\moteur\DocDot.cs, app\moteur\DocDot.ps1 $scripts
Copy-Item app\moteur\Inter-SemiBold.ttf (New-Item -ItemType Directory -Force $Base)
$ps = Start-Process powershell.exe -PassThru -WindowStyle Hidden -ArgumentList "-NoProfile -ExecutionPolicy Bypass -File `"$scripts\DocDot.ps1`" agent"
Verifier 'ancienne application lancee' (Attendre { Test-Path "$Base\file" } 30)
Set-Content -LiteralPath "$Base\file\1.ask" -Value 'couleur', 'Bleu', $essai -Encoding Unicode
Verifier 'ancienne application : pastille' (Attendre { (Ini $essai) -match '_Bleu_' } 30)
Start-Sleep -Seconds 20
Memoire 'version scripts' $ps
Set-Content -LiteralPath "$Base\file\2.ask" -Value 'quitter' -Encoding Unicode
[void]$ps.WaitForExit(10000)

# --- Version en scripts : celle que les gens telechargent aujourd'hui
function Scripts([string]$action) { & powershell.exe -NoProfile -ExecutionPolicy Bypass -File app\Installer.ps1 -Action $action | Out-Host }
foreach ($l in @('en', 'Red', 'Remove dot'), @('fr', 'Rouge', 'Retirer la pastille')) {
    $env:DOCDOT_LANGUE = $l[0]
    Scripts 'Installer'
    Verifier "scripts ($($l[0])) : menu" ((Libelle '01') -eq $l[1] -and (Libelle '11') -eq $l[2])
    if ($l[0] -eq 'fr') { Verifier 'scripts (fr) : accents du menu' ((Libelle '09') -eq $accents[0] -and (Libelle '10') -eq $accents[1]) }
    Verifier "scripts ($($l[0])) : application lancee" (Attendre { Test-Path "$Base\agent.lock" } 30)
    & wscript.exe "$Base\Lanceur.vbs" couleur Vert $essai
    Verifier "scripts ($($l[0])) : pastille" (Attendre { (Ini $essai) -match '_Vert_' } 30)
    & wscript.exe "$Base\Lanceur.vbs" style $essai
    Verifier "scripts ($($l[0])) : style de ce dossier" (Attendre { (Ini $essai) -match '_Vert_plein_' } 30)
    # Mise a jour par-dessus, police encore tenue. Installer.ps1 affiche ses erreurs sans code de sortie.
    $tenue = [IO.File]::Open((Join-Path $Base 'Inter-SemiBold.ttf'), 'Open', 'Read', 'Read')
    $sortie = & powershell.exe -NoProfile -ExecutionPolicy Bypass -File app\Installer.ps1 -Action Installer *>&1 | Out-String
    $tenue.Close()
    Write-Host $sortie
    Verifier "scripts ($($l[0])) : mise a jour" ($sortie -notmatch 'ERREUR :|ERROR:')
    # La nouvelle application met quelques secondes a demarrer : on l'attend avant de desinstaller.
    Verifier "scripts ($($l[0])) : application relancee" (Attendre { Test-Path "$Base\agent.lock" } 30)
    $sortie = & powershell.exe -NoProfile -ExecutionPolicy Bypass -File app\Installer.ps1 -Action Desinstaller *>&1 | Out-String
    Write-Host ("::notice::Desinstallation : {0} | reste : {1}" -f ($sortie -replace '\s+', ' '), (@(Get-ChildItem -LiteralPath $Base -Recurse -ErrorAction SilentlyContinue | ForEach-Object Name) -join ', '))
    Verifier "scripts ($($l[0])) : desinstallation" (-not (Test-Path -LiteralPath $Base) -and -not (Test-Path -LiteralPath $menu))
    Verifier "scripts ($($l[0])) : dossier rendu" (-not (Test-Path -LiteralPath (Join-Path $essai 'desktop.ini')))
}

if ($script:echecs) { Write-Host "$($script:echecs) echec(s)"; exit 1 }
Write-Host '::notice::Installation, clic droit et desinstallation reussis sur Windows'
