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
- Tests automatiques pour la logique (cœur séparé de l'interface) ; l'affichage se vérifie sur le PC
  par une capture d'écran.
- Commits petits, message à l'impératif qui dit ce qui change.
