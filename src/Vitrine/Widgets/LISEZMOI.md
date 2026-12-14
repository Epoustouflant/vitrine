# Widgets

Un dossier par widget : `Widgets/<Nom>/`. Le widget est une classe publique qui implémente
`Vitrine.Coeur.Modules.IWidget` avec un constructeur sans paramètre ; le socle la trouve seul au
lancement, rien d'autre à inscrire. Contrat et règles : `src/Vitrine.Coeur/Modules/IWidget.cs`.

- Tout commence dans `Allumer(contexte)` : fenêtre (`FenetreSansFocus`), raccourcis
  (`contexte.Raccourci`), minuteries et abonnements confiés à `contexte.Garder` ou
  `contexte.AlExtinction`. Le socle les libère à l'extinction.
- Réglages que l'utilisateur choisit (clic droit sur le widget, ou sur sa case de l'étagère) :
  déclarés dans `Reglages`, voir plus bas. Ses données internes (récents, cache) restent dans
  `contexte.Lire<T>()` et `contexte.Enregistrer(options)`.
- Journal : `contexte.Journaliser("…")`.
- Au lancement, un widget qui doit être à l'écran avant les autres (les dossiers) déclare
  `AfficheEnPremier => true` : son `Allumer` montre vite le dernier état enregistré (cache), puis
  branche ses sources en fond. Les autres widgets ne s'allument qu'une fois celui-là affiché.
- Logique testable dans `Vitrine.Coeur/<Nom>/`, tests dans `tests/Vitrine.Tests/<Nom>/`.

## Réglages d'un widget

Le widget déclare ses réglages ; le socle en fait le panneau (maquette `vitrine.html#reglages`),
retient les valeurs pour ce widget seul (`reglages.json`, `Widgets.<id>.Reglages`) et le prévient
de chaque changement. Six sortes, rangées par groupe (`Groupes.Affichage`, `Design`, `Couleur`,
`Taille`, `Comportement`, ou un nom libre) :

| Réglage | Commande du panneau | Valeur |
|---|---|---|
| `ReglageInterrupteur(cle, nom, groupe, defaut)` | interrupteur | `bool` |
| `ReglageChoix(cle, nom, groupe, options, defaut)` | boutons côte à côte | `string` (la `Valeur` de l'`Option`) |
| `ReglageNombre(cle, nom, groupe, defaut, min, max, pas, unite)` | curseur | `double`, borné et arrondi au pas |
| `ReglageCouleur(cle, nom, groupe, defaut, nuancier?)` | nuancier | `string` « #RRGGBB » |
| `ReglageTexte(cle, nom, groupe, defaut, longueurMax)` | champ d'une ligne | `string` |
| `ReglageSecret(cle, nom, groupe)` | champ masqué | `string` chiffré ; `Secrets.Dechiffrer` le rend en clair |

```csharp
private static readonly ReglageNombre Largeur =
    new("largeur", "Largeur", Groupes.Taille, defaut: 640, min: 480, max: 960, pas: 20, unite: "px");
private static readonly ReglageCouleur Accent = new("accent", "Couleur", Groupes.Couleur, "#D6B06E");

public IReadOnlyList<Reglage> Reglages => [Largeur, Accent];   // override dans un WidgetPose

public void Allumer(ContexteWidget contexte)
{
    Appliquer(contexte.Valeur(Largeur), contexte.Valeur(Accent));
    contexte.ReglageChange += r => Appliquer(contexte.Valeur(Largeur), contexte.Valeur(Accent));
}
```

- Un secret (jeton, mot de passe) est chiffré par Windows (DPAPI, pour ce compte) dès qu'on le
  valide : `reglages.json` ne le montre jamais en clair. Champ laissé vide : l'ancien reste.
- `Partage = "<section>"` sur un réglage : sa valeur est commune à tous les widgets qui déclarent
  la même clé dans la même section (`reglages.json`, `Partages.<section>`), chacun est prévenu quand
  elle change, et « Par défaut » d'un widget n'y touche pas. Ainsi l'adresse et le jeton de Home
  Assistant, saisis une fois pour Chambre et Lumières (`Widgets/Maison/WidgetMaison.cs`).
- La clé ne change jamais ; une valeur retenue invalide (hors bornes, option retirée, autre type)
  vaut le défaut : on peut faire évoluer ses réglages sans migrer le fichier.
- `ReglageChange` arrive sur le fil de l'interface, seulement widget allumé ; le curseur le lance
  à chaque cran pendant qu'on glisse (aperçu en direct) : l'appliquer doit rester léger.
- Un widget sans place (Spotlight) a son panneau par le clic droit sur sa pastille ; depuis sa
  propre fenêtre, `contexte.OuvrirReglages()`.
- La taille (trois crans) et « Toujours devant » d'un widget posé restent au menu du socle.
- Tout widget posé (`WidgetPose`) a en plus, en fin de panneau, les réglages de sa plaque
  (`Plaque` : flou gaussien du fond d'écran derrière le verre, en px, opacité et teinte, bordure (éteinte par défaut), coins), propres à chaque widget et appliqués par
  le socle : rien à faire côté widget. Ses clés commencent par `verre.` : ne pas les reprendre.
- L'étagère a la même plaque (clic droit sur son verre, hors des cases), retenue dans
  `Etagere` des réglages par `EditeurReglages.Etagere`. Pour un autre verre hors widget (un
  dossier…) : un `EditeurReglages` sur `Plaque.Reglages`, `Apparence.De(editeur)` pour l'habiller ;
  chaque réglage est indépendant (le flou à 0 ne change pas l'opacité). Verre posé sur le bureau : fond d'écran
  flouté (`FondFlou.Rendre`) ; verre devant les fenêtres : capture de l'écran derrière lui
  (`FondFlou.Capturer`, puis `FondFlou.Flouter`).
