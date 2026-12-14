using Vitrine.Coeur;

namespace Vitrine.Tests;

public class MesureDemarrageTests
{
    private static readonly DateTimeOffset Session = new(2026, 12, 14, 8, 0, 0, TimeSpan.Zero);

    [Fact]
    public void A_l_ouverture_de_session_dit_le_delai_total_et_sa_part_windows()
    {
        var m = new MesureDemarrage(Session, Session.AddSeconds(4.1), Session.AddSeconds(4.6),
            Session.AddSeconds(5.25), Session.AddSeconds(6.0));

        Assert.Equal("affichée 5,25 s après l'ouverture de session (lancée par Windows à 4,10 s, "
            + "prête 0,50 s plus tard, premiers widgets 0,65 s après) ; tous les widgets à 6,00 s",
            m.Texte());
    }

    [Fact]
    public void Lancee_a_la_main_dit_seulement_son_propre_delai()
    {
        var lancee = Session.AddHours(2);
        var m = new MesureDemarrage(null, lancee, lancee.AddSeconds(0.325), lancee.AddSeconds(0.5), lancee.AddSeconds(0.9));

        Assert.Equal("affichée 0,50 s après son lancement (prête à 0,33 s) ; tous les widgets à 0,90 s", m.Texte());
    }
}
