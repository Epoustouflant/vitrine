using Vitrine.Coeur;

namespace Vitrine.Tests;

public class RaccourciTests
{
    [Theory]
    [InlineData("Ctrl+Alt+V", Modificateurs.Ctrl | Modificateurs.Alt, 0x56u)]
    [InlineData("Alt+Espace", Modificateurs.Alt, 0x20u)]
    [InlineData("alt + space", Modificateurs.Alt, 0x20u)]
    [InlineData("Win+Maj+F12", Modificateurs.Win | Modificateurs.Maj, 0x7Bu)]
    [InlineData("Ctrl+Shift+1", Modificateurs.Ctrl | Modificateurs.Maj, 0x31u)]
    public void Lit_un_raccourci_ecrit_comme_on_le_lit(string texte, Modificateurs modificateurs, uint touche) =>
        Assert.Equal(new Raccourci(modificateurs, touche), Raccourci.Lire(texte));

    [Theory]
    [InlineData("V")]
    [InlineData("Hyper+V")]
    [InlineData("Ctrl+Truc")]
    [InlineData("Ctrl+F25")]
    public void Refuse_un_raccourci_illisible(string texte) =>
        Assert.Throws<FormatException>(() => Raccourci.Lire(texte));

    [Theory]
    [InlineData("Ctrl+Alt+V")]
    [InlineData("Alt+Espace")]
    [InlineData("Ctrl+Maj+F5")]
    public void S_ecrit_comme_il_se_lit(string texte) =>
        Assert.Equal(texte, Raccourci.Lire(texte).ToString());
}
