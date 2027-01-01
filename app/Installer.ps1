param([ValidateSet('Installer','Desinstaller','MenuDirect')][string]$Action = 'Installer')
$ErrorActionPreference = 'Stop'
$Base      = Join-Path $env:LOCALAPPDATA 'DocDot'
$Ancien    = Join-Path $env:LOCALAPPDATA 'CouleursDossiers'
$Cle       = 'Software\Classes\Directory\shell\DocDot'
$CleAncien = 'Software\Classes\Directory\shell\CouleurDossier'
$Menu11    = 'Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}'
$HKCU      = [Microsoft.Win32.Registry]::CurrentUser
$Demarrage = 'Software\Microsoft\Windows\CurrentVersion\Run'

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
    if (Test-Path -LiteralPath $verrou) { throw "DocDot est encore ouvert. Redemarre le PC puis recommence." }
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
            foreach ($f in 'DocDot.cs', 'DocDot.ps1', 'Lanceur.vbs', 'Inter-SemiBold.ttf', 'Inter-LICENCE.txt') {
                Copy-Item -LiteralPath (Join-Path $PSScriptRoot "moteur\$f") -Destination $Base -Force
                Unblock-File -LiteralPath (Join-Path $Base $f)
            }
            Write-Host 'Preparation du moteur...'
            # Premier test : si le moteur ne demarre pas, on s'arrete ici et l'ancienne version reste intacte.
            if ((Moteur 'icones', "$Base\icones") -ne 0) { throw "Le moteur ne demarre pas. Rien n'a ete retire. Voir $Base\journal.txt" }

            $HKCU.DeleteSubKeyTree($Cle, $false)
            $r = $HKCU.CreateSubKey($Cle)
            $r.SetValue('MUIVerb', 'DocDot'); $r.SetValue('SubCommands', ''); $r.SetValue('Position', 'Top')
            $r.SetValue('Icon', "$Base\icones\Bleu.ico"); $r.Close()
            $i = 1
            foreach ($c in 'Rouge', 'Orange', 'Jaune', 'Vert', 'Bleu', 'Violet', 'Gris') { Entree ('{0:00}' -f $i) $c "couleur $c" $c $false; $i++ }
            Entree '08' 'Autre couleur...' 'choisir' '' $false
            Entree '09' "Actualiser l'apercu" 'actualiser' '' $true
            Entree '10' 'Style : jaune ou colore (tous les dossiers)' 'style' '' $false
            Entree '11' 'Retirer la pastille' 'retirer' '' $true
            $HKCU.DeleteSubKeyTree($CleAncien, $false)
            Write-Host 'Nouveau menu installe.' -ForegroundColor Green

            if (Test-Path -LiteralPath $Ancien) {
                Write-Host 'Reprise des dossiers deja colores...'
                # L'ancienne version n'est supprimee que si tous ses dossiers ont bien ete repris.
                if ((Moteur 'migrer') -eq 0) {
                    Remove-Item -LiteralPath $Ancien -Recurse -Force
                    Write-Host 'Ancienne version supprimee.' -ForegroundColor Green
                } else {
                    Write-Host "Certains dossiers n'ont pas pu etre repris (disque debranche ?). L'ancienne version est gardee : relance l'installation plus tard." -ForegroundColor Yellow
                }
            }
            [void](Moteur 'tout')
            $run = $HKCU.CreateSubKey($Demarrage)
            $run.SetValue('DocDot', "wscript.exe `"$Base\Lanceur.vbs`""); $run.Close()
            & wscript.exe "$Base\Lanceur.vbs"
            Write-Host 'Application DocDot lancee (elle demarrera avec Windows).' -ForegroundColor Green
            Write-Host ''
            Write-Host 'DocDot est installe. Clic droit sur un dossier > DocDot.' -ForegroundColor Green
        }
        'Desinstaller' {
            Arreter
            if (Test-Path -LiteralPath "$Base\DocDot.ps1") {
                if ((Moteur 'toutretirer') -ne 0) { throw "Certaines pastilles n'ont pas pu etre retirees (disque debranche ?). Rien n'a ete supprime." }
            }
            $HKCU.DeleteSubKeyTree($Cle, $false)
            $run = $HKCU.OpenSubKey($Demarrage, $true)
            if ($run) { $run.DeleteValue('DocDot', $false); $run.Close() }
            if (Test-Path -LiteralPath $Base) { Remove-Item -LiteralPath $Base -Recurse -Force }
            Write-Host 'DocDot est desinstalle.' -ForegroundColor Green
        }
        'MenuDirect' {
            if ($HKCU.OpenSubKey($Menu11)) {
                $HKCU.DeleteSubKeyTree($Menu11, $false); Write-Host 'Menu Windows 11 retabli.'
            } else {
                $k = $HKCU.CreateSubKey("$Menu11\InprocServer32"); $k.SetValue('', ''); $k.Close(); Write-Host 'Menu complet des le premier clic droit.'
            }
            Write-Host "L'Explorateur redemarre..."
            Stop-Process -Name explorer -Force
            Start-Sleep -Seconds 3
            if (-not (Get-Process -Name explorer -ErrorAction SilentlyContinue)) { Start-Process explorer.exe }
        }
    }
} catch {
    Write-Host "ERREUR : $($_.Exception.Message)" -ForegroundColor Red
}
