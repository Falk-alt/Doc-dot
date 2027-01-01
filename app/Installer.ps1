param([ValidateSet('Installer','Desinstaller','MenuDirect')][string]$Action = 'Installer')
$ErrorActionPreference = 'Stop'
$Base      = Join-Path $env:LOCALAPPDATA 'DocDot'
$Ancien    = Join-Path $env:LOCALAPPDATA 'CouleursDossiers'
$Cle       = 'Software\Classes\Directory\shell\DocDot'
$CleAncien = 'Software\Classes\Directory\shell\CouleurDossier'
$Menu11    = 'Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}'
$HKCU      = [Microsoft.Win32.Registry]::CurrentUser
$Demarrage = 'Software\Microsoft\Windows\CurrentVersion\Run'

# Langue : francais si Windows est en francais, anglais sinon (comme le moteur). DOCDOT_LANGUE force le choix.
$Langue = $env:DOCDOT_LANGUE
if ($Langue -notin 'fr', 'en') { $Langue = if ((Get-UICulture).TwoLetterISOLanguageName -eq 'fr') { 'fr' } else { 'en' } }
function T([string]$fr, [string]$en) { if ($Langue -eq 'en') { $en } else { $fr } }

# Demande a l'application residente de se fermer et attend qu'elle l'ait fait.
function Arreter {
    $verrou = "$Base\agent.lock"
    if (-not (Test-Path -LiteralPath $verrou)) { return }
    [void][IO.Directory]::CreateDirectory("$Base\file")
    Set-Content -LiteralPath "$Base\file\0000-quitter.ask" -Value 'quitter'
    foreach ($essai in 1..40) {
        try { Remove-Item -LiteralPath $verrou -Force; break } catch { Start-Sleep -Milliseconds 250 }
    }
    Remove-Item -LiteralPath "$Base\file\0000-quitter.ask" -Force -ErrorAction SilentlyContinue
    if (Test-Path -LiteralPath $verrou) { throw (T 'DocDot est encore ouvert. Redemarre le PC puis recommence.' 'DocDot is still open. Restart your PC and try again.') }
}

# Reessaie pendant 10 s : l'ancienne application peut tenir un fichier un instant apres avoir rendu son verrou.
function Reessayer([scriptblock]$geste) {
    foreach ($essai in 1..40) {
        try { & $geste; return } catch { if ($essai -eq 40) { throw }; Start-Sleep -Milliseconds 250 }
    }
}

# Copie un fichier du moteur. Un fichier deja identique (la police) est laisse en place.
function Copier([string]$nom) {
    $source = Join-Path $PSScriptRoot "moteur\$nom"
    $cible = Join-Path $Base $nom
    if ((Test-Path -LiteralPath $cible) -and (Get-FileHash -LiteralPath $source).Hash -eq (Get-FileHash -LiteralPath $cible).Hash) { return }
    Reessayer { Copy-Item -LiteralPath $source -Destination $cible -Force }
    Unblock-File -LiteralPath $cible
}

# Lance le moteur sans boite de dialogue et renvoie son code (0 = tout va bien).
function Moteur([string[]]$commande) {
    $env:DOCDOT_MUET = '1'
    & powershell.exe -NoProfile -ExecutionPolicy Bypass -File "$Base\DocDot.ps1" $commande | Out-Host
    $code = $LASTEXITCODE
    $env:DOCDOT_MUET = $null
    return $code
}

function Entree([string]$num, [string]$texte, [string]$commande, [string]$icone, [bool]$separateur) {
    $k = $HKCU.CreateSubKey("$Cle\shell\$num")
    $k.SetValue('MUIVerb', $texte)
    if ($icone) { $k.SetValue('Icon', "$Base\icones\$icone.ico") }
    if ($separateur) { $k.SetValue('CommandFlags', 0x20, [Microsoft.Win32.RegistryValueKind]::DWord) }
    $c = $k.CreateSubKey('command')
    $c.SetValue('', "wscript.exe `"$Base\Lanceur.vbs`" $commande `"%1`"")
    $c.Close(); $k.Close()
}

try {
    switch ($Action) {
        'Installer' {
            [void][IO.Directory]::CreateDirectory("$Base\icones")
            Arreter
            foreach ($f in 'Inter-SemiBold.ttf', 'Inter-LICENCE.txt', 'DocDot.cs', 'DocDot.ps1', 'Lanceur.vbs') { Copier $f }
            Write-Host (T 'Preparation du moteur...' 'Preparing the engine...')
            # Premier test : si le moteur ne demarre pas, on s'arrete ici et l'ancienne version reste intacte.
            if ((Moteur 'icones', "$Base\icones") -ne 0) { throw (T "Le moteur ne demarre pas. Rien n'a ete retire. Voir $Base\journal.txt" "The engine doesn't start. Nothing was removed. See $Base\journal.txt") }

            $HKCU.DeleteSubKeyTree($Cle, $false)
            $r = $HKCU.CreateSubKey($Cle)
            $r.SetValue('MUIVerb', 'DocDot'); $r.SetValue('SubCommands', ''); $r.SetValue('Position', 'Top')
            $r.SetValue('Icon', "$Base\icones\Bleu.ico"); $r.Close()
            # Le nom affiche change avec la langue ; la commande garde le nom francais, compris par le moteur.
            $noms = @{ Rouge = 'Red'; Orange = 'Orange'; Jaune = 'Yellow'; Vert = 'Green'; Bleu = 'Blue'; Violet = 'Purple'; Gris = 'Gray' }
            $i = 1
            foreach ($c in 'Rouge', 'Orange', 'Jaune', 'Vert', 'Bleu', 'Violet', 'Gris') { Entree ('{0:00}' -f $i) (T $c $noms[$c]) "couleur $c" $c $false; $i++ }
            Entree '08' (T 'Autre couleur...' 'Other color...') 'choisir' '' $false
            Entree '09' (T "Actualiser l'apercu" 'Refresh preview') 'actualiser' '' $true
            Entree '10' (T 'Style : jaune ou colore (tous les dossiers)' 'Style: yellow or colored (all folders)') 'style' '' $false
            Entree '11' (T 'Retirer la pastille' 'Remove dot') 'retirer' '' $true
            $HKCU.DeleteSubKeyTree($CleAncien, $false)
            Write-Host (T 'Nouveau menu installe.' 'New menu installed.') -ForegroundColor Green

            if (Test-Path -LiteralPath $Ancien) {
                Write-Host (T 'Reprise des dossiers deja colores...' 'Bringing over folders you already colored...')
                # L'ancienne version n'est supprimee que si tous ses dossiers ont bien ete repris.
                if ((Moteur 'migrer') -eq 0) {
                    Remove-Item -LiteralPath $Ancien -Recurse -Force
                    Write-Host (T 'Ancienne version supprimee.' 'Old version removed.') -ForegroundColor Green
                } else {
                    Write-Host (T "Certains dossiers n'ont pas pu etre repris (disque debranche ?). L'ancienne version est gardee : relance l'installation plus tard." "Some folders couldn't be brought over (drive unplugged?). The old version is kept: run the installation again later.") -ForegroundColor Yellow
                }
            }
            [void](Moteur 'tout')
            $run = $HKCU.CreateSubKey($Demarrage)
            $run.SetValue('DocDot', "wscript.exe `"$Base\Lanceur.vbs`""); $run.Close()
            & wscript.exe "$Base\Lanceur.vbs"
            Write-Host (T 'Application DocDot lancee (elle demarrera avec Windows).' 'DocDot app started (it will start with Windows).') -ForegroundColor Green
            Write-Host ''
            Write-Host (T 'DocDot est installe. Clic droit sur un dossier > DocDot.' 'DocDot is installed. Right-click a folder > DocDot.') -ForegroundColor Green
        }
        'Desinstaller' {
            Arreter
            if (Test-Path -LiteralPath "$Base\DocDot.ps1") {
                if ((Moteur 'toutretirer') -ne 0) { throw (T "Certaines pastilles n'ont pas pu etre retirees (disque debranche ?). Rien n'a ete supprime." "Some dots couldn't be removed (drive unplugged?). Nothing was deleted.") }
            }
            $HKCU.DeleteSubKeyTree($Cle, $false)
            $run = $HKCU.OpenSubKey($Demarrage, $true)
            if ($run) { $run.DeleteValue('DocDot', $false); $run.Close() }
            if (Test-Path -LiteralPath $Base) { Reessayer { Remove-Item -LiteralPath $Base -Recurse -Force } }
            Write-Host (T 'DocDot est desinstalle.' 'DocDot is uninstalled.') -ForegroundColor Green
        }
        'MenuDirect' {
            if ($HKCU.OpenSubKey($Menu11)) {
                $HKCU.DeleteSubKeyTree($Menu11, $false); Write-Host (T 'Menu Windows 11 retabli.' 'Windows 11 menu restored.')
            } else {
                $k = $HKCU.CreateSubKey("$Menu11\InprocServer32"); $k.SetValue('', ''); $k.Close(); Write-Host (T 'Menu complet des le premier clic droit.' 'Full menu on the first right-click.')
            }
            Write-Host (T "L'Explorateur redemarre..." 'File Explorer is restarting...')
            Stop-Process -Name explorer -Force
            Start-Sleep -Seconds 3
            if (-not (Get-Process -Name explorer -ErrorAction SilentlyContinue)) { Start-Process explorer.exe }
        }
    }
} catch {
    Write-Host "$(T 'ERREUR :' 'ERROR:') $($_.Exception.Message)" -ForegroundColor Red
}
