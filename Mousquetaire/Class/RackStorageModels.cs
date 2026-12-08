using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;

namespace Mousquetaire.Class;

public sealed record RackZone(int Id, string Label);

public sealed record AisleOption(int Number, string Label);

public sealed class RackRow(string level, IReadOnlyList<RackSlot> cells)
{
    public string Level { get; } = level;

    public IReadOnlyList<RackSlot> Cells { get; } = cells;
}

public sealed class RackSlot : INotifyPropertyChanged
{
    private bool isSelected;
    private Visibility visibility = Visibility.Visible;

    public event PropertyChangedEventHandler? PropertyChanged;

    public int? IdEmplacement { get; init; }

    public string Code { get; init; } = string.Empty;

    public int Aisle { get; init; }

    public int LevelNumber { get; init; }

    public string Level => $"E{LevelNumber:D2}";

    public int Position { get; init; }

    public string Zone { get; init; } = string.Empty;

    public int? IdProduit { get; init; }

    public string? Product { get; init; }

    public int? IdPalette { get; init; }

    public int? Quantity { get; init; }

    public int? MaxQuantity { get; init; }

    public int? IdDemande { get; init; }

    public string State => IdDemande.HasValue
        ? "Reserved"
        : IdPalette.HasValue && Quantity.GetValueOrDefault() > 0
            ? "Occupied"
            : "Empty";

    public string ProductDisplay => Product ?? "";

    public string QuantityDisplay => State == "Empty" ? "Vide" : Quantity?.ToString() ?? "0";

    public string StatusLabel => State switch
    {
        "Reserved" => "Réservé",
        "Empty" => "Vide / rupture",
        _ => "Occupé"
    };

    public string QuantityDetails => State == "Empty"
        ? "0 colis"
        : $"{Quantity.GetValueOrDefault()} colis";

    public string PalletDisplay => IdPalette.HasValue ? $"PAL-{IdPalette.Value:D4}" : "—";

    public string AisleDisplay => $"{Aisle:D2} · côté {(Aisle % 2 == 0 ? "droit (paire)" : "gauche (impaire)")}";

    public bool IsSelected
    {
        get => isSelected;
        set
        {
            if (isSelected == value)
            {
                return;
            }

            isSelected = value;
            OnPropertyChanged();
        }
    }

    public Visibility Visibility
    {
        get => visibility;
        set
        {
            if (visibility == value)
            {
                return;
            }

            visibility = value;
            OnPropertyChanged();
        }
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
