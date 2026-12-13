using Vitrine.Coeur.Spotlight;

namespace Vitrine.Tests.Spotlight;

/// <summary>Source d'essai : rend un résultat par groupe et par requête, retient ce qu'on lui demande.</summary>
public sealed class SourceFactice(string id, params string[] groupes) : ISource
{
    public string Id => id;
    public IReadOnlyList<string> Groupes => groupes;
    public List<Requete> Requetes { get; } = [];
    public List<CancellationToken> Jetons { get; } = [];
    public Exception? Panne { get; set; }

    /// <summary>Si posé, chaque recherche attend qu'on le libère.</summary>
    public TaskCompletionSource? Barriere { get; set; }

    /// <summary>Libéré dès qu'une première requête atteint la source.</summary>
    public TaskCompletionSource PremiereRequete { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public async Task<IReadOnlyList<Resultat>> Chercher(Requete requete, CancellationToken jeton)
    {
        lock (Requetes)
        {
            Requetes.Add(requete);
            Jetons.Add(jeton);
        }
        PremiereRequete.TrySetResult();
        if (Barriere is { } b) await b.Task;
        if (Panne is not null) throw Panne;
        return Groupes.Where(g => requete.Groupe is null || requete.Groupe == g)
            .Select(g => new Resultat(id, g, Genre.Autre, $"{requete.Texte} ({g})", id, $"{id}/{g}"))
            .ToList();
    }

    public List<Resultat> Ouverts { get; } = [];

    public IReadOnlyList<ActionResultat> Actions(Resultat resultat) =>
        [new ActionResultat("Ouvrir", Geste.Entree, () => Ouverts.Add(resultat))];
}

public sealed class MoteurRechercheTests
{
    private readonly List<string> _journal = [];
    private readonly SourceFactice _applis = new("applis", "Applis");
    private readonly SourceFactice _everything = new("everything", "Dossiers", "Fichiers");
    private readonly MoteurRecherche _moteur;

    public MoteurRechercheTests()
    {
        _moteur = new MoteurRecherche([_applis, _everything], _journal.Add);
    }

    [Fact]
    public void Tab_parcourt_tout_puis_les_groupes_de_chaque_source() =>
        Assert.Equal(["Tout", "Applis", "Dossiers", "Fichiers"], _moteur.Filtres);

    [Fact]
    public async Task Les_resultats_arrivent_groupes_dans_l_ordre_des_filtres()
    {
        // Everything répond avant les applis : l'ordre d'affichage ne change pas.
        _applis.Barriere = new TaskCompletionSource();
        var recherche = _moteur.Chercher("obs", "Tout");
        await Task.Delay(20);
        _applis.Barriere.SetResult();

        var reponse = await recherche;

        Assert.NotNull(reponse);
        Assert.Equal(["Applis", "Dossiers", "Fichiers"], reponse.Groupes.Select(g => g.Nom));
        Assert.Equal("obs (Applis)", reponse.Groupes[0].Resultats[0].Titre);
        Assert.Empty(reponse.Pannes);
    }

    [Fact]
    public async Task Sur_tout_chaque_source_rend_quelques_resultats_par_groupe()
    {
        await _moteur.Chercher("obs", "Tout");

        Assert.Equal(new Requete("obs", null, MoteurRecherche.MaxSurTout), _everything.Requetes.Single());
    }

    [Fact]
    public async Task Un_filtre_n_interroge_que_la_source_du_groupe_et_en_demande_plus()
    {
        var reponse = await _moteur.Chercher("obs", "Fichiers");

        Assert.Empty(_applis.Requetes);
        Assert.Equal(new Requete("obs", "Fichiers", MoteurRecherche.MaxSurFiltre), _everything.Requetes.Single());
        Assert.Equal(["Fichiers"], reponse!.Groupes.Select(g => g.Nom));
    }

    [Fact]
    public async Task Rien_de_tape_ne_cherche_rien()
    {
        var reponse = await _moteur.Chercher("  ", "Tout");

        Assert.NotNull(reponse);
        Assert.Empty(reponse.Groupes);
        Assert.Empty(_everything.Requetes);
    }

    [Fact]
    public async Task Une_nouvelle_frappe_abandonne_la_recherche_precedente()
    {
        var lente = new TaskCompletionSource();
        _everything.Barriere = lente;
        var premiere = _moteur.Chercher("o", "Tout");
        // Attendre que la première requête soit bien chez Everything : un délai fixe ne suffit pas sur
        // une machine chargée (la CI), où elle serait annulée avant d'y arriver.
        await _everything.PremiereRequete.Task.WaitAsync(TimeSpan.FromSeconds(5));

        _everything.Barriere = null;
        var reponse = await _moteur.Chercher("ob", "Tout");

        Assert.True(_everything.Jetons[0].IsCancellationRequested);
        Assert.Equal("ob", reponse!.Texte);

        // La première finit plus tard : son résultat est jeté.
        lente.SetResult();
        Assert.Null(await premiere.WaitAsync(TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public async Task Une_source_fermee_s_affiche_en_panne_et_les_autres_repondent()
    {
        var lancer = new ActionResultat("Lancer Everything", Geste.Entree, () => { });
        _everything.Panne = new SourceIndisponibleException("Everything est fermé", lancer);

        var reponse = await _moteur.Chercher("edf", "Tout");

        Assert.Equal(["Applis"], reponse!.Groupes.Select(g => g.Nom));
        var panne = Assert.Single(reponse.Pannes);
        Assert.Equal("Everything est fermé", panne.Message);
        Assert.Same(lancer, panne.Remede);
    }

    [Fact]
    public async Task Une_erreur_imprevue_d_une_source_est_notee_au_journal()
    {
        _everything.Panne = new InvalidOperationException("boum");

        var reponse = await _moteur.Chercher("edf", "Tout");

        Assert.Contains("Recherche impossible", Assert.Single(reponse!.Pannes).Message);
        Assert.Contains("boum", Assert.Single(_journal));
    }

    [Fact]
    public async Task Les_actions_d_un_resultat_viennent_de_sa_source()
    {
        var reponse = await _moteur.Chercher("obs", "Applis");
        var resultat = reponse!.Groupes[0].Resultats[0];

        _moteur.Actions(resultat)[0].Executer();

        Assert.Equal([resultat], _applis.Ouverts);
        Assert.Empty(_moteur.Actions(resultat with { Source = "disparue" }));
    }
}
