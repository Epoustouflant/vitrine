using Vitrine.Coeur;

namespace Vitrine.Tests;

public class DemarrageWindowsTests
{
    private sealed class CleFactice : ICleDemarrage
    {
        public Dictionary<string, string> Valeurs { get; } = [];
        public int Ecritures { get; private set; }
        public string? Lire(string nom) => Valeurs.GetValueOrDefault(nom);

        public void Ecrire(string nom, string commande)
        {
            Ecritures++;
            Valeurs[nom] = commande;
        }

        public void Supprimer(string nom) => Valeurs.Remove(nom);
    }

    private const string Exe = @"C:\Users\x\AppData\Local\Programs\Vitrine\Vitrine.exe";

    [Fact]
    public void Inscrit_l_exe_entre_guillemets()
    {
        var cle = new CleFactice();
        new DemarrageWindows(cle, Exe).Appliquer(true);
        Assert.Equal($"\"{Exe}\"", cle.Valeurs["Vitrine"]);
    }

    [Fact]
    public void Ne_reecrit_pas_une_inscription_deja_juste()
    {
        var cle = new CleFactice();
        var d = new DemarrageWindows(cle, Exe);
        d.Appliquer(true);
        d.Appliquer(true);
        Assert.Equal(1, cle.Ecritures);
    }

    [Fact]
    public void Reinscrit_un_exe_deplace()
    {
        var cle = new CleFactice();
        cle.Valeurs["Vitrine"] = "\"D:\\ancien\\Vitrine.exe\"";
        new DemarrageWindows(cle, Exe).Appliquer(true);
        Assert.Equal($"\"{Exe}\"", cle.Valeurs["Vitrine"]);
    }

    [Fact]
    public void Desinscrit_quand_on_n_en_veut_plus()
    {
        var cle = new CleFactice();
        var d = new DemarrageWindows(cle, Exe);
        d.Appliquer(true);
        d.Appliquer(false);
        Assert.False(d.EstInscrit);
    }
}
