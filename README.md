# Vitrine

Catalogue de widgets pour le bureau Windows : on choisit ses widgets et on les place où on veut.
Premier widget prévu : une recherche façon Spotlight, branchée sur Everything.

## Organisation

- `src/Vitrine.Coeur` : logique sans WPF (contrat de widget, réglages, journal, raccourcis),
  testée par `tests/Vitrine.Tests`.
- `src/Vitrine` : l'app WPF, sans fenêtre d'app ; icône de notification, raccourcis globaux,
  fenêtres sans focus. Un widget = un dossier `src/Vitrine/Widgets/<Nom>/` (voir son `LISEZMOI.md`).
- Réglages et journal : `%APPDATA%\Vitrine\reglages.json` et `vitrine.log`.

## Essayer une copie sans toucher à la vraie

```
Vitrine.exe --instance <nom>
```

Verrou, réglages et journal propres (`%APPDATA%\Vitrine-<nom>`), pas d'inscription au démarrage de
Windows : plusieurs copies d'essai tournent à côté de la vraie.
