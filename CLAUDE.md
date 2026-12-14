# Vitrine : règles du code

- Tout en français : interface, commentaires, messages de commit, noms de fonctions et de variables
  quand c'est naturel.
- App Windows en C# (.NET, WPF), appuyée sur le .NET Desktop du PC plutôt qu'en exe autonome. Une
  seule app : chaque widget est un module interne, désactivable ; pas de plugins chargés à chaud.
- Légèreté d'abord : pas de boucle de rendu continue (redessiner sur événement), pas d'interrogation
  en boucle serrée, un module désactivé ne tourne pas du tout. Viser une consommation CPU négligeable
  au repos.
- Les widgets ne volent pas le focus et laissent passer les clics hors de leur surface quand c'est
  leur rôle. Le socle de Témoin (`~/dev/temoin` : fenêtres sans focus, raccourci global, démarrage
  avec Windows, mise à jour depuis GitHub, installeur) se reprend par copie, pas par dépendance.
- Interface : textes courts ; une erreur dit ce qui se passe et quoi faire. Les maquettes de
  `docs/maquette/` font référence ; un écart se valide avec Léo par une nouvelle planche.
- Un nouveau widget (ou un nouveau verre) n'a pas de bordure par défaut : sa plaque part sans
  filet (`Plaque.Bordure` éteint), on l'allume au besoin dans ses réglages.
- Tests automatiques pour la logique (cœur séparé de l'interface) ; l'affichage se vérifie sur le PC
  par une capture d'écran.
- Commits petits, message à l'impératif qui dit ce qui change.

## Essayer l'app sur le PC : une place, une file d'attente

Un seul fil essaie Vitrine sur le PC à la fois (raccourcis globaux, fenêtres, clics simulés).
Avant d'essayer l'app sur le PC, prends la place ; libère-la à la fin, même en cas d'échec.

- Script : `%USERPROFILE%\Vitrine-essais\place-pc.ps1` (source `outils/place-pc.ps1` ; s'il manque
  sur le PC ou diffère du dépôt, le recopier par `mcp__pc__copier_vers_pc`). Par `mcp__pc__powershell` :
  - `& "$env:USERPROFILE\Vitrine-essais\place-pc.ps1" prendre <fil>` : prend la place, ou attend
    son tour jusqu'à 90 s. Sortie « Pas encore ton tour » (code 2) : relancer la même commande (ou
    `-Attente 550` avec `delai_s` 600), sans rien lancer sur le PC en attendant.
  - `... liberer <fil>` : arrête la copie d'essai du fil, efface `%USERPROFILE%\Vitrine-<fil>` et
    `%APPDATA%\Vitrine-fil-<fil>`, rend la place.
  - `... etat` : qui tient la place, depuis quand, qui attend ; journal dans `Vitrine-essais\journal.txt`.
- Prendre la place juste avant de copier l'exe sur le PC (construire avant), et la relancer
  (`prendre`) au moins toutes les 20 min pendant un long essai : une place non prolongée est
  reprise par le fil suivant, qui arrête et efface la copie du fil en retard.
- Conventions de la copie d'essai, que `liberer` nettoie : exe dans `%USERPROFILE%\Vitrine-<fil>\`,
  lancé avec `--instance fil-<fil>`. La copie installée n'est jamais touchée.
- Un geste à demander à Léo (glisser entre écrans…) se fait place tenue ; libérer après sa réponse.
