using Microsoft.Data.SqlClient;
using Mousquetaire.Class;
using Mousquetaire.Data;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using System.Windows.Threading;

namespace Mousquetaire;

public partial class CommandesPage : Page
{
    // Paramètres facultatifs pour la page
    private readonly int? idZone;
    private readonly int? idPreparateur;
    private readonly bool estTableauDeBord;
    private ICollectionView? commandesView;
    private GridViewColumn? colonneTriee;
    private string? enteteColonneTriee;
    private ListSortDirection directionTri = ListSortDirection.Ascending;

    public CommandesPage(
        // Paramètres facultatifs pour la page
        int? idZone = null,
        bool estResponsable = false,
        bool estPreparateur = false,
        int? idPreparateur = null,
        bool estTableauDeBord = false)
    {
        InitializeComponent();
        this.idZone = idZone;
        this.idPreparateur = idPreparateur;
        this.estTableauDeBord = estTableauDeBord;

        // Création du titre de la page en fonction de la commande avec ternaires
        // Tableau de bord Globale avec toutes les zones / Préparateur avec sa zone / Responsable avec toutes les zones
        PageTitleText.Text = estTableauDeBord
            ? "Accueil"
            : estPreparateur
                ? "Mes commandes"
                : estResponsable
                    ? "Suivi des commandes"
                    : "Commandes";

        PageDescriptionText.Text = estTableauDeBord
            ? "Vue globale en lecture seule des commandes et de leur avancement, toutes zones confondues."
            : estPreparateur
                ? "Commandes affectées à votre zone de préparation."
                : "Suivi des commandes, de leur zone de préparation et de leur avancement.";

        // Masquer les colonnes de la listView en fonction du rôle de l'utilisateur
        if (!estResponsable && !estTableauDeBord)
        {
            CommandesGridView.Columns.Remove(StatutGlobalColumn);
        }

        if (!estPreparateur || estTableauDeBord)
        {
            CommandesGridView.Columns.Remove(ActionColumn);
        }

        if (estPreparateur && !estTableauDeBord)
        {
            StatsCardsPanel.Visibility = Visibility.Collapsed;
            ZonesPanel.Visibility = Visibility.Collapsed;
        }
        Loaded += CommandesPage_Loaded;
    }

    private async void CommandesPage_Loaded(object sender, RoutedEventArgs e)
    {
        StatusText.Text = "Chargement des commandes...";
        StatusText.Visibility = Visibility.Visible;

        // Récupération des commandes depuis la base de données via la procédure stockée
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
                    // Calcul de l'avancement en pourcentage avec gestion du cas où la quantité est nulle
                    double avancement = quantite == 0
                        ? 0
                        : Math.Round((double)quantitePreparee / quantite * 100);

                    // Création d'un objet CommandeSuivi avec les données récupérées
                    return new CommandeSuivi
                    {
                        IdCommande = reader.GetInt32(reader.GetOrdinal("idCommande")),
                        Zone = reader.GetString(reader.GetOrdinal("zone")),
                        Avancement = $"{avancement:0}% ({quantitePreparee}/{quantite})",
                        AvancementPourcentage = avancement,
                        QuantiteDemandee = quantite,
                        QuantitePreparee = quantitePreparee,
                        NbProblemes = reader.GetInt32(reader.GetOrdinal("nbProblemes")),
                        DateFinPreparation = reader.IsDBNull(reader.GetOrdinal("dateFin"))
                            ? null
                            : reader.GetDateTime(reader.GetOrdinal("dateFin")),
                        StatutZone = statutPreparation,
                        StatutGlobal = statutCommande,
                        Magasin = reader.GetString(reader.GetOrdinal("magasin"))
                    };
                },
                new SqlParameter("@idZone", System.Data.SqlDbType.Int)
                {
                    Value = idZone.HasValue ? idZone.Value : DBNull.Value
                });

            commandesView = CollectionViewSource.GetDefaultView(commandes);
            if (!estTableauDeBord)
            {
                commandesView.Filter = FiltrerCommande;
            }
            // Définition de la source de données pour la ListView des commandes
            CommandesListView.ItemsSource = commandesView;
            // Récupération des zones distinctes pour le ComboBox de filtrage sans faire de nouvelle requête à la base de données
            List<string> zones = commandes
                .Select(commande => commande.Zone)
                .Distinct()
                // Tri des zones par ordre alphabétique
                .OrderBy(zone => zone)
                .ToList();

            if (!idZone.HasValue)
            {
                zones.Insert(0, "Toutes les zones");
            }
            ZoneComboBox.ItemsSource = zones;
            StatutComboBox.ItemsSource = new[] { "Tous les statuts" }
                .Concat(commandes.Select(commande => commande.StatutZone)
                .Distinct()
                // Tri des statuts par ordre alphabétique
                .OrderBy(statut => statut))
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

    // Système de trie
    private void CommandeHeader_Click(object sender, RoutedEventArgs e)
    {
        // Vérif que l'on est dans le suivi des commandes et que l'on a bien cliqué sur un header de colonne
        if (estTableauDeBord
            || commandesView is null
            || e.OriginalSource is not GridViewColumnHeader { Column: GridViewColumn colonne })
        {
            return;
        }
        // Détermination de la propriété à trier en fonction de la colonne cliquée
        string? propriete = colonne == NumeroCommandeColumn ? nameof(CommandeSuivi.IdCommande)
            : colonne == MagasinColumn ? nameof(CommandeSuivi.Magasin)
            : colonne == ZoneColumn ? nameof(CommandeSuivi.Zone)
            : colonne == AvancementColumn ? nameof(CommandeSuivi.AvancementPourcentage)
            : colonne == StatutZoneColumn ? nameof(CommandeSuivi.StatutZone)
            : colonne == StatutGlobalColumn ? nameof(CommandeSuivi.StatutGlobal)
            : null;

        // Si la colonne cliquée n'est pas une colonne triable, on quitte la méthode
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
        // Rafraîchissement de la vue pour appliquer les filtres
        commandesView.Refresh();
        ActualiserNombreCommandes();
    }

    private bool FiltrerCommande(object item)
    {
        if (item is not CommandeSuivi commande)
        {
            return false;
        }
        // Récupération du texte de recherche et suppression des espaces avec Trim()
        string recherche = RechercheTextBox.Text.Trim();
        //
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
        // Récupération des commandes actuellement affichées dans la ListView
        List<CommandeSuivi> commandesAffichees = CommandesListView.Items
            .Cast<CommandeSuivi>()
            .ToList();

        // Mise à jour du texte de statut en fonction du nombre de commandes affichées
        StatusText.Text = commandesAffichees.Count == 0
            ? "Aucune commande ne correspond aux filtres."
            : $"{commandesAffichees.Count} préparation(s) affichée(s).";

        // Mise à jour des statistiques en fonction des commandes affichées
        CommandesEnCoursText.Text = commandesAffichees
            // Filtrage des commandes dont le statut global est "En cours"
            .Where(commande => commande.StatutGlobal == "En cours")
            // Sélection des identifiants de commande pour éviter les doublons avec distinct()
            .Select(commande => commande.IdCommande)
            .Distinct()
            .Count()
            .ToString();

        // Filtrage des commandes dont le statut global est "Terminée" et dont la date de fin de préparation est aujourd'hui
        TermineesAujourdhuiText.Text = commandesAffichees
            .Where(commande => commande.StatutZone == "Terminée" && commande.DateFinPreparation?.Date == DateTime.Today)
            .Select(commande => (commande.IdCommande, commande.Zone))
            .Distinct()
            .Count()
            .ToString();

        // Calcul du nombre total de problèmes dans les commandes affichées
        ProblemesText.Text = commandesAffichees.Sum(commande => commande.NbProblemes).ToString();
        UnitesRestantesText.Text = commandesAffichees
            .Sum(commande => Math.Max(0, commande.QuantiteDemandee - commande.QuantitePreparee))
            .ToString("N0");

        // Mise à jour de l'ItemsSource de l'ItemsControl pour afficher le résumé par zone
        ZonesItemsControl.ItemsSource = commandesAffichees
            .GroupBy(commande => commande.Zone)
            .OrderBy(groupe => groupe.Key)
            .Select(groupe =>
            {
                int total = groupe.Sum(commande => commande.QuantiteDemandee);
                int preparee = groupe.Sum(commande => commande.QuantitePreparee);
                double avancement = total == 0 ? 0 : Math.Round((double)preparee / total * 100);

                // Création d'un objet ZonePreparationResume pour chaque groupe de commandes par zone
                return new ZonePreparationResume
                {
                    Zone = groupe.Key,
                    AvancementPourcentage = avancement,
                    AvancementTexte = $"{avancement:0}%",
                    ResumeQuantites = $"{preparee:0} / {total:N0} unités préparées · {groupe.Count()} préparation(s)"
                };
            })
            .ToList();
    }

    private void OuvrirCommande_Click(object sender, RoutedEventArgs e)
    {
        // Vérification que le sender est un Button et que son Tag contient un int représentant l'id de la commande
        if (sender is not Button { Tag: int idCommande })
        {
            return;
        }

        // Navigation vers la page de préparation de la commande avec les paramètres nécessaires
        NavigationService?.Navigate(new PreparationCommandePage(idCommande, idZone, idPreparateur));
    }

    private static string FormaterStatut(string statut)
    {
        // Conversion des statuts de la base de données en statuts plus lisibles pour l'utilisateur
        return statut switch
        {
            "AAssigner" or "Assignee" => "À préparer",
            "EnCours" => "En cours",
            "Importee" => "Importée",
            "Terminee" => "Terminée",
            // Cas par défaut pour faire fonctionner le switch
            _ => statut
        };
    }
}

public class ZonePreparationResume
{
    public string Zone { get; init; } = string.Empty;

    public double AvancementPourcentage { get; init; }

    public string AvancementTexte { get; init; } = string.Empty;

    public string ResumeQuantites { get; init; } = string.Empty;
}