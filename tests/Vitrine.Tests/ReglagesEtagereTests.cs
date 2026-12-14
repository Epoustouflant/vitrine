using Vitrine.Coeur;
using Vitrine.Coeur.Modules;

namespace Vitrine.Tests;

/// <summary>L'étagère de verre a la même plaque que les widgets, retenue dans les réglages de Vitrine.</summary>
public sealed class ReglagesEtagereTests : IDisposable
{
    private readonly DossierTemporaire _dossier = new();
    private readonly MagasinReglages _magasin;

    public ReglagesEtagereTests()
    {
        _magasin = new MagasinReglages(_dossier.Chemins.Reglages);
        _magasin.Charger();
    }

    public void Dispose() => _dossier.Dispose();

    private EditeurReglages Etagere() => EditeurReglages.Etagere(_magasin);

    [Fact]
    public void L_etagere_a_les_reglages_de_la_plaque_et_leurs_defauts()
    {
        var e = Etagere();

        Assert.Equal("Étagère", e.Nom);
        Assert.Equal(Plaque.Reglages, e.Reglages);
        Assert.Equal(20, e.Valeur(Plaque.Flou));
        Assert.Equal(45, e.Valeur(Plaque.Opacite));
    }

    [Fact]
    public void Un_reglage_change_est_retenu_d_un_lancement_a_l_autre_et_annonce()
    {
        var e = Etagere();
        var annonces = new List<Reglage>();
        e.Change += annonces.Add;

        e.Changer(Plaque.Opacite, 60.0);
        e.Changer(Plaque.Opacite, 60.0);

        Assert.Equal([Plaque.Opacite], annonces);
        var relu = new MagasinReglages(_dossier.Chemins.Reglages);
        relu.Charger();
        Assert.Equal(60, EditeurReglages.Etagere(relu).Valeur(Plaque.Opacite));
    }

    [Fact]
    public void Ramener_le_flou_a_zero_remet_l_opacite_du_verre_sans_flou()
    {
        var e = Etagere();
        e.Changer(Plaque.Opacite, 30.0);

        e.Changer(Plaque.Flou, 0.0);
        Assert.Equal(80, e.Valeur(Plaque.Opacite));
        e.Changer(Plaque.Opacite, 70.0);
        e.Changer(Plaque.Flou, 10.0);
        Assert.Equal(45, e.Valeur(Plaque.Opacite));
        e.Changer(Plaque.Opacite, 35.0);
        e.Changer(Plaque.Flou, 30.0);
        Assert.Equal(35, e.Valeur(Plaque.Opacite));
    }

    [Fact]
    public void Par_defaut_remet_tout_et_annonce_ce_qui_avait_change()
    {
        var e = Etagere();
        e.Changer(Plaque.Bordure, false);
        var annonces = new List<Reglage>();
        e.Change += annonces.Add;

        e.ToutParDefaut();

        Assert.True(e.Valeur(Plaque.Bordure));
        Assert.Equal([Plaque.Bordure], annonces);
    }
}
