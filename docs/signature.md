# Open source et signature : où on en est

Vérifié le 1er janvier 2027.

## Pourquoi l'installation actuelle ne peut pas être signée

- Smart App Control laisse passer ce qui est signé par une autorité reconnue, ou jugé sûr par Microsoft.
- `Installer.cmd` ne peut pas porter de signature : téléchargé, il reste bloqué.
- Il faut donc un programme `.exe` construit automatiquement depuis le code, puis signé.
- `Lanceur.vbs` (6.1) dépend de VBScript, que Windows désactivera par défaut avec la mise à jour annuelle de 2027. La 7.0 n'en a plus besoin.

## Signature gratuite : SignPath Foundation

Conditions (https://signpath.org/terms.html) : licence libre sans double licence, projet maintenu, dépôt public, version déjà publiée sous la forme à signer, construction vérifiable, double authentification, page « Code signing policy », et une « réputation » que la fondation juge sans seuil chiffré. Le certificat est au nom de « SignPath Foundation ». Acceptation non garantie.

Après acceptation seulement, ajouter au README : « Free code signing provided by SignPath.io, certificate by SignPath Foundation ».

## Étapes

- [x] Licence MIT, logos compris (le nom reste réservé)
- [x] Règles de signature (`CODE_SIGNING_POLICY.md`)
- [x] Aucun appel réseau dans le code, aucune donnée personnelle dans l'historique
- [x] Programme `.exe` (7.0) et construction automatique (GitHub Actions), essai complet sur Windows
- [ ] Essai à l'œil sur un vrai PC : fenêtres d'installation et rendu dans l'Explorateur
- [x] Dépôt public, lien vers la page privée retiré du README
- [ ] Première version publiée
- [ ] Candidature sur https://signpath.org (par Falk-alt)

## Plan B

Microsoft Store : l'inscription est gratuite pour un particulier et le Store signe lui-même. Le programme devrait être repackagé en MSIX, ce qui demande plus de travail sur le menu clic droit.
