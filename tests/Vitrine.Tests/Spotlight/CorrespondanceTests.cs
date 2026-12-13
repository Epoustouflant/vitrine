using Vitrine.Coeur.Spotlight;

namespace Vitrine.Tests.Spotlight;

public sealed class CorrespondanceTests
{
    private static string Marquer(string texte, string recherche) =>
        string.Concat(Correspondance.Segments(texte, recherche).Select(s => s.Marque ? $"[{s.Texte}]" : s.Texte));

    [Theory]
    [InlineData("OBS Studio", "obs", "[OBS] Studio")]
    [InlineData("obs-studio", "obs", "[obs]-studio")]
    [InlineData("Facture EDF janvier.pdf", "facture edf", "[Facture] [EDF] janvier.pdf")]
    [InlineData("Paramètres", "parametres", "[Paramètres]")]
    [InlineData("replay_par_jeu.lua", "obs", "replay_par_jeu.lua")]
    [InlineData("banane", "an", "b[anan]e")]
    [InlineData("Bilan", "", "Bilan")]
    public void Les_termes_cherches_sont_marques_dans_le_texte(string texte, string recherche, string attendu) =>
        Assert.Equal(attendu, Marquer(texte, recherche));

    [Fact]
    public void Un_texte_correspond_s_il_contient_tous_les_termes()
    {
        Assert.NotNull(Correspondance.Score("Visual Studio Code", "code vis"));
        Assert.Null(Correspondance.Score("Visual Studio Code", "code obs"));
    }

    [Fact]
    public void Le_debut_du_nom_passe_avant_le_debut_d_un_mot_qui_passe_avant_le_milieu()
    {
        var debut = Correspondance.Score("Code", "co")!.Value;
        var mot = Correspondance.Score("Visual Studio Code", "co")!.Value;
        var milieu = Correspondance.Score("Discord", "co")!.Value;

        Assert.True(debut < mot);
        Assert.True(mot < milieu);
    }

    [Fact]
    public void Un_nom_qui_commence_par_le_mot_entier_passe_devant_un_nom_plus_long()
    {
        var motEntier = Correspondance.Score("OBS Studio", "obs")!.Value;
        var debut = Correspondance.Score("Obsidian", "obs")!.Value;

        Assert.True(motEntier < debut);
    }
}
