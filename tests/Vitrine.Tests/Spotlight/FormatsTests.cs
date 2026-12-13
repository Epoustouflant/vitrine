using Vitrine.Coeur.Spotlight;

namespace Vitrine.Tests.Spotlight;

public sealed class FormatsTests
{
    // Dimanche 13 décembre 2026, 16 h 42.
    private static readonly DateTime Maintenant = new(2026, 12, 13, 16, 42, 0);

    [Theory]
    [InlineData(0, "0 o")]
    [InlineData(900, "900 o")]
    [InlineData(12_288, "12 Ko")]
    [InlineData(49_152, "48 Ko")]
    [InlineData(3_355_443, "3,2 Mo")]
    [InlineData(39_845_888, "38 Mo")]
    [InlineData(5_368_709_120, "5 Go")]
    public void Une_taille_se_lit_en_octets_ko_mo_ou_go(long octets, string attendu) =>
        Assert.Equal(attendu, Formats.Taille(octets));

    [Theory]
    [InlineData("2026-12-13 16:41:40", "à l'instant")]
    [InlineData("2026-12-13 16:30:00", "il y a 12 min")]
    [InlineData("2026-12-13 14:40:00", "il y a 2 h")]
    [InlineData("2026-12-12 23:00:00", "hier")]
    [InlineData("2026-12-08 10:00:00", "mar.")]
    [InlineData("2026-12-05 10:00:00", "5 déc.")]
    [InlineData("2025-12-05 10:00:00", "5 déc. 2025")]
    public void Un_moment_recent_se_dit_comme_on_le_dirait(string quand, string attendu) =>
        Assert.Equal(attendu, Formats.Depuis(DateTime.Parse(quand), Maintenant));

    [Theory]
    [InlineData("2026-12-13 08:00:00", "aujourd'hui")]
    [InlineData("2026-12-12 08:00:00", "hier")]
    [InlineData("2026-12-10 08:00:00", "10 déc.")]
    [InlineData("2024-03-01 08:00:00", "1 mars 2024")]
    public void Une_date_de_modification_se_dit_au_jour_pres(string quand, string attendu) =>
        Assert.Equal(attendu, Formats.Jour(DateTime.Parse(quand), Maintenant));
}
