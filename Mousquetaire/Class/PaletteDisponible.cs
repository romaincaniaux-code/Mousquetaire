namespace Mousquetaire.Models;

public sealed class PaletteDisponible
{
    public int IdPalette { get; init; }

    public string NumeroPalette => $"PAL-{IdPalette:D4}";

    public string Produit { get; init; } = string.Empty;

    public int Quantite { get; init; }

    public string Emplacement { get; init; } = string.Empty;

    public int Etage { get; init; }

    public string EmplacementAvecEtage => Etage > 0
        ? $"{Emplacement} (étage {Etage})"
        : Emplacement;

    public string Etat => Quantite > 0 ? "Disponible" : "Vide";
}
