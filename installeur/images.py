"""Tire les images de l'installeur du logo de Vitrine (logo/logo.png, 512 px).

    python3 installeur/images.py        (Pillow requis)

Produit, pour chaque échelle d'écran (100 à 250 %), qu'Inno Setup choisit au plus proche :
    installeur/assistant-petit-*.bmp    coin de l'assistant d'installation (55 px à 100 %)
    installeur/assistant-grand-*.bmp    bandeau de la dernière page (164 x 314 px à 100 %)
"""

from pathlib import Path

from PIL import Image

RACINE = Path(__file__).resolve().parent.parent
BLANC = (255, 255, 255)
SOMBRE = (30, 36, 48)  # #1E2430, le gris-bleu sombre du logo


def sur_fond(logo: Image.Image, largeur: int, hauteur: int, fond, cote: int) -> Image.Image:
    """Logo de `cote` px centré sur un fond plein (les BMP d'Inno Setup n'ont pas de transparence)."""
    toile = Image.new("RGBA", (largeur, hauteur), fond + (255,))
    toile.alpha_composite(logo.resize((cote, cote), Image.LANCZOS), ((largeur - cote) // 2, (hauteur - cote) // 2))
    return toile.convert("RGB")


def main() -> None:
    logo = Image.open(RACINE / "logo/logo.png").convert("RGBA")
    for echelle in (100, 150, 200, 250):
        k = echelle / 100
        cote = round(55 * k)
        sur_fond(logo, cote, cote, BLANC, cote).save(RACINE / f"installeur/assistant-petit-{echelle}.bmp")
        sur_fond(logo, round(164 * k), round(314 * k), SOMBRE, round(120 * k)).save(
            RACINE / f"installeur/assistant-grand-{echelle}.bmp")


if __name__ == "__main__":
    main()
