using System.Text.Json.Nodes;

namespace Vitrine.Coeur.Maison;

/// <summary>
/// Une seule connexion à Home Assistant pour tous les widgets Maison allumés : chacun la prend avec
/// ses entités, la connexion suit leur réunion, et se ferme quand le dernier la rend. Une autre
/// adresse ou un autre jeton ouvre une autre connexion (le temps que chaque widget reprenne la
/// nouvelle). Appelé sur le fil de l'interface.
/// </summary>
public sealed class PartageMaison(Func<Uri, string, ConnexionHomeAssistant> creer)
{
    private readonly Dictionary<(Uri, string), (ConnexionHomeAssistant Connexion, List<Abonne> Abonnes)> _connexions = [];

    /// <summary>Prend la connexion ; <paramref name="change"/> est appelé (depuis un fil de fond) à chaque nouvelle.</summary>
    public Abonne Prendre(string adresse, string jeton, IReadOnlyCollection<string> entites, Action change)
    {
        jeton = jeton.Trim();
        if (jeton == "") return new Abonne(this, null, EtatConnexion.SansJeton, entites, change);
        if (AdresseHomeAssistant.WebSocket(adresse) is not { } uri)
            return new Abonne(this, null, EtatConnexion.AdresseInvalide, entites, change);

        lock (_connexions)
        {
            var cle = (uri, jeton);
            if (!_connexions.TryGetValue(cle, out var entree))
            {
                entree = (creer(uri, jeton), []);
                _connexions[cle] = entree;
                entree.Connexion.Demarrer();
            }
            var abonne = new Abonne(this, entree.Connexion, EtatConnexion.EnConnexion, entites, change);
            entree.Abonnes.Add(abonne);
            entree.Connexion.Change += abonne.Prevenir;
            Resuivre(entree);
            return abonne;
        }
    }

    private void Rendre(Abonne abonne)
    {
        if (abonne.Connexion is not { } connexion) return;
        lock (_connexions)
        {
            connexion.Change -= abonne.Prevenir;
            var (cle, entree) = _connexions.FirstOrDefault(c => c.Value.Connexion == connexion);
            if (entree.Abonnes is null || !entree.Abonnes.Remove(abonne)) return;
            if (entree.Abonnes.Count > 0)
            {
                Resuivre(entree);
                return;
            }
            _connexions.Remove(cle);
            connexion.Dispose();
        }
    }

    private static void Resuivre((ConnexionHomeAssistant Connexion, List<Abonne> Abonnes) entree) =>
        entree.Connexion.Suivre(entree.Abonnes.SelectMany(a => a.Entites));

    /// <summary>Ce qu'un widget tient de la connexion partagée ; à rendre (Dispose) à l'extinction.</summary>
    public sealed class Abonne : IDisposable
    {
        private readonly PartageMaison _partage;
        private readonly EtatConnexion _etatSansConnexion;
        private Action? _change;

        internal Abonne(PartageMaison partage, ConnexionHomeAssistant? connexion, EtatConnexion etat,
            IReadOnlyCollection<string> entites, Action change)
        {
            _partage = partage;
            Connexion = connexion;
            _etatSansConnexion = etat;
            Entites = entites.ToArray();
            _change = change;
        }

        internal ConnexionHomeAssistant? Connexion { get; }
        internal IReadOnlyList<string> Entites { get; }

        public EtatConnexion Etat => Connexion?.Etat ?? _etatSansConnexion;
        public TimeSpan? ProchainEssai => Connexion?.ProchainEssai;

        public EtatEntite? Lire(string entite) => Connexion?.Lire(entite);

        public Task<bool> Appeler(string domaine, string service, IEnumerable<string> entites, JsonObject? donnees = null) =>
            Connexion?.Appeler(domaine, service, entites, donnees) ?? Task.FromResult(false);

        internal void Prevenir() => _change?.Invoke();

        public void Dispose()
        {
            _change = null;
            _partage.Rendre(this);
        }
    }
}
