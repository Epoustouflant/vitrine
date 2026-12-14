# Classement du bureau de Léo (fil 570, validé et appliqué le 2026-12-14)

Relevé sur le PC le 2026-12-14 : 69 icônes visibles, 46 sur `C:\Users\leoml\Desktop` et 23 sur
`C:\Users\Public\Desktop` (« public » ci-dessous). Les fichiers cachés (`desktop.ini`, le fichier de
verrou de Word `~$ctureClient - Facture.docx`) ne comptent pas : Vitrine ne les montre pas.

Données : [`classement-bureau.json`](classement-bureau.json), au format des options du module
« dossiers » (`EtatDossiers` : `Id`, `Nom`, `Elements` en chemins complets, `Reglages.couleur`,
`Place` à null pour que Vitrine pose les chemises en grille). Le test `ClassementBureauTests`
vérifie que le cœur le relit sans rien perdre ni doubler et que le bureau relevé n'envoie rien dans
Arrivées. Rien n'est déplacé ni supprimé.

## Les 9 dossiers

| Dossier | Couleur | Contenu |
|---|---|---|
| Jeux (18) | laiton `#D6B06E` | celui que Léo a déjà fait dans Vitrine (17 icônes, Minecraft compris, 0,5 s, vue Icônes), plus DeSmuME |
| Lanceurs (5) | orange `#FFB020` | Steam, Epic Games Launcher, EA (publics), Ubisoft Connect, Rockstar Games Launcher |
| Internet (7) | bleu `#6EB8FF` | Léo - Brave, Firefox.exe, Discord, YouTube Music, Muninn, Nextcloud (publics), iCloud |
| Création (9) | violet `#B79CFF` | OBS Studio, Audacity, HandBrake (publics), Subtitle Edit, Bambu Studio, MeshLab, SOLIDWORKS 2020, SOLIDWORKS PCB 2020 (publics), ArtCraft Launcher |
| Outils (8) | vert `#7CE0B5` | Everything (public), Docker Desktop, Postman, MQTT Explorer, WinSCP, Arduino IDE, Oracle VirtualBox (public), DeejControl |
| Matériel (10) | rouge `#FF6B5B` | iCUE (public), code couleur icue.txt, Logitech G HUB, ROG AZOTH, RGBFusion (publics), DS4Windows, PlayStation Accessories, NVIDIA App (publics), ASUS DriverHub, Cinebench |
| Notes (5) | rose `#FF8FA3` | Obsidian, Anki, Prompt ChatGPT.txt, mixabit.txt, site paypal acheter pas cher.txt |
| Coffre (6) | blanc `#EEF1F5` | Cryptomator, VeraCrypt (public), Electrum, graine portefeuille bitcoin.txt, Tor Browser (raccourci), dossier Tor Browser |
| Arrivées (1) | gris `#9AA3AE` | non.exe |

Le nuancier a 8 teintes pour 9 dossiers : Arrivées prend un gris hors nuancier (le cœur accepte
toute couleur `#RRGGBB`).

## Règles qui en sortent (pour « Ranger le bureau », fil 2)

- `steam://rungameid/…` et `com.epicgames.launcher://apps/…` (`.url`) → Jeux ; un exe de jeu
  connu (FC27, DeSmuME) et les lanceurs Minecraft (choix de Léo) → Jeux.
- Cible dans `Steam`, `Epic Games\Launcher`, `EA Desktop`, `Ubisoft Game Launcher`,
  `Rockstar Games\Launcher` → Lanceurs.
- `.txt` → Notes, sauf un nom qui désigne un logiciel rangé ailleurs (« code couleur icue »).
- Le reste se range à la main ; l'inconnu va dans Arrivées.

## L'appliquer

Le cœur du fil 567 (fusionné) relit ce fichier tel quel : rien à coder. Le 2026-12-14, la Vitrine
installée a déjà le module allumé, avec « Jeux » (`d1`), un « Nouveau dossier » vide (`d2`) et
Arrivées. Vitrine arrêtée (par son menu, pour qu'elle remette les icônes), dans
`Widgets.dossiers.Options.Dossiers` de `%APPDATA%\Vitrine\reglages.json` : garder la `Place` de
`d1` et d'Arrivées, supprimer `d2`, poser les dossiers du JSON, puis relancer Vitrine. Les nouveaux
dossiers sans place se rangent en grille sur l'écran principal ; Léo les déplace ensuite.

Appliqué le 2026-12-14 de cette façon, la fusion faite en Python sur le serveur (un aller-retour par
`ConvertFrom-Json`/`ConvertTo-Json` de PowerShell 5 abîme le JSON : tableaux d'un élément aplatis,
accents échappés). Copie d'avant : `%APPDATA%\Vitrine\reglages.json.avant-570`. Le verrou de Word a
été supprimé.
