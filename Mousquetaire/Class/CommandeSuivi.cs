namespace Mousquetaire.Models;

public sealed class CommandeSuivi
{
    // Init nous permet de créer un objet immuable, c'est-à-dire que ses propriétés ne peuvent pas être modifiées après l'initialisation.
    public int IdCommande { get; init; }

    public string NumeroCommande => $"CMD-{IdCommande}";

    public string Zone { get; init; } = string.Empty;

    public string Avancement { get; init; } = string.Empty;

    public double AvancementPourcentage { get; init; }

    public int QuantiteDemandee { get; init; }

    public int QuantitePreparee { get; init; }

    public int NbProblemes { get; init; }

    public DateTime? DateFinPreparation { get; init; }

    public string StatutZone { get; init; } = string.Empty;

    public string StatutGlobal { get; init; } = string.Empty;

    public string Magasin { get; init; } = string.Empty;
}
