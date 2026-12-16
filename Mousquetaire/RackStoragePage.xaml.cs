using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Microsoft.Data.SqlClient;
using Mousquetaire.Class;
using Mousquetaire.Data;

namespace Mousquetaire;

public partial class RackStoragePage : Page, INotifyPropertyChanged
{
    private const string SearchPlaceholder = "Rechercher un produit...";

    // Emplacements chargés pour l'allée sélectionnée et emplacement actuellement sélectionné.
    private List<RackSlot> allSlots = new();
    private RackSlot? selectedSlot;
    private string statusMessage = "Chargement des emplacements...";
    private bool isLoading;
    private bool isInitialized;

    public RackStoragePage()
    {
        InitializeComponent();
        DataContext = this;
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    // Données liées à l'interface : lignes affichées, en-têtes et sélection courante.
    public ObservableCollection<RackRow> VisibleRows { get; } = new();

    public IReadOnlyList<string> ColumnHeaders { get; } = Enumerable.Range(1, 10)
        .Select(number => $"N° {number:D2}")
        .ToList();

    public RackSlot? SelectedSlot
    {
        get => selectedSlot;
        private set
        {
            selectedSlot = value;
            OnPropertyChanged(nameof(SelectedSlot));
        }
    }

    public string StatusMessage
    {
        get => statusMessage;
        private set
        {
            statusMessage = value;
            OnPropertyChanged(nameof(StatusMessage));
        }
    }

    // Met à jour la sélection visuelle de l'emplacement dans le rack.
    private void SelectSlot(RackSlot? slot)
    {
        if (SelectedSlot is not null)
        {
            SelectedSlot.IsSelected = false;
        }

        SelectedSlot = slot;
        if (slot is not null)
        {
            slot.IsSelected = true;
        }
    }

    // Charge les zones une seule fois lorsque la page est affichée.
    private async void RackStoragePage_Loaded(object sender, RoutedEventArgs e)
    {
        if (isInitialized)
        {
            return;
        }

        isInitialized = true;
        await LoadZonesAsync();
    }

    // Récupère les zones disponibles, puis sélectionne une zone initiale et charge ses allées.
    private async Task LoadZonesAsync()
    {
        isLoading = true;
        StatusMessage = "Chargement des zones...";
        try
        {
            IReadOnlyList<RackZone> zones = await StoredProcedureExecutor.QueryListAsync(
                "dbo.ListerZonesRack",
                reader => new RackZone(
                    reader.GetInt32(reader.GetOrdinal("idZone")),
                    reader.GetString(reader.GetOrdinal("libelle"))));

            if (zones.Count == 0)
            {
                StatusMessage = "Aucune zone avec des emplacements n’a été trouvée.";
                return;
            }

            ZoneComboBox.ItemsSource = zones;
            ZoneComboBox.SelectedItem = zones.FirstOrDefault(zone => zone.Label == "Sec") ?? zones[0];
            await LoadAislesAsync();
        }
        catch (SqlException ex)
        {
            StatusTextForError($"Erreur SQL {ex.Number} lors du chargement des zones : {ex.Message}");
        }
        finally
        {
            isLoading = false;
        }
    }

    // Recharge les allées lorsque l'utilisateur change de zone.
    private async void Zone_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (isLoading || !IsLoaded || ZoneComboBox.SelectedItem is not RackZone)
        {
            return;
        }

        await LoadAislesAsync();
    }

    // Charge les allées de la zone sélectionnée, puis affiche le rack de l'allée choisie.
    private async Task LoadAislesAsync()
    {
        if (ZoneComboBox.SelectedItem is not RackZone zone)
        {
            return;
        }

        isLoading = true;
        StatusMessage = $"Chargement des allées de la zone {zone.Label}...";
        try
        {
            IReadOnlyList<AisleOption> alleys = await StoredProcedureExecutor.QueryListAsync(
                "dbo.ListerAlleesRack",
                reader =>
                {
                    int number = reader.GetInt32(reader.GetOrdinal("allee"));
                    return new AisleOption(number, $"{number:D2} · côté {(number % 2 == 0 ? "droit" : "gauche")}");
                },
                new SqlParameter("@idZone", System.Data.SqlDbType.Int) { Value = zone.Id });

            AisleComboBox.ItemsSource = alleys;
            AisleComboBox.SelectedItem = alleys.FirstOrDefault(allee => allee.Number == 4) ?? alleys.FirstOrDefault();
            await LoadRackAsync();
        }
        catch (SqlException ex)
        {
            StatusTextForError($"Erreur SQL {ex.Number} lors du chargement des allées : {ex.Message}");
        }
        finally
        {
            isLoading = false;
        }
    }

    private async void Aisle_Changed(object sender, SelectionChangedEventArgs e)
    {
        if (isLoading || !IsLoaded)
        {
            return;
        }

        await LoadRackAsync();
    }

    // Réinitialise l'affichage du rack et la synthèse lorsqu'une erreur empêche le chargement.
    private void StatusTextForError(string message)
    {
        StatusMessage = message;
        RackTitleText.Text = "État des racks indisponible";
        VisibleRows.Clear();
        allSlots.Clear();
        SelectSlot(null);
        UpdateSummary(0);
    }

    // Sélectionne l'emplacement correspondant à la cellule cliquée.
    private void RackCell_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button { DataContext: RackSlot slot })
        {
            SelectSlot(slot);
            StatusMessage = $"Emplacement sélectionné : {slot.Code}.";
        }
    }

    // Réapplique le filtre dès que le texte de recherche change.
    private void ProductSearch_TextChanged(object sender, TextChangedEventArgs e)
    {
        if (IsLoaded)
        {
            ApplyFilters();
        }
    }

    // Retire le texte indicatif lorsque le champ de recherche reçoit le focus.
    private void ProductSearch_GotFocus(object sender, RoutedEventArgs e)
    {
        if (ProductSearchTextBox.Text == SearchPlaceholder)
        {
            ProductSearchTextBox.Text = string.Empty;
            ProductSearchTextBox.Foreground = new SolidColorBrush(Color.FromRgb(37, 52, 59));
        }
    }

    // Rétablit le texte indicatif si le champ est laissé vide.
    private void ProductSearch_LostFocus(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(ProductSearchTextBox.Text))
        {
            ProductSearchTextBox.Text = SearchPlaceholder;
            ProductSearchTextBox.Foreground = new SolidColorBrush(Color.FromRgb(154, 164, 165));
        }
    }

    // Charge depuis la base les emplacements correspondant à la zone et à l'allée choisies.
    private async Task LoadRackAsync()
    {
        if (ZoneComboBox.SelectedItem is not RackZone zone || AisleComboBox.SelectedItem is not AisleOption aisle)
        {
            allSlots.Clear();
            VisibleRows.Clear();
            SelectSlot(null);
            UpdateSummary(0);
            return;
        }

        isLoading = true;
        StatusMessage = $"Chargement des emplacements de l’allée {aisle.Number:D2}...";
        string? selectedCode = SelectedSlot?.Code;
        try
        {
            IReadOnlyList<RackSlot> slots = await StoredProcedureExecutor.QueryListAsync(
                "dbo.ListerEmplacementsRack",
                reader => new RackSlot
                {
                    IdEmplacement = reader.IsDBNull(reader.GetOrdinal("idEmplacement"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("idEmplacement")),
                    Code = reader.GetString(reader.GetOrdinal("code")),
                    Aisle = reader.GetInt32(reader.GetOrdinal("allee")),
                    LevelNumber = reader.GetInt32(reader.GetOrdinal("etage")),
                    Position = reader.GetInt32(reader.GetOrdinal("numero")),
                    Zone = zone.Label,
                    IdProduit = reader.IsDBNull(reader.GetOrdinal("idProduit"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("idProduit")),
                    Product = reader.IsDBNull(reader.GetOrdinal("produit"))
                        ? null
                        : reader.GetString(reader.GetOrdinal("produit")),
                    IdPalette = reader.IsDBNull(reader.GetOrdinal("idPalette"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("idPalette")),
                    Quantity = reader.IsDBNull(reader.GetOrdinal("quantite"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("quantite")),
                    MaxQuantity = reader.IsDBNull(reader.GetOrdinal("quantiteMaxPicking"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("quantiteMaxPicking")),
                    IdDemande = reader.IsDBNull(reader.GetOrdinal("idDemande"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("idDemande"))
                },
                new SqlParameter("@idZone", System.Data.SqlDbType.Int) { Value = zone.Id },
                new SqlParameter("@allee", System.Data.SqlDbType.Int) { Value = aisle.Number });

            allSlots = slots.ToList();
            ApplyFilters(selectedCode);
            StatusMessage = $"{slots.Count} emplacements chargés depuis la base pour l’allée {aisle.Number:D2}.";
        }
        catch (SqlException ex)
        {
            StatusTextForError($"Erreur SQL {ex.Number} lors du chargement des racks : {ex.Message}");
        }
        finally
        {
            isLoading = false;
        }
    }

    // Filtre les emplacements par produit, reconstruit les rangées et conserve si possible la sélection.
    private void ApplyFilters(string? preferredCode = null)
    {
        if (AisleComboBox.SelectedItem is not AisleOption aisle)
        {
            VisibleRows.Clear();
            SelectSlot(null);
            UpdateSummary(0);
            return;
        }

        string search = ProductSearchTextBox.Text == SearchPlaceholder
            ? string.Empty
            : ProductSearchTextBox.Text.Trim();
        foreach (RackSlot slot in allSlots)
        {
            slot.Visibility = search.Length == 0 || (slot.Product?.Contains(search, StringComparison.CurrentCultureIgnoreCase) ?? false)
                ? Visibility.Visible
                : Visibility.Hidden;
        }

        RackTitleText.Text = $"Allée {aisle.Number:D2} · état des racks";
        VisibleRows.Clear();
        foreach (IGrouping<int, RackSlot> row in allSlots.GroupBy(slot => slot.LevelNumber).OrderByDescending(group => group.Key))
        {
            VisibleRows.Add(new RackRow($"E{row.Key:D2}", row.OrderBy(slot => slot.Position).ToList()));
        }

        RackSlot? selection = preferredCode is null
            ? null
            : allSlots.FirstOrDefault(slot => slot.Code == preferredCode && slot.Visibility == Visibility.Visible);
        selection ??= allSlots.FirstOrDefault(slot => slot.Visibility == Visibility.Visible);
        SelectSlot(selection);
        UpdateSummary(aisle.Number);

        if (selection is null)
        {
            StatusMessage = search.Length > 0
                ? $"Aucun emplacement ne correspond à « {search} »."
                : $"Aucun emplacement trouvé pour l’allée {aisle.Number:D2}.";
        }
    }

    // Met à jour les compteurs d'occupation de l'allée affichée.
    private void UpdateSummary(int aisle)
    {
        int occupied = allSlots.Count(slot => slot.State == "Occupied");
        int reserved = allSlots.Count(slot => slot.State == "Reserved");
        int empty = allSlots.Count(slot => slot.State == "Empty");
        int total = allSlots.Count;
        int free = 0;
        SummaryTitleText.Text = $"Synthèse de l’allée {aisle:D2}";
        OccupancyProgressBar.Value = total == 0 ? 0 : (occupied + reserved) * 100.0 / total;
        SummaryText.Text = $"{occupied} / {total} emplacements occupés · {reserved} réservés · {free} libres · {empty} vides";
    }

    private void FermerButton_Click(object sender, RoutedEventArgs e)
    {
        if (NavigationService?.CanGoBack == true)
        {
            NavigationService.GoBack();
        }
    }

    private void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
