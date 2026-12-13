# Vitrine

Catalogue de widgets pour le bureau Windows : on choisit ses widgets et on les place où on veut.
Premier widget prévu : une recherche façon Spotlight, branchée sur Everything.

## Organisation

- `src/Vitrine.Coeur` : logique sans WPF (contrat de widget, réglages, journal, raccourcis),
  testée par `tests/Vitrine.Tests`.
- `src/Vitrine` : l'app WPF, sans fenêtre d'app ; icône de notification, raccourcis globaux,
  fenêtres sans focus. Un widget = un dossier `src/Vitrine/Widgets/<Nom>/` (voir son `LISEZMOI.md`).
- Réglages et journal : `%APPDATA%\Vitrine\reglages.json` et `vitrine.log`.
- `installeur/Vitrine.iss` : l'installeur (Inno Setup) ; `installeur/images.py` en tire les images
  du logo. `.github/workflows/publier.yml` : la CI qui publie l'exe et l'installeur.

## Installer

Télécharger et lancer `Vitrine-installation.exe` :
<https://github.com/Epoustouflant/vitrine/releases/latest/download/Vitrine-installation.exe>

Sans droits administrateur, il pose `Vitrine.exe` dans `%LOCALAPPDATA%\Programs\Vitrine\`, l'ajoute
au menu Démarrer et à « Applications installées », puis la lance. Vitrine s'inscrit elle-même au
démarrage de Windows (case « Démarrer avec Windows » du menu de l'icône). Une Vitrine déjà lancée
est fermée avant d'être remplacée. La désinstallation retire l'exe et l'inscription au démarrage,
et laisse les réglages. Il faut le .NET Desktop Runtime 10 : l'installeur propose sa page s'il manque.

## Mises à jour

À chaque push sur main (hors `docs/` et Markdown), la CI lance les tests, construit `Vitrine.exe`
(sous Linux) puis l'installeur (sous Windows), et publie les deux dans une version GitHub `v0.1.N`
avec la liste des commits. N est le numéro du run ; majeure et mineure viennent de
`src/Vitrine/Vitrine.csproj`. Une pull request construit sans publier.

Vitrine cherche une nouvelle version une minute après le lancement, puis chaque jour, et à la
demande par « Rechercher une mise à jour » dans le menu de l'icône. Une version trouvée s'annonce
une fois par une bulle et le menu propose « Installer la version … ». Rien ne s'installe seul : au
clic, l'exe est téléchargé, vérifié (taille et SHA-256 donnés par GitHub), mis à la place de
l'ancien, et Vitrine se relance. Une copie d'essai (`--instance`) ne cherche qu'à la demande.

La vérification passe par l'API publique de GitHub, sans compte ni jeton : tant que le dépôt est
privé, elle répond « Aucune version publique sur GitHub ».

Seul `Vitrine.exe` est remplacé : une bibliothèque native (comme `Everything64.dll`) doit être
embarquée dans l'exe (`IncludeNativeLibrariesForSelfExtract`), pas posée à côté.

## Essayer une copie sans toucher à la vraie

```
Vitrine.exe --instance <nom>
```

Verrou, réglages et journal propres (`%APPDATA%\Vitrine-<nom>`), pas d'inscription au démarrage de
Windows : plusieurs copies d'essai tournent à côté de la vraie.
