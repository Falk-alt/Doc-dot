# DocDot

Pastilles de couleur, aperçu du contenu et poids sur les dossiers Windows, directement dans l'Explorateur.

Version actuelle : **6.4 bêta** (Windows 11).

<img src="presentation/apercu.webp" width="720" alt="Animation de présentation : un dossier s'ouvre et montre ses fichiers">

*Animation de présentation. Dans l'Explorateur, DocDot change l'icône du dossier.*

Page animée complète : `presentation/index.html`, à ouvrir dans un navigateur depuis une copie de ce dossier.

## Comment ça marche

1. **Clic droit** sur un dossier > Afficher plus d'options > DocDot > une couleur.
2. **Sans fenêtre** : une petite application lancée avec Windows exécute la demande (0,13 à 0,23 s).
3. **Aperçu** : le fichier visuel le plus récent (image, vidéo, PDF, PSD, AI…) si Windows sait en faire une vignette, sinon l'icône du dernier fichier. Les icônes et les logos sont posés directement sur l'intérieur du dossier, aux teintes de Windows, sans feuille blanche ni noire. Un dossier vide reste fermé.
4. **Poids** : sous-dossiers compris. Sur un gros dossier, la couleur apparaît d'abord, le poids ensuite.
5. **Icône** : dix tailles de 16 à 256 px, affichées sans F5. Le poids se lit à partir de 64 px.
6. **Suivi** : après 1,5 s de calme, l'aperçu et le poids se mettent à jour. « Retirer la pastille » rend l'icône d'origine.

<img src="presentation/images/Bleu-jaune.png" width="128" alt="Rendu du moteur : dossier jaune, aperçu, poids et pastille bleue"> <img src="presentation/images/Vert-colore.png" width="128" alt="Rendu du moteur : dossier coloré en vert">

Temps mesurés le 1er janvier 2027 sur un PC Windows 11.

## Installer

Depuis ce dossier (copié par `git clone`) : double-clic sur `app\Installer DocDot.cmd`.

Depuis un zip téléchargé (Windows 11, sans droits administrateur) :

1. **Avant de décompresser**, clic droit sur le zip > **Propriétés**.
2. En bas de l'onglet Général, cocher **Débloquer**, puis **OK**. Sans cette case cochée, Smart App Control bloque l'installation.
3. Clic droit sur le zip > **Extraire tout** > **Extraire**.
4. Double-clic sur **Installer DocDot** (dossier `app` ou `DocDot`), puis une touche quand la fenêtre affiche « DocDot est installe ».
5. Clic droit sur un dossier > Afficher plus d'options > DocDot > une couleur.

Désinstaller : `app\Desinstaller.cmd`.

### Version 7.0 en préparation : un seul `DocDot.exe`

Sans PowerShell ni VBScript. Construite et essayée sur Windows par GitHub (à télécharger sur la page [Releases](../../releases), préversion remplacée à chaque mise à jour). **Pas encore signée** : Smart App Control la bloque. Mémoire utilisée par l'application en fond : 43 Mo, contre 108 Mo pour la version en scripts, sur la même machine de test.

## Utiliser

Clic droit sur un dossier > Afficher plus d'options > DocDot > une couleur.

Détails et limites : [app/LISEZ-MOI.txt](app/LISEZ-MOI.txt). En cas de souci : `%LOCALAPPDATA%\DocDot\journal.txt`.

## Contenu

| Dossier | Rôle |
|---|---|
| `app/` | Le programme et son installateur |
| `app/moteur/` | Moteur C# (`DocDot.cs`), programme 7.0 (`Programme.cs`), lanceur 6.1, police Inter |
| `marque/v2/` | Logo actuel : le D avec son point, et le mot DocDot |
| `marque/` (hors `v2/`) | Première proposition (verre), gardée pour mémoire |
| `presentation/` | Page animée et ses images (`outils/rendus.sh` les redessine) |
| `CHANGELOG.md` | Ce qui change à chaque mise à jour |
| `tests/` | Tests du moteur (Linux, mono) et essai complet du .exe (`windows.ps1`, GitHub) |
| `historique/v5/` | Code de l'ancienne version, pour mémoire |

## Licence et signature

Code et logos sous licence [MIT](LICENSE). Logos créés par Falkland. Le nom « DocDot » reste réservé ([marque/LICENCE.md](marque/LICENCE.md)).

DocDot n'est pas encore signé : voir [où on en est](docs/signature.md) et la [Code signing policy](CODE_SIGNING_POLICY.md).

## Pas encore fait

- Pastille de poids sur les fichiers (aujourd'hui : dossiers seulement).
- Choix de l'image de couverture d'un dossier.
- Note sur les limites imposées par Windows.
- Signature du code, pour que quelqu'un d'autre installe sans manipulation.
- Publier la 7.0 signée (elle réduit aussi la mémoire).
