using Vitrine.Coeur;
using Vitrine.Coeur.Dossiers;

namespace Vitrine.Tests.Dossiers;

public class GardeIconesTests : IDisposable
{
    private readonly string _dossier = Path.Combine(Path.GetTempPath(), "vitrine-garde-" + Guid.NewGuid().ToString("N"));
    private string Fichier => Path.Combine(_dossier, "reglages.json");

    /// <summary>Le réglage « Afficher les icônes du bureau » de l'Explorateur.</summary>
    private sealed class Explorateur(bool visibles = true) : IIconesBureau
    {
        public bool Visibles { get; set; } = visibles;
        public int Bascules { get; private set; }

        public bool Montrer(bool visibles)
        {
            if (Visibles != visibles) Bascules++;
            Visibles = visibles;
            return true;
        }
    }

    private GardeIcones Garde(Explorateur explorateur)
    {
        var magasin = new MagasinReglages(Fichier);
        magasin.Charger();
        return new GardeIcones(explorateur, magasin);
    }

    public void Dispose()
    {
        if (Directory.Exists(_dossier)) Directory.Delete(_dossier, true);
    }

    [Fact]
    public void Les_dossiers_allumes_masquent_les_icones_et_quitter_par_le_menu_les_remet()
    {
        var explorateur = new Explorateur();
        var garde = Garde(explorateur);

        garde.Masquer();
        Assert.False(explorateur.Visibles);

        garde.Remettre();
        Assert.True(explorateur.Visibles);
    }

    [Fact]
    public void Le_masquage_tient_d_une_session_a_l_autre_sans_rebasculer()
    {
        var explorateur = new Explorateur();
        Garde(explorateur).Masquer();

        // Fermeture de session : Vitrine s'arrête sans rien remettre. Session suivante :
        var garde = Garde(explorateur);
        garde.Masquer();
        garde.AuLancement(dossiersAllumes: true);

        Assert.False(explorateur.Visibles);
        Assert.Equal(1, explorateur.Bascules);

        // Et c'est bien Vitrine qui les a masquées : couper les dossiers les remet.
        garde.Remettre();
        Assert.True(explorateur.Visibles);
    }

    [Fact]
    public void Si_les_dossiers_ne_s_affichent_pas_au_relancement_les_icones_reviennent()
    {
        var explorateur = new Explorateur();
        Garde(explorateur).Masquer();

        // Plantage, puis relance où le module des dossiers échoue à s'allumer.
        Garde(explorateur).AuLancement(dossiersAllumes: false);

        Assert.True(explorateur.Visibles);
    }

    [Fact]
    public void Des_icones_masquees_par_Leo_lui_meme_le_restent_quand_on_coupe_les_dossiers()
    {
        var explorateur = new Explorateur(visibles: false);
        var garde = Garde(explorateur);

        garde.Masquer();
        garde.Remettre();
        garde.AuLancement(dossiersAllumes: false);

        Assert.False(explorateur.Visibles);
        Assert.Equal(0, explorateur.Bascules);
    }
}
