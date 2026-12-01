using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Data.SqlClient;
using Mousquetaire.Data;
using Mousquetaire.Models;

namespace Mousquetaire;

public partial class CommandesPage : Page
{
    private readonly int? idZone;
    private readonly int? idPreparateur;
    private ICollectionView? commandesView;
    private GridViewColumn? colonneTriee;
    private string? enteteColonneTriee;
    private ListSortDirection directionTri = ListSortDirection.Ascending;

    public CommandesPage(
        int? idZone = null,
        bool estResponsable = false,
        bool estPreparateur = false,
        int? idPreparateur = null)
    {
        InitializeComponent();
        this.idZone = idZone;
        this.idPreparateur = idPreparateur;

        if (!estResponsable)
        {
            CommandesGridView.Columns.Remove(StatutGlobalColumn);
        }

        if (!estPreparateur)
        {
            CommandesGridView.Columns.Remove(ActionColumn);
        }

        Loaded += CommandesPage_Loaded;
    }

    private async void CommandesPage_Loaded(object sender, RoutedEventArgs e)
    {
        StatusText.Text = "Chargement des commandes...";
        StatusText.Visibility = Visibility.Visible;

        try
        {
            IReadOnlyList<CommandeSuivi> commandes = await StoredProcedureExecutor.QueryListAsync(
                "dbo.ListerSuiviCommandes",
                reader =>
                {
                    int quantite = reader.GetInt32(reader.GetOrdinal("quantite"));
                    int quantitePreparee = reader.GetInt32(reader.GetOrdinal("quantitePreparee"));
                    string statutCommande = FormaterStatut(
                        reader.GetString(reader.GetOrdinal("statutCommande")));
                    string statutPreparation = FormaterStatut(
                        reader.GetString(reader.GetOrdinal("statutPreparation")));
                    double avancement = quantite == 0
                        ? 0
                        : Math.Round((double)quantitePreparee / quantite * 100);

                    return new CommandeSuivi
                    {
                        IdCommande = reader.GetInt32(reader.GetOrdinal("idCommande")),
                        Zone = reader.GetString(reader.GetOrdinal("zone")),
                        Avancement = $"{avancement:0}% ({quantitePreparee}/{quantite})",
                        AvancementPourcentage = avancement,
                        StatutZone = statutPreparation,
                        StatutGlobal = statutCommande,
                        Magasin = reader.GetString(reader.GetOrdinal("magasin"))
                    };
                },
                new SqlParameter("@statut", System.Data.SqlDbType.NVarChar, 20)
                {
                    Value = DBNull.Value
                },
                new SqlParameter("@idMagasin", System.Data.SqlDbType.Int)
                {
                    Value = DBNull.Value
                },
                new SqlParameter("@idZone", System.Data.SqlDbType.Int)
                {
                    Value = idZone.HasValue ? idZone.Value : DBNull.Value
                });

            commandesView = CollectionViewSource.GetDefaultView(commandes);
            commandesView.Filter = FiltrerCommande;
            CommandesListView.ItemsSource = commandesView;
            List<string> zones = commandes
                .Select(commande => commande.Zone)
                .Distinct()
                .OrderBy(zone => zone)
                .ToList();
            if (!idZone.HasValue)
            {
                zones.Insert(0, "Toutes les zones");
            }

            ZoneComboBox.ItemsSource = zones;
            StatutComboBox.ItemsSource = new[] { "Tous les statuts" }
                .Concat(commandes.Select(commande => commande.StatutZone).Distinct().OrderBy(statut => statut))
                .ToList();
            ZoneComboBox.SelectedIndex = 0;
            StatutComboBox.SelectedIndex = 0;
            ActualiserNombreCommandes();
        }
        catch (SqlException ex)
        {
            StatusText.Text = $"Erreur SQL {ex.Number} : {ex.Message}";
        }
    }

    private void CommandeHeader_Click(object sender, RoutedEventArgs e)
    {
        if (e.OriginalSource is not GridViewColumnHeader header
            || header.Column is not GridViewColumn colonne
            || commandesView is null)
        {
            return;
        }

        string? propriete = colonne == NumeroCommandeColumn ? nameof(CommandeSuivi.IdCommande)
            : colonne == MagasinColumn ? nameof(CommandeSuivi.Magasin)
            : colonne == ZoneColumn ? nameof(CommandeSuivi.Zone)
            : colonne == AvancementColumn ? nameof(CommandeSuivi.AvancementPourcentage)
            : colonne == StatutZoneColumn ? nameof(CommandeSuivi.StatutZone)
            : colonne == StatutGlobalColumn ? nameof(CommandeSuivi.StatutGlobal)
            : null;

        if (propriete is null)
        {
            return;
        }

        if (colonneTriee == colonne)
        {
            directionTri = directionTri == ListSortDirection.Ascending
                ? ListSortDirection.Descending
                : ListSortDirection.Ascending;
        }
        else
        {
            if (colonneTriee is not null)
            {
                colonneTriee.Header = enteteColonneTriee;
            }

            colonneTriee = colonne;
            enteteColonneTriee = colonne.Header?.ToString();
            directionTri = ListSortDirection.Ascending;
        }

        commandesView.SortDescriptions.Clear();
        commandesView.SortDescriptions.Add(new SortDescription(propriete, directionTri));
        commandesView.Refresh();
        colonne.Header = $"{enteteColonneTriee} {(directionTri == ListSortDirection.Ascending ? "↑" : "↓")}";
    }

    private void Filtre_TextChanged(object sender, TextChangedEventArgs e)
    {
        ActualiserFiltres();
    }

    private void Filtre_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        ActualiserFiltres();
    }

    private void ActualiserFiltres()
    {
        if (commandesView is null)
        {
            return;
        }

        commandesView.Refresh();
        ActualiserNombreCommandes();
    }

    private bool FiltrerCommande(object item)
    {
        if (item is not CommandeSuivi commande)
        {
            return false;
        }

        string recherche = RechercheTextBox.Text.Trim();
        bool correspondRecherche = string.IsNullOrEmpty(recherche)
            || commande.NumeroCommande.Contains(recherche, StringComparison.OrdinalIgnoreCase)
            || commande.Magasin.Contains(recherche, StringComparison.OrdinalIgnoreCase)
            || commande.Zone.Contains(recherche, StringComparison.OrdinalIgnoreCase)
            || commande.StatutZone.Contains(recherche, StringComparison.OrdinalIgnoreCase)
            || commande.StatutGlobal.Contains(recherche, StringComparison.OrdinalIgnoreCase);
        bool correspondZone = ZoneComboBox.SelectedItem is not string zone
            || zone == "Toutes les zones"
            || commande.Zone == zone;
        bool correspondStatut = StatutComboBox.SelectedItem is not string statut
            || statut == "Tous les statuts"
            || commande.StatutZone == statut;

        return correspondRecherche && correspondZone && correspondStatut;
    }

    private void ActualiserNombreCommandes()
    {
        int nombreCommandes = CommandesListView.Items.Count;
        StatusText.Text = nombreCommandes == 0
            ? "Aucune commande ne correspond aux filtres."
            : $"{nombreCommandes} commande(s) affichée(s).";
    }

    private void CommandesListView_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        Dispatcher.BeginInvoke(new Action(AjusterLargeurColonnes), DispatcherPriority.Loaded);
    }

    private void AjusterLargeurColonnes()
    {
        if (CommandesListView.View is not GridView gridView || gridView.Columns.Count < 5)
        {
            return;
        }

        ScrollViewer? scrollViewer = TrouverScrollViewer(CommandesListView);
        double largeurDisponible = scrollViewer?.ViewportWidth ?? CommandesListView.ActualWidth;
        if (largeurDisponible <= 0)
        {
            return;
        }

        double largeurFixe = 0;
        for (int index = 0; index < gridView.Columns.Count; index++)
        {
            if (index != 1 && index != 3)
            {
                largeurFixe += gridView.Columns[index].ActualWidth;
            }
        }

        double largeurFlexible = Math.Max(130, (largeurDisponible - largeurFixe) / 2);
        gridView.Columns[1].Width = largeurFlexible;
        gridView.Columns[3].Width = largeurFlexible;
    }

    private static ScrollViewer? TrouverScrollViewer(DependencyObject parent)
    {
        for (int index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
        {
            DependencyObject enfant = VisualTreeHelper.GetChild(parent, index);
            if (enfant is ScrollViewer scrollViewer)
            {
                return scrollViewer;
            }

            ScrollViewer? resultat = TrouverScrollViewer(enfant);
            if (resultat is not null)
            {
                return resultat;
            }
        }

        return null;
    }

    private void OuvrirCommande_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: int idCommande })
        {
            return;
        }

        NavigationService?.Navigate(new PreparationCommandePage(idCommande, idZone, idPreparateur));
    }

    private static string FormaterStatut(string statut)
    {
        return statut switch
        {
            "AAssigner" or "Assignee" => "À préparer",
            "EnCours" => "En cours",
            "Importee" => "Importée",
            "Terminee" => "Terminée",
            var valeur => valeur
        };
    }
}
