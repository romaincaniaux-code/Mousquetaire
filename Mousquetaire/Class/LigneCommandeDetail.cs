namespace Mousquetaire.Models;

public sealed class LigneCommandeDetail
{
    public int IdProduit { get; init; }

    public string Produit { get; init; } = string.Empty;

    public string Magasin { get; init; } = string.Empty;

    public string Zone { get; init; } = string.Empty;

    public int Quantite { get; init; }

    public int QuantitePreparee { get; init; }

    public int QuantitePicking { get; init; }

    public string Emplacement { get; init; } = string.Empty;

    public string StatutPreparation { get; init; } = string.Empty;

    public bool EstPrelevee => Quantite > 0 && QuantitePreparee >= Quantite;

    public bool PeutEtrePrelevee
    {
        get
        {
            int quantiteRestante = Quantite - QuantitePreparee;
            return !EstPrelevee && QuantitePicking >= quantiteRestante;
        }
    }

    public string Etat => EstPrelevee
        ? "Prélevé"
        : PeutEtrePrelevee ? "Disponible en picking" : "Stock insuffisant";
}
