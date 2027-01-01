<p align="center">
  <img src="marque/v2/docdot-banniere.svg" width="720" alt="Logo DocDot">
</p>

<p align="center"><strong>Français</strong> · <a href="README.en.md">English</a></p>

<h3 align="center">Une pastille de couleur sur tes dossiers Windows, pour repérer tout de suite ce qui compte.</h3>

<p align="center">
  <a href="https://github.com/Falk-alt/Doc-dot/actions/workflows/construire.yml"><img src="https://github.com/Falk-alt/Doc-dot/actions/workflows/construire.yml/badge.svg" alt="Construction Windows"></a>
  <a href="LICENSE"><img src="https://img.shields.io/badge/licence-MIT-7976FF" alt="MIT"></a>
  <img src="https://img.shields.io/badge/Windows-11-151515" alt="Windows 11">
</p>

<p align="center">
  <a href="https://falk-alt.github.io/Doc-dot/"><strong>Essayer la démo</strong></a> ·
  <a href="#installer">Comment l'installer</a> ·
  <a href="#à-quoi-ça-sert">À quoi ça sert</a> ·
  <a href="../../issues">Une question ou un bug</a>
</p>

<p align="center">
  <img src="presentation/apercu.webp" width="720" alt="Animation : un dossier client s'ouvre et montre ses fichiers, son poids et sa pastille de couleur">
</p>

<p align="center"><em>Animation de présentation. Dans l'Explorateur, DocDot change l'icône du dossier, comme ci-dessous.<br><a href="https://falk-alt.github.io/Doc-dot/">La démo en ligne</a> permet d'essayer DocDot sans l'installer.</em></p>

<p align="center">
  <img src="presentation/images/Rouge-jaune.png" width="96" alt="Dossier jaune avec pastille rouge">
  <img src="presentation/images/Orange-jaune.png" width="96" alt="Dossier jaune avec pastille orange">
  <img src="presentation/images/Jaune-jaune.png" width="96" alt="Dossier jaune avec pastille jaune">
  <img src="presentation/images/Vert-jaune.png" width="96" alt="Dossier jaune avec pastille verte">
  <img src="presentation/images/Bleu-jaune.png" width="96" alt="Dossier jaune avec pastille bleue">
  <img src="presentation/images/Violet-jaune.png" width="96" alt="Dossier jaune avec pastille violette">
  <img src="presentation/images/Gris-jaune.png" width="96" alt="Dossier jaune avec pastille grise">
</p>

<p align="center">
  <img src="presentation/images/Rouge-colore.png" width="96" alt="Dossier entièrement rouge">
  <img src="presentation/images/Orange-colore.png" width="96" alt="Dossier entièrement orange">
  <img src="presentation/images/Jaune-colore.png" width="96" alt="Dossier entièrement jaune">
  <img src="presentation/images/Vert-colore.png" width="96" alt="Dossier entièrement vert">
  <img src="presentation/images/Bleu-colore.png" width="96" alt="Dossier entièrement bleu">
  <img src="presentation/images/Violet-colore.png" width="96" alt="Dossier entièrement violet">
  <img src="presentation/images/Gris-colore.png" width="96" alt="Dossier entièrement gris">
</p>

<p align="center"><em>Sept couleurs, en pastille ou sur tout le dossier, au choix pour chacun.</em></p>

Windows ne propose pas de pastilles de couleur pour les dossiers. DocDot les ajoute dans l'Explorateur, sans nouvelle fenêtre à apprendre : un clic droit, une couleur, c'est tout.

**Gratuit, open source, sans publicité. Rien n'est envoyé sur Internet.**

## À quoi ça sert

Quand tous les dossiers sont jaunes, il faut lire chaque nom pour trouver le bon. Avec une couleur, on le voit d'un coup d'œil.

Un exemple, pour quelqu'un qui gère beaucoup de dossiers clients :

| Pastille | Exemple |
|---|---|
| 🔴 Rouge | Client urgent, à traiter aujourd'hui |
| 🟠 Orange | En attente d'une réponse |
| 🔵 Bleu | En cours |
| 🟢 Vert | Livré, terminé |

Tu choisis le sens de chaque couleur. Il y en a sept (rouge, orange, jaune, vert, bleu, violet, gris), plus « Autre couleur… » pour prendre la tienne.

## Ce que DocDot affiche

- **La pastille** de la couleur choisie. Si tu préfères, « Pastille ou dossier coloré » colore entièrement le dossier cliqué, et lui seul.
- **Un aperçu** du fichier visuel le plus récent : image, vidéo, PDF, PSD, AI… si Windows sait en faire une vignette.
- **Le poids** du dossier, sous-dossiers compris. Il se lit à partir des grandes icônes.

L'aperçu et le poids se mettent à jour tout seuls. « Retirer la pastille » rend l'icône d'origine.

## Installer

Version actuelle : **6.5 bêta**, pour Windows 11, sans droits administrateur. Menus en français ou en anglais, selon la langue de Windows.

> [!IMPORTANT]
> DocDot n'est pas encore signé, donc Windows se méfie du fichier téléchargé. Les étapes 2 et 3 sont nécessaires. Si Windows bloque quand même, ne désactive aucune protection : [signale-le ici](../../issues).

1. [Télécharge le zip](https://github.com/Falk-alt/Doc-dot/archive/refs/heads/main.zip), sans l'ouvrir.
2. Clic droit sur le zip > **Propriétés**.
3. En bas de l'onglet Général, coche **Débloquer**, puis **OK**.
4. Clic droit sur le zip > **Extraire tout** > **Extraire**.
5. Dans le dossier `app`, double-clique sur **Installer DocDot**. Quand la fenêtre affiche « DocDot est installé », appuie sur une touche.

Ensuite : clic droit sur un dossier > **Afficher plus d'options** > **DocDot** > une couleur.

**Désinstaller :** double-clic sur `app\Desinstaller.cmd`.

<details>
<summary><strong>Ce que l'installation change sur ton PC</strong></summary>

<br>

Seulement pour ton compte Windows :

- un menu « DocDot » au clic droit sur les dossiers ;
- une petite application lancée avec Windows, qui tient les aperçus et les poids à jour ;
- un dossier `%LOCALAPPDATA%\DocDot` ;
- un fichier caché `desktop.ini` dans chaque dossier coloré.

Détails et limites : [app/LISEZ-MOI.txt](app/LISEZ-MOI.txt). En cas de souci, le journal est dans `%LOCALAPPDATA%\DocDot\journal.txt`.

</details>

> [!WARNING]
> **La bêta 7.0 (`DocDot.exe`, page [Releases](../../releases)) n'est pas encore signée.**
> - Windows affiche en général « Windows a protégé votre ordinateur » : clique sur **Informations complémentaires**, puis **Exécuter quand même**.
> - Si **Smart App Control** (Contrôle intelligent des applications) est activé, Windows la bloque et ne permet aucune exception pour un seul fichier. Ne le désactive pas pour DocDot : attends la version signée.
> - Sur un PC géré par une entreprise, « Exécuter quand même » peut être interdit.

<details>
<summary><strong>La version 7.0, en préparation</strong></summary>

<br>

Un seul fichier `DocDot.exe`, sans PowerShell ni VBScript. L'application en fond utilise 43 Mo de mémoire, contre 108 Mo pour la version actuelle, sur la même machine de test.

Elle est compilée et testée sur Windows par GitHub, et disponible en préversion sur la page [Releases](../../releases).

</details>

## Le chemin parcouru

DocDot est né le 1er janvier 2027. Chaque version a été essayée sur un vrai PC ou sur Windows par GitHub, corrigée, puis remplacée par la suivante.

| Version | Ce qu'elle a apporté |
|---|---|
| 6.1 | Pastille, aperçu et poids, mis à jour sans F5 |
| 6.2 | Contenu plus grand, logos blancs visibles |
| 6.3 | Icônes et logos posés directement sur le dossier |
| 6.4 | Teintes des dossiers de Windows 11, nouveaux logos |
| 6.5 | Anglais, page à essayer, style choisi dossier par dossier |
| 7.0 (préversion) | Un seul fichier `.exe`, moins de mémoire |

[Les compilations](https://github.com/Falk-alt/Doc-dot/actions) · [L'historique détaillé](CHANGELOG.md) · [La préversion 7.0](../../releases) · [Toutes les modifications](../../commits/main)

## La suite

- Signature du code, pour installer sans manipulation ([où on en est](docs/signature.md)).
- Version 7.0 signée, plus légère en mémoire.
- Poids sur les fichiers, et pas seulement sur les dossiers.
- Choix de l'image de couverture d'un dossier.

Une idée, un bug ? [Ouvre une « issue »](../../issues). Ton message y sera public.

<details>
<summary><strong>Pour les développeurs : contenu du dépôt</strong></summary>

<br>

| Dossier | Rôle |
|---|---|
| `app/` | Le programme et son installateur |
| `app/moteur/` | Moteur C# (`DocDot.cs`), programme 7.0 (`Programme.cs`), police Inter |
| `marque/v2/` | Logo actuel |
| `presentation/` | Page animée avec démo à essayer (`index.html`, à ouvrir dans un navigateur) et ses images |
| `tests/` | Tests du moteur (Linux, mono) et essai complet du `.exe` (`windows.ps1`, GitHub) |

Changements de chaque version : [CHANGELOG.md](CHANGELOG.md).

Clic exécuté en 0,13 à 0,23 s, mesuré le 1er janvier 2027 sur un PC Windows 11.

</details>

## Crédits et licence

Idée et logo : **Falkland**. Code développé avec l'aide de [Claude](https://claude.ai), une IA.

Code et logos sous licence [MIT](LICENSE) : utilise-les, modifie-les, partage-les, en gardant la mention « Copyright (c) 2027 Falkland ». Le nom « DocDot » reste réservé ([détails](marque/LICENCE.md)). Police Inter sous licence [SIL OFL](app/moteur/Inter-LICENCE.txt).

## Code signing policy

Free code signing provided by [SignPath.io](https://about.signpath.io/), certificate by [SignPath Foundation](https://signpath.org/).

**Pas encore active :** la demande n'a pas été envoyée et DocDot n'est pas signé. Auteur, relecteur et approbateur : [Falk-alt](https://github.com/Falk-alt). DocDot n'envoie rien sur le réseau. [Règles complètes, en anglais](CODE_SIGNING_POLICY.md).
