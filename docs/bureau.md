# Vitrine : le bureau rangé (proposition du 2026-12-13, à valider)

Maquette : `docs/maquette/bureau.html` (états par la barre du haut : « Aujourd'hui », « Avec Vitrine »,
« Ranger le bureau », « Glisser une icône », « Case ouverte », « Réglages d'une case » ; vues :
3 écrans, gauche, principal, droite). Fonds et icônes sont ceux du PC (68 icônes : 45 du Bureau de
Léo, 23 du Bureau public).

## Où va quoi

- **Gauche** (vertical, jamais couvert) : ce qu'on regarde d'un œil. Dehors (météo de HA), Chambre,
  Lumières et volet, Agenda, Imprimante 3D (seulement pendant une impression), leo-server, Muninn.
  Le bas gauche reste libre pour le personnage du fond.
- **Principal** (fenêtres de travail) : les cases, à la place des icônes ; Win+D les montre.
- **Droite** (Muninn y est ouvert) : les médias, vus en passant : Jellyfin (ajouts récents),
  À venir (Sonarr, Radarr), Tdarr.

## Widgets proposés

| Widget | Source | Contenu | Action |
|---|---|---|---|
| Dehors | HA `weather.forecast_maison` | température, ciel, 5 heures | — |
| Chambre | HA (déjà maquetté) | température, CO₂, humidité | — |
| Lumières | HA : chevet, bureau, lumière de la P1S, `cover.volet_leo` | état, intensité | allumer, éteindre, volet ▲ ■ ▼ |
| Agenda | iCloud (CalDAV) | 3 prochains rendez-vous | ouvre le calendrier |
| Imprimante 3D | HA (entités P1S) | pièce, %, reste, températures | n'apparaît que pendant une impression |
| leo-server | Beszel ou Portainer | conteneurs, processeur, mémoire, prise | — |
| Muninn | API de l'app | fils en cours, comptes rendus à lire | ouvre le fil |
| Jellyfin | API Jellyfin | ajouts récents avec affiches | ouvre dans Jellyfin |
| À venir | Sonarr, Radarr | prochaines sorties | — |
| Tdarr | API Tdarr | en cours, file, place gagnée | — |

Idées gardées pour plus tard : prélèvements de la semaine (Wallos), voiture (Cupra), conso de la
maison quand le Linky sera dans HA, derniers clips de Témoin.

Légèreté : HA par sa WebSocket (états poussés, rien à interroger) ; les autres sources au plus
toutes les 30 s, et seulement si le widget est posé. Les jetons (HA, Jellyfin…) se saisissent dans
les réglages du widget et sont chiffrés par Windows (DPAPI).

## Les cases (dossiers-widgets)

Une case est un widget qui range des icônes. Trois vues : **Icônes** (avec noms), **Rangée**
(icônes seules, nom au survol) et **Liste** (nom et date). Clic : ouvre (réglable en double-clic).
Clic droit sur une icône : le menu de Windows, plus « Retirer de la case ». Une case trop petite
finit par « +9 Tout voir », qui ouvre toute la case par-dessus, sans changer sa taille.

### D'où viennent les icônes : deux sources

1. **Bureau** (recommandé, la plupart des cases) : les fichiers restent où ils sont, sur le Bureau
   de Léo et le Bureau public. Vitrine note seulement quelle icône va dans quelle case. Il masque
   les icônes de Windows (réglage « Afficher les icônes du bureau », remis à l'arrêt de Vitrine) et
   les montre dans les cases. Avantages : rien n'est déplacé, pas besoin des droits
   d'administrateur pour les 23 raccourcis du Bureau public, et sans Vitrine le bureau revient
   comme avant. Une icône qui apparaît sur le Bureau (installeur, fichier enregistré) arrive dans
   la case **Arrivées**.
2. **Dossier** : la case montre un vrai dossier (Téléchargements, un dossier Nextcloud…), suivi en
   direct par Windows (`FileSystemWatcher`, sans interrogation). Déposer dedans déplace le fichier
   dans ce dossier (ou le copie, au choix).

Écarté : déplacer les fichiers dans des sous-dossiers du Bureau (`Bureau\Jeux\`). Il faudrait les
droits d'administrateur pour le Bureau public, et Windows montrerait des dossiers à la place des
icônes.

### Comment on les remplit

- **Première fois : « Ranger le bureau »**. Vitrine propose une répartition (jeux Steam et
  lanceurs par leur cible, `.txt` dans Notes, le reste dans Arrivées) ; Léo corrige d'un glisser
  et valide.
- **Glisser-déposer** d'une case à l'autre, depuis l'Explorateur vers une case (le fichier va sur
  le Bureau, ou dans le dossier de la case), et d'une case vers une fenêtre (Discord, navigateur) :
  un vrai glisser de fichier.
- **Arrivées** se vide au fil de l'eau : on glisse chaque nouvelle icône à sa place.

## Suite en fils (après validation)

1. **Cases : cœur et affichage** : modèle des cases et des attributions, source Bureau (les deux
   Bureaux réunis), Arrivées, vues Icônes, Rangée et Liste, icônes de Windows
   (`IShellItemImageFactory`), ouvrir, menu de Windows au clic droit, masquer et remettre les
   icônes de Windows. Tests du cœur.
2. **Cases : glisser et ranger** (après le 1) : glisser entre cases, depuis l'Explorateur et vers
   dehors, « Tout voir », « Ranger le bureau » et ses règles de tri.
3. **Cases : source Dossier** (après le 1, en parallèle du 2) : suivi en direct, déposer déplace ou
   copie, Téléchargements.
4. **Widgets Maison** (indépendant) : connexion WebSocket à HA, jeton chiffré, puis Dehors,
   Chambre, Lumières, Imprimante 3D.
5. **Widgets serveur et médias** (indépendant) : leo-server, Tdarr, Jellyfin, À venir ; Agenda et
   Muninn ensuite.

## À décider par Léo

- Masquer les icônes de Windows et tout montrer dans les cases (source Bureau), ou garder les
  icônes de Windows et ne ranger que par dossiers réels.
- Les cases sur l'écran principal (cachées par les fenêtres, Win+D les montre) ou une partie sur
  l'écran de gauche, toujours visible.
- La liste des widgets à garder, et l'ordre des fils.
