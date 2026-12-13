# Vitrine : découpage en fils (proposition du 2026-12-13, à valider)

Maquettes de référence : `docs/maquette/` (catalogue, placement, Spotlight). La police Bahnschrift
n'est pas versionnée : la copier depuis `C:\Windows\Fonts\bahnschrift.ttf` du PC pour les ouvrir.

## Fil 1 : socle de l'app (d'abord, seul)

Solution .NET 10 WPF : `Vitrine.Coeur` (logique, sans WPF), `Vitrine` (app), `Vitrine.Tests`.
Repris de Témoin par copie : verrou d'instance, fenêtres sans focus (`WS_EX_NOACTIVATE`,
`WS_EX_TOOLWINDOW`), raccourcis globaux (`RegisterHotKey`), démarrage avec Windows, journal.
Nouveau : icône de la zone de notification (ouvrir le catalogue, placement, quitter), réglages JSON
dans `%APPDATA%\Vitrine`, contrat d'un module (`IWidget` : nom, réglages, allumer, éteindre ; éteint,
il ne garde ni fenêtre, ni minuterie, ni abonnement). Mise à jour GitHub et installeur : en fin de
fil ou dans un fil 4, comme Témoin (dépôt à passer public le moment venu).

## Fil 2 : catalogue et placement (après le 1, en parallèle du 3)

Fenêtre du catalogue (étagère, interrupteurs, volet de réglages), mode placement sur les trois écrans
(voile, aimant à 24 px vers les neuf points d'ancrage, Maj sans aimant, flèches au pixel, taille par la
poignée), niveau « sous les fenêtres » ou « toujours devant ». Logique testée dans le cœur : calcul
d'ancrage et de marges, recalage quand un écran disparaît ou change de résolution, DPI par écran.
Un widget factice suffit pour l'éprouver ; Chambre et leo-server viendront dans leurs propres fils.

## Fil 3 : widget Spotlight (après le 1, en parallèle du 2)

Barre centrée sur l'écran de la souris, Alt+Espace. Source Everything par le SDK (IPC avec le client
Everything 1.4) : requête à chaque frappe, sur un fil de fond, la précédente abandonnée ; groupes
Applis, Dossiers, Fichiers ; Tab change de source. Applis lues dans `shell:AppsFolder` (Everything ne
voit pas les applis du Store). Récents tenus par Vitrine. Erreur « Everything ne répond pas » avec
lancement. Contrat de source (`ISource` : chercher, actions) pour brancher plus tard Maison, Jellyfin
et Muninn sans toucher à la barre.

## Sur le PC

- Everything 1.4.1.1032 installé, service et client lancés au démarrage : rien à faire.
- SDK Everything 2 : `Everything64.dll`, livrée avec Vitrine (appelée par P/Invoke), rien à installer.
  Ne pas passer à Everything 1.5 sans revoir le SDK (1.5 a le sien).
- .NET Desktop 10 : déjà là pour Témoin.
- PowerToys Run est coupé, donc Alt+Espace est libre ; la Command Palette reste sur Win+Alt+Espace.
