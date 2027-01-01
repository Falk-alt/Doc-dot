# DocDot

Pastilles de couleur, aperçu du contenu et poids sur les dossiers Windows, directement dans l'Explorateur.

Version actuelle : **6.1** (Windows 11).

## Installer

Depuis ce dossier (copié par `git clone`) : double-clic sur `app\Installer.cmd`.

Depuis un zip téléchargé : **avant de décompresser**, clic droit sur le zip > Propriétés > cocher « Débloquer ». Sinon Smart App Control bloque l'installation.

Désinstaller : `app\Desinstaller.cmd`.

## Utiliser

Clic droit sur un dossier > Afficher plus d'options > DocDot > une couleur.

Détails et limites : [app/LISEZ-MOI.txt](app/LISEZ-MOI.txt). En cas de souci : `%LOCALAPPDATA%\DocDot\journal.txt`.

## Contenu

| Dossier | Rôle |
|---|---|
| `app/` | Le programme et son installateur |
| `app/moteur/` | Moteur C# (`DocDot.cs`), lanceur, police Inter |
| `marque/` | Logo, bannières, icône : SVG, PNG, ICO (V1, à retravailler) |
| `tests/` | Tests du moteur (Linux, mono) |
| `historique/v5/` | Code de l'ancienne version, pour mémoire |

## Pas encore fait

- Pastille de poids sur les fichiers (aujourd'hui : dossiers seulement).
- Choix de l'image de couverture d'un dossier.
- Note sur les limites imposées par Windows.
- Signature du code, pour que quelqu'un d'autre installe sans manipulation.
