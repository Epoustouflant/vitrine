# Vitrine : le bureau rangé (proposition du 2026-12-13, à valider)

Maquette : `docs/maquette/bureau.html` (états par la barre du haut : « Aujourd'hui », « Avec Vitrine »,
« Ranger le bureau », « Survol », « Déroulé », « Glisser une icône », « Réglages d'un dossier » ;
vues : 3 écrans, gauche, principal, droite). Le survol des dossiers y marche pour de vrai. Fonds et icônes sont ceux du PC (68 icônes : 45 du Bureau de
Léo, 23 du Bureau public).

## Où va quoi

Léo place lui-même widgets et dossiers, sur l'écran qu'il veut (glisser, aimantés à une grille de
15 px ; positions retenues par écran). La maquette montre un exemple : les widgets en haut à gauche,
les dossiers sur l'écran principal.

## Widgets retenus (2026-12-14)

| Widget | Source | Contenu | Action |
|---|---|---|---|
| Chambre | HA (déjà maquetté) | température, CO₂, humidité | — |
| Lumières | HA : chevet, bureau, lumière de la P1S, `cover.volet_leo` | état, intensité | allumer, éteindre, volet ▲ ■ ▼ |
| Agenda | iCloud (CalDAV) | 3 prochains rendez-vous | ouvre le calendrier |

Écartés pour l'instant : Dehors, Imprimante 3D, leo-server, Muninn, Jellyfin, À venir, Tdarr ;
plus tard peut-être : prélèvements (Wallos), voiture (Cupra), conso de la maison, clips de Témoin.

Légèreté : HA par sa WebSocket (états poussés, rien à interroger) ; l'agenda au plus toutes les
15 min. Les jetons (HA, iCloud) se saisissent dans les réglages du widget et sont chiffrés par
Windows (DPAPI).

## Les dossiers (cases d'icônes)

Demande de Léo (2026-12-13) : un dossier est **fermé** et **déroule sa liste au survol**, après
quelques instants ; la première tête, une simple barre, faisait « juste un carré ».

Retenu par Léo le 2026-12-14 : la **Chemise** (152 × 118). C'est une chemise teintée à onglet, d'où
dépassent les 3 premières icônes ; devant, une face de verre porte le nom et le nombre. Au survol, la
face bascule vers l'avant, les icônes se lèvent, et l'onglet se remplit de la couleur du dossier
pendant le délai. Écartée : l'« Éventail » (3 icônes en éventail sur une plaque, nom en pastille).

Chaque dossier a sa couleur (le même nuancier que les widgets). Après le délai (0,1 s par défaut ;
0,2 à 0,5 s dans les réglages, Léo, 2026-12-14), la liste se déroule sous le dossier, par-dessus ce
qui est dessous, avec un filet de sa couleur ; elle se referme 0,3 s après que la souris est partie.
Un clic l'ouvre tout de suite. Réglable : ouvrir au survol ou au clic, vue Icônes (par défaut) ou
Liste, couleur, et le flou et l'opacité de la plaque des widgets (groupe « Plaque »).

Widgets et dossiers restent sous les fenêtres (sauf « Toujours devant »). Rattachés au bureau pour
survivre à Win+D, ils remontent avec lui si Windows le ramène devant (retour de veille) : Vitrine les
renvoie alors sous les fenêtres (`TenueAuFond`), et le note au journal.

Dans la liste : clic pour ouvrir ; clic droit sur une icône, le menu de Windows plus « Retirer du
dossier ». En glissant une icône sur un dossier fermé : lâcher l'ajoute à la fin ; attendre le
délai le déroule pour la placer.

### D'où viennent les icônes : deux sources

1. **Bureau** (retenu pour la plupart des cases) : les fichiers restent où ils sont, sur le Bureau
   de Léo et le Bureau public. Vitrine note seulement quelle icône va dans quelle case, masque les
   icônes de Windows (réglage « Afficher les icônes du bureau ») et les montre dans les cases. Rien
   n'est déplacé, pas besoin des droits d'administrateur pour les 23 raccourcis du Bureau public.
   Une icône qui apparaît sur le Bureau (installeur, fichier enregistré) arrive dans la case
   **Arrivées**.

   Le masquage reste posé entre deux sessions : au démarrage, le bureau montre le fond seul, puis
   les dossiers apparaissent en fondu quand Vitrine est prêt, sans le saut des icônes de Windows
   qui disparaîtraient d'un coup. Les icônes reviennent quand on quitte Vitrine par son menu, quand
   on coupe les dossiers dans ses réglages, et à la désinstallation. Si Vitrine plante, il les remet
   en se relançant s'il n'arrive pas à afficher les dossiers ; elles restent de toute façon dans
   l'Explorateur (« Bureau »).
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
- Classement proposé pour le bureau de Léo (fil 570) : [`classement-bureau.md`](classement-bureau.md),
  données dans `classement-bureau.json`, qui servent aussi d'exemple aux règles de tri.
- **Glisser-déposer** d'un dossier à l'autre, depuis l'Explorateur vers un dossier (le fichier va
  sur le Bureau, ou dans le vrai dossier de la case), et d'un dossier vers une fenêtre (Discord,
  navigateur) : un vrai glisser de fichier.
- **Arrivées** se vide au fil de l'eau : on glisse chaque nouvelle icône à sa place.

## Suite en fils (après validation)

1. **Dossiers : cœur et affichage** : modèle des dossiers et des attributions, source Bureau (les
   deux Bureaux réunis), Arrivées, tête fermée et déroulé au survol (délai réglable), icônes de Windows
   (`IShellItemImageFactory`), ouvrir, menu de Windows au clic droit, masquage des icônes de
   Windows tenu entre deux sessions (fondu au démarrage, remise au départ voulu ou après un
   plantage), dossiers déplaçables sur tous les écrans. Tests du cœur.
2. **Dossiers : glisser et ranger** (après le 1) : glisser entre dossiers, depuis l'Explorateur et
   vers dehors, déroulé pendant un glisser, « Ranger le bureau » et ses règles de tri.
3. **Dossiers : source Dossier** (après le 1, en parallèle du 2) : suivi en direct, déposer déplace ou
   copie, Téléchargements.
4. **Widgets Maison** (indépendant) : connexion WebSocket à HA, jeton chiffré, puis Chambre et
   Lumières (avec le volet).
5. **Widget Agenda** (indépendant) : iCloud par CalDAV, mot de passe d'app chiffré.
6. **Démarrage rapide** (indépendant, avant la mise en service des dossiers), repris de deej
   (`~/dev/refont_deej`, README « Lancement au démarrage » et `AutostartService`) : tâche planifiée
   à l'ouverture de session (`schtasks /Create /XML`, sans droits d'administrateur) au lieu de la
   clé `Run` actuelle, que Windows lance plus tard ; `PublishReadyToRun` ; dossiers affichés
   d'abord depuis leur dernier état enregistré (icônes en cache), widgets et sources ensuite, en
   fond. Mesurer le délai entre l'ouverture de session et les dossiers affichés.
   Fait au fil 568 (2026-12-14) : tâche « Vitrine », ReadyToRun, lancement en deux temps
   (`IWidget.AfficheEnPremier` pour les dossiers du fil 1, qui montrent leur cache puis branchent
   leurs sources), mesure au journal (`[démarrage]`) ; voir le README.

## Fil 1 : ce qui est fait et les choix pris (2026-12-14)

- Module « Dossiers », pastille de l'étagère (éteint par défaut) : l'allumer range le Bureau et
  masque les icônes de Windows ; l'éteindre les remet. Code : `src/Vitrine/Widgets/Dossiers/`, cœur
  testé dans `src/Vitrine.Coeur/Dossiers/` (rangement, déroulé, garde des icônes) et
  `Placement/Grille.cs`.
- Sans « Ranger le bureau » (fil 2), tout arrive d'abord dans Arrivées, par ordre alphabétique. En
  attendant le glisser : clic droit sur une icône, « Ranger dans › » ou « Retirer du dossier » ; clic
  droit sur une chemise, « Réglages du dossier » (nom, ouvrir, délai, vue, couleur ; « Supprimer le
  dossier ») et « Nouveau dossier » (couleur suivante du nuancier, première case libre de la grille sur l'écran du
  dossier d'où on le crée).
- Un dossier se déplace en glissant sa chemise, à tout moment (comme une icône du bureau), sans
  passer par le mode placement des widgets ; aimanté à la grille de 15 px, Maj sans aimant ; sa place
  est retenue sur son écran (ancrage au coin le plus proche, comme les widgets).
- Flou et opacité : les réglages `Plaque.Flou` et `Plaque.Opacite` des widgets (mêmes clés `verre.*`,
  mêmes défauts), appliqués par le même mécanisme (`Apparence`, `FondFlou`) à la chemise (sous
  l'onglet et le dos, recalculé au placement, au lâcher et au changement de fond) et à sa liste. À
  l'opacité par défaut, la chemise a la teinte de la maquette ; à 0 %, le fond flouté seul. La face
  de verre floute en plus les icônes qui passent derrière elle.
- « Afficher les icônes du bureau » masque aussi la Corbeille et « Ce PC » : les dossiers les
  reprennent. Les icônes système que Windows montre sur le Bureau (Paramètres › Icônes du bureau,
  clé `HideDesktopIcons\NewStartPanel` ; la Corbeille seule par défaut) arrivent dans les dossiers
  comme les fichiers, désignées par `::{CLSID}` : icône et menu de Windows (« Vider la Corbeille »),
  ouverture dans l'Explorateur. L'icône de la Corbeille se relit quand elle se vide ou se remplit
  (SHChangeNotifyRegister).
- Au lancement, les dossiers attendent leurs icônes (2 s au plus, ~1 s mesuré pour 68 icônes sur
  quatre fils), paraissent en fondu, puis seulement Vitrine masque les icônes de Windows. Une mise à
  jour relance sans les remettre ; la désinstallation lance `Vitrine.exe --remettre-icones`.

## Fil 4 : widgets Maison, ce qui est fait (2026-12-14)

- **Chambre** (315 × 118) : température en gros, humidité, « CO₂ 820 » dans l'en-tête, en couleur
  au-dessus d'un seuil (1 200 ppm par défaut). Réglages : titre, humidité et CO₂ affichés ou non,
  chiffres normaux ou gros, couleur et seuil de l'alerte, entités des trois capteurs.
- **Lumières** (315 × 214) : Chevet, Bureau, Imprimante (lumière de la P1S) et « Tout éteindre » ;
  clic : allumer ou éteindre ; molette sur une lampe allumée : intensité de 10 en 10 % (sans
  l'éteindre). Volet Léo : ▲ ouvrir, ■ arrêter, ▼ fermer, et sa position. Réglages : titre,
  « Tout éteindre », couleur d'une lampe allumée, nom et entité de chaque lampe et du volet (entité
  vide : pas de tuile). En mode placement, un clic sert à glisser, pas à agir.
- Une seule connexion WebSocket à Home Assistant pour les deux (`subscribe_entities` sur leurs
  seules entités : HA pousse, rien n'est interrogé), fermée quand le dernier widget s'éteint ;
  reconnexion après 5 s, 10 s, 30 s puis chaque minute ; ping toutes les 30 s.
- Adresse (`http://192.168.1.48:8123` par défaut) et jeton dans le groupe « Home Assistant » des
  réglages de l'un ou l'autre widget, communs aux deux (réglages partagés). Le jeton (longue durée,
  à créer dans HA : profil › Sécurité) est chiffré par Windows (DPAPI) dès qu'on le colle.
- Sans jeton, jeton refusé, adresse invalide ou HA injoignable : le contenu s'efface et un texte dit
  quoi faire. Code : `src/Vitrine/Widgets/Maison/`, cœur testé dans `src/Vitrine.Coeur/Maison/`.

## Ordre des fils (validé par Léo le 2026-12-14)

1 et 6 d'abord ; puis 4 et 2 en parallèle ; puis 3 et 5.
