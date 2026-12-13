using Vitrine.Coeur;

namespace Vitrine.Tests;

public class JournalTests
{
    private static readonly DateTimeOffset Midi = new(2026, 12, 13, 12, 0, 0, TimeSpan.FromHours(1));

    [Fact]
    public void Ecrit_une_ligne_datee_avec_sa_source()
    {
        using var d = new DossierTemporaire();
        var journal = new Journal(d.Chemins.Journal, horloge: () => Midi);

        journal.Ecrire("socle", "lancé");

        Assert.Equal("2026-12-13 12:00:00 [socle] lancé", File.ReadAllText(d.Chemins.Journal).TrimEnd());
    }

    [Fact]
    public void Trop_gros_il_garde_l_ancien_de_cote()
    {
        using var d = new DossierTemporaire();
        var journal = new Journal(d.Chemins.Journal, tailleMax: 50, horloge: () => Midi);

        journal.Ecrire("socle", new string('a', 60));
        journal.Ecrire("socle", "neuf");

        Assert.Contains("neuf", File.ReadAllText(d.Chemins.Journal));
        Assert.DoesNotContain("aaa", File.ReadAllText(d.Chemins.Journal));
        Assert.Contains("aaa", File.ReadAllText(d.Chemins.Journal + ".1"));
    }

    [Fact]
    public void Une_ecriture_impossible_ne_fait_pas_tomber_l_app()
    {
        using var d = new DossierTemporaire();
        Directory.CreateDirectory(d.Chemins.Journal); // un dossier à la place du fichier
        new Journal(d.Chemins.Journal).Ecrire("socle", "perdu");
    }
}
