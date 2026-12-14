using System.Xml.Linq;
using Vitrine.Coeur;

namespace Vitrine.Tests;

public class DemarrageWindowsTests
{
    private sealed class PlanificateurFactice : IPlanificateurTaches
    {
        public Dictionary<string, string> Taches { get; } = [];
        public int Creations { get; private set; }
        public string? LireXml(string nom) => Taches.GetValueOrDefault(nom);

        public void Creer(string nom, string xml)
        {
            Creations++;
            Taches[nom] = xml;
        }

        public void Supprimer(string nom) => Taches.Remove(nom);
    }

    private sealed class CleRunFactice : ICleDemarrage
    {
        public Dictionary<string, string> Valeurs { get; } = [];
        public string? Lire(string nom) => Valeurs.GetValueOrDefault(nom);
        public void Supprimer(string nom) => Valeurs.Remove(nom);
    }

    private const string Exe = @"C:\Users\x\AppData\Local\Programs\Vitrine\Vitrine.exe";
    private const string Sid = "S-1-5-21-1-2-3-1001";
    private static readonly XNamespace Ns = "http://schemas.microsoft.com/windows/2004/02/mit/task";

    private readonly PlanificateurFactice _taches = new();
    private readonly CleRunFactice _run = new();

    private DemarrageWindows Demarrage(string exe = Exe) => new(_taches, _run, exe, Sid);

    [Fact]
    public void Cree_une_tache_a_l_ouverture_de_session_qui_lance_l_exe()
    {
        Demarrage().Appliquer(true);

        var tache = XDocument.Parse(_taches.Taches["Vitrine"]);
        var exec = tache.Descendants(Ns + "Exec").Single();
        Assert.Equal(Exe, exec.Element(Ns + "Command")!.Value);
        Assert.Equal("--ouverture-session", exec.Element(Ns + "Arguments")!.Value);
        Assert.Equal(@"C:\Users\x\AppData\Local\Programs\Vitrine", exec.Element(Ns + "WorkingDirectory")!.Value);
        Assert.Equal(Sid, tache.Descendants(Ns + "LogonTrigger").Single().Element(Ns + "UserId")!.Value);
    }

    [Fact]
    public void La_tache_tourne_sans_droits_ni_limite_de_temps_en_priorite_normale()
    {
        Demarrage().Appliquer(true);

        var tache = XDocument.Parse(_taches.Taches["Vitrine"]);
        string Valeur(string nom) => tache.Descendants(Ns + nom).Single().Value;
        Assert.Equal("InteractiveToken", Valeur("LogonType"));
        Assert.Equal("LeastPrivilege", Valeur("RunLevel"));
        Assert.Equal("PT0S", Valeur("ExecutionTimeLimit"));
        Assert.Equal("4", Valeur("Priority"));
        Assert.Equal("false", Valeur("DisallowStartIfOnBatteries"));
        Assert.Equal("false", Valeur("StopIfGoingOnBatteries"));
    }

    [Fact]
    public void Ne_recree_pas_une_tache_deja_juste()
    {
        var d = Demarrage();
        d.Appliquer(true);
        d.Appliquer(true);
        Assert.Equal(1, _taches.Creations);
        Assert.True(d.EstInscrit);
    }

    [Fact]
    public void Recree_la_tache_d_un_exe_deplace()
    {
        Demarrage(@"D:\ancien\Vitrine.exe").Appliquer(true);
        Demarrage().Appliquer(true);
        var exec = XDocument.Parse(_taches.Taches["Vitrine"]).Descendants(Ns + "Exec").Single();
        Assert.Equal(Exe, exec.Element(Ns + "Command")!.Value);
    }

    [Fact]
    public void Supprime_la_tache_quand_on_n_en_veut_plus()
    {
        var d = Demarrage();
        d.Appliquer(true);
        d.Appliquer(false);
        Assert.Empty(_taches.Taches);
        Assert.False(d.EstInscrit);
    }

    [Fact]
    public void Retire_l_ancienne_valeur_de_la_cle_Run()
    {
        _run.Valeurs["Vitrine"] = $"\"{Exe}\"";
        Demarrage().Appliquer(true);
        Assert.Empty(_run.Valeurs);
        Assert.True(_taches.Taches.ContainsKey("Vitrine"));
    }

    [Fact]
    public void Retire_aussi_la_cle_Run_quand_on_ne_veut_plus_demarrer()
    {
        _run.Valeurs["Vitrine"] = $"\"{Exe}\"";
        Demarrage().Appliquer(false);
        Assert.Empty(_run.Valeurs);
        Assert.Empty(_taches.Taches);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("ERREUR : Le fichier spécifié est introuvable.")]
    public void Une_reponse_qui_n_est_pas_une_tache_n_a_pas_de_commande(string? xml) =>
        Assert.Null(DemarrageWindows.CommandeDe(xml));
}
