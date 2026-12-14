using Vitrine.Coeur.Maison;

namespace Vitrine.Tests.Maison;

/// <summary>Chambre et Lumières partagent une seule connexion à Home Assistant.</summary>
public sealed class PartageMaisonTests
{
    private readonly List<ConnexionHomeAssistant> _creees = [];

    private PartageMaison Partage() => new((adresse, jeton) =>
    {
        // Jamais joignable : on ne regarde ici que qui partage quoi.
        var c = new ConnexionHomeAssistant(adresse, jeton, (_, _) => Task.FromException<ICanal>(new IOException("hors ligne")),
            (_, arret) => Task.Delay(Timeout.Infinite, arret));
        _creees.Add(c);
        return c;
    });

    [Fact]
    public void Deux_widgets_a_la_meme_adresse_partagent_une_connexion_qui_suit_toutes_leurs_entites()
    {
        var partage = Partage();

        using var chambre = partage.Prendre("http://ha:8123", "jeton", ["sensor.co2"], () => { });
        using var lumieres = partage.Prendre("http://ha:8123", "jeton", ["light.chevet", "sensor.co2"], () => { });

        var connexion = Assert.Single(_creees);
        Assert.Equal(["light.chevet", "sensor.co2"], connexion.Suivies);
    }

    [Fact]
    public void La_connexion_se_ferme_quand_le_dernier_widget_la_rend()
    {
        var partage = Partage();
        var chambre = partage.Prendre("http://ha:8123", "jeton", ["sensor.co2"], () => { });
        var lumieres = partage.Prendre("http://ha:8123", "jeton", ["light.chevet"], () => { });

        chambre.Dispose();
        Assert.False(_creees[0].Fermee);
        Assert.Equal(["light.chevet"], _creees[0].Suivies);

        lumieres.Dispose();
        Assert.True(_creees[0].Fermee);
    }

    [Fact]
    public void Un_autre_jeton_ouvre_une_autre_connexion()
    {
        var partage = Partage();

        using var a = partage.Prendre("http://ha:8123", "ancien", ["sensor.co2"], () => { });
        using var b = partage.Prendre("http://ha:8123", "neuf", ["sensor.co2"], () => { });

        Assert.Equal(2, _creees.Count);
    }

    [Fact]
    public void Sans_jeton_ou_avec_une_adresse_invalide_rien_ne_s_ouvre_et_l_etat_le_dit()
    {
        var partage = Partage();

        using var sansJeton = partage.Prendre("http://ha:8123", " ", ["sensor.co2"], () => { });
        using var mauvaise = partage.Prendre("ftp://ha", "jeton", ["sensor.co2"], () => { });

        Assert.Empty(_creees);
        Assert.Equal(EtatConnexion.SansJeton, sansJeton.Etat);
        Assert.Equal(EtatConnexion.AdresseInvalide, mauvaise.Etat);
        Assert.Null(sansJeton.Lire("sensor.co2"));
    }
}
