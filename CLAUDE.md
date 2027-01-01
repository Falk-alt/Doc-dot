# DocDot : notes de développement

## Règles
- **Smart App Control est activé sur le PC cible.** Aucun `.exe` ni `.dll` non signé livré sur ce PC. Aucun script livré qui arrive avec la marque « venu d'Internet » (`.cmd`, `.ps1`, `.vbs`…) : débloquer avant extraction, ou installer depuis un `git clone`. Ne jamais désactiver la protection.
- Le moteur est du **C# 5** compilé en mémoire par Windows PowerShell 5.1 (`Add-Type`). Pas de syntaxe plus récente.
- Avant tout nouveau changement du registre ou de Windows : l'expliquer et obtenir l'accord.
- `.cmd`, `.ps1`, `.vbs` : garder les fins de ligne CRLF et le BOM (`.gitattributes` désactive la conversion).
- Interface et messages en français, simples. Style voulu : sobre, façon Apple, rapide, sans F5.

## Architecture
- Clic droit (HKCU) → `wscript Lanceur.vbs` → dépose un fichier `*.ask` dans `%LOCALAPPDATA%\DocDot\file` → l'application résidente (`DocDot.ps1 agent`, classe `Agent`) l'exécute.
- `Agent` surveille les dossiers colorés et redessine l'icône quand le contenu ou le poids change.
- `DocDot.Mettre` dessine un `.ico` dans `apercus\`, puis écrit `desktop.ini` (l'icône d'origine est gardée en commentaire pour le retrait).
- Un mutex `DocDot6` protège les écritures ; `agent.lock` garantit une seule application résidente.
- `Installer.ps1` copie le moteur dans `%LOCALAPPDATA%\DocDot`, crée le menu et la clé `Run`, reprend l'ancienne version `CouleursDossiers`.

## Version 7.0 (`.exe`, en attente de signature)
- `Programme.cs` (entrée `/main:Programme`) remplace `Installer.ps1`, `Lanceur.vbs` et `DocDot.ps1` ; `DocDot.cs` reste partagé avec la 6.1.
- Clic droit : `DocDot.exe clic <action>` dépose le `*.ask`. Construction et essai : `.github/workflows/construire.yml` et `tests/windows.ps1`.
- La CI remplace la préversion `preversion` (page Releases) : une seule, jamais d'empilement.

## Tests
`bash tests/run.sh` (mono) : 31 vérifications. Elles ne couvrent ni l'Explorateur, ni le VBS, ni le registre : essayer aussi sur un vrai Windows.
« deux en parallele » puis « tout retirer » échouent parfois sous mono (environ 1 fois sur 7, déjà avant la 6.2) : le mutex n'y est pas partagé entre processus.

## À chaque mise à jour
- Mettre à jour `CHANGELOG.md`, la section « Comment ça marche » du `README.md` (et `README.en.md`, sa version anglaise) et `presentation/index.html` (puis la page animée en ligne).
- Si le dessin des icônes change : `bash presentation/outils/rendus.sh`.
- Si la page animée change : `bash presentation/outils/apercu.sh` (aperçu du README).
- Garder le programme léger (moins de 500 Ko installés aujourd'hui, surtout la police).
