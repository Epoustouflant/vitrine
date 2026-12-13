# Widgets

Un dossier par widget : `Widgets/<Nom>/`. Le widget est une classe publique qui implémente
`Vitrine.Coeur.Modules.IWidget` avec un constructeur sans paramètre ; le socle la trouve seul au
lancement, rien d'autre à inscrire. Contrat et règles : `src/Vitrine.Coeur/Modules/IWidget.cs`.

- Tout commence dans `Allumer(contexte)` : fenêtre (`FenetreSansFocus`), raccourcis
  (`contexte.Raccourci`), minuteries et abonnements confiés à `contexte.Garder` ou
  `contexte.AlExtinction`. Le socle les libère à l'extinction.
- Options du widget : `contexte.Lire<T>()` et `contexte.Enregistrer(options)`.
- Journal : `contexte.Journaliser("…")`.
- Logique testable dans `Vitrine.Coeur/<Nom>/`, tests dans `tests/Vitrine.Tests/<Nom>/`.
