# Vitrine : découpage en fils (proposition du 2026-12-13, à valider)

Maquettes de référence : `docs/maquette/` (`vitrine.html` : bureau, étagère, glisser, réglage, réglages ; `spotlight.html` ; `bureau.html` : les 3 écrans, widgets proposés et cases, voir `docs/bureau.md`). La police Bahnschrift
n'est pas versionnée : la copier depuis `C:\Windows\Fonts\bahnschrift.ttf` du PC pour les ouvrir.

## Fil 1 : socle de l'app (d'abord, seul)

Solution .NET 10 WPF : `Vitrine.Coeur` (logique, sans WPF), `Vitrine` (app), `Vitrine.Tests`.
Repris de Témoin par copie : verrou d'instance, fenêtres sans focus (`WS_EX_NOACTIVATE`,
`WS_EX_TOOLWINDOW`), raccourcis globaux (`RegisterHotKey`), démarrage avec Windows, journal.
Icône : `logo/vitrine.ico` (16 à 256 px, dessin simplifié `logo-petit.svg` jusqu'à 32 px). Nouveau : icône de la zone de notification (ouvrir l'étagère, quitter), réglages JSON
dans `%APPDATA%\Vitrine`, contrat d'un module (`IWidget` : nom, réglages, allumer, éteindre ; éteint,
il ne garde ni fenêtre, ni minuterie, ni abonnement). Mise à jour GitHub et installeur : en fin de
fil ou dans un fil 4, comme Témoin (dépôt à passer public le moment venu).

## Fil 2 : étagère et placement (après le 1, en parallèle du 3)

Pas de fenêtre d'app (choix de Léo, 2026-12-13 : « pas l'impression d'ouvrir une app, pas de blabla »).
Ctrl+Alt+V ou l'icône fait monter une étagère de verre au bas de l'écran ; on en tire un widget pour le
poser sur le bureau (il s'allume), on l'y remet ou « Ranger » pour l'enlever (il s'éteint, plus rien ne
tourne). Aimant aux bords à 24 px, Maj sans aimant. Clic droit sur un widget : taille (3 crans),
« Toujours devant », « Ranger ». Spotlight est une pastille de l'étagère, allumée ou non d'un clic.
Logique testée dans le cœur : aimant et ancrage déduits de la position (coin le plus proche),
recalage quand un écran disparaît ou change de résolution, DPI par écran. Un widget factice suffit.

## Fil 3 : widget Spotlight (après le 1, en parallèle du 2)

Barre centrée sur l'écran de la souris, Alt+Espace. Source Everything par le SDK (IPC avec le client
Everything 1.4) : requête à chaque frappe, sur un fil de fond, la précédente abandonnée ; groupes
Applis, Dossiers, Fichiers ; Tab change de source. Applis lues dans `shell:AppsFolder` (Everything ne
voit pas les applis du Store). Récents tenus par Vitrine. Erreur « Everything est fermé » avec
lancement. Contrat de source (`ISource` : chercher, actions) pour brancher plus tard Maison, Jellyfin
et Muninn sans toucher à la barre.

## Sur le PC

- Everything 1.4.1.1032 installé, service et client lancés au démarrage : rien à faire.
- SDK Everything 2 : `Everything64.dll`, livrée avec Vitrine (appelée par P/Invoke), rien à installer.
  Ne pas passer à Everything 1.5 sans revoir le SDK (1.5 a le sien).
- .NET Desktop 10 : déjà là pour Témoin.
- PowerToys Run est coupé, donc Alt+Espace est libre ; la Command Palette reste sur Win+Alt+Espace.
