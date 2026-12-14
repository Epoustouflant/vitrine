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
démarrage de Windows (case « Démarrer avec Windows » du menu de l'icône, voir plus bas). Une Vitrine
déjà lancée est fermée avant d'être remplacée. La désinstallation retire l'exe et l'inscription au
démarrage, et laisse les réglages. Il faut le .NET Desktop Runtime 10 : l'installeur propose sa page s'il manque.

## Lancement à l'ouverture de session

Repris de deej : Vitrine se lance par une **tâche planifiée « Vitrine »** déclenchée à l'ouverture
de session, plutôt que par la clé `Run`, que l'Explorateur lance plus tard, l'une après l'autre. La
tâche tourne avec le jeton de l'utilisateur (sans mot de passe ni droits d'administrateur), en
priorité normale, sans limite de temps, et passe `--ouverture-session`. À chaque lancement, en fond,
Vitrine remet la tâche d'accord avec le réglage (et avec le chemin de l'exe s'il a bougé), par
`schtasks /Create /XML`, et retire l'ancienne valeur `Run`. Une copie d'essai ne s'inscrit jamais.

Une tâche « Vitrine » créée depuis un terminal administrateur n'est pas modifiable par Vitrine : le
journal le dit ; la supprimer une fois (`schtasks /Delete /TN "Vitrine" /F`, en administrateur).

Le lancement se fait en deux temps : les widgets à afficher en premier (les dossiers,
`IWidget.AfficheEnPremier`), puis, une fois ceux-là à l'écran, l'icône de notification et les autres
widgets, et enfin en fond la tâche planifiée et la mise à jour. L'exe est publié en ReadyToRun (code
précompilé, moins de compilation à la volée au lancement).

Chaque lancement note ses temps au journal, par exemple :

```
[démarrage] affichée 5,25 s après l'ouverture de session (lancée par Windows à 4,10 s, prête 0,50 s
plus tard, premiers widgets 0,65 s après) ; tous les widgets à 6,00 s
```

Lancée à la main, la ligne ne donne que les temps depuis le lancement. Sur le PC (2026-12-14), à
chaud : prête 0,30 s après le lancement (runtime .NET et WPF), ReadyToRun n'y gagnant que 10 à
20 ms.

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
