<<<<<<< HEAD
using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Data.SqlClient;
using Mousquetaire.Class;
using Mousquetaire.Data;
using Mousquetaire.Services;
=======
using Microsoft.Win32;
using Mousquetaire.Models;
using System.Windows;
>>>>>>> hotfix/ImportationCSV

namespace Mousquetaire;

public partial class FenetrePrincipale : Window
{
    private const int ResponsableRoleId = 1;
    private const int CaristeRoleId = 2;
    private const int PreparateurRoleId = 3;
    private static readonly TimeSpan IntervalleVerificationDemandes = TimeSpan.FromSeconds(10);

    private readonly Utilisateur utilisateur;
    private readonly DispatcherTimer demandesTimer;
    private readonly INotificationService notificationService;
    private HashSet<int>? activeDemandIds;
    private readonly HashSet<int> unreadDemandIds = new();
    private bool isCheckingDemandes;

    private sealed record DemandeNotification(int Id, string Statut, string Produit, string Zone, string Preparateur);

    public FenetrePrincipale(Utilisateur utilisateur)
        : this(utilisateur, null)
    {
    }

    public FenetrePrincipale(Utilisateur utilisateur, INotificationService? notificationService)
    {
        InitializeComponent();

        this.utilisateur = utilisateur;
        this.notificationService = notificationService ?? new WpfNotificationService(this);
        demandesTimer = new DispatcherTimer { Interval = IntervalleVerificationDemandes };
        demandesTimer.Tick += DemandesTimer_Tick;
        Loaded += FenetrePrincipale_Loaded;
        Closed += FenetrePrincipale_Closed;

        UserStatusText.Text = $"Connecté : {utilisateur.Prenom} {utilisateur.Nom} · {NomRole(utilisateur.IdRole)}";
        ConfigurerMenu();
        if (utilisateur.IdRole == CaristeRoleId)
        {
            ContentFrame.Navigate(new RackStoragePage());
        }
        else
        {
            AfficherTableauDeBord();
        }
    }

    private void ConfigurerMenu()
    {
        AccueilMenu.Visibility = utilisateur.IdRole == CaristeRoleId
            ? Visibility.Collapsed
            : Visibility.Visible;
        ResponsableCommandesMenu.Visibility = utilisateur.IdRole == ResponsableRoleId
            ? Visibility.Visible
            : Visibility.Collapsed;
<<<<<<< HEAD
        PreparateurCommandesMenu.Visibility = utilisateur.IdRole == PreparateurRoleId
            ? Visibility.Visible
            : Visibility.Collapsed;
        CaristeDemandesMenu.Visibility = utilisateur.IdRole == CaristeRoleId
            ? Visibility.Visible
            : Visibility.Collapsed;
=======

        ResponsableUtilisateursMenu.Visibility = utilisateur.IdRole == ResponsableRoleId
            ? Visibility.Visible
            : Visibility.Collapsed;

        PreparateurCommandesMenu.Visibility = utilisateur.IdRole == PreparateurRoleId
            ? Visibility.Visible
            : Visibility.Collapsed;

        PreparateurReapproMenu.Visibility = utilisateur.IdRole == PreparateurRoleId
            ? Visibility.Visible
            : Visibility.Collapsed;

        CaristeDemandesMenu.Visibility = utilisateur.IdRole == CaristeRoleId
            ? Visibility.Visible
            : Visibility.Collapsed;

        CaristePickingMenu.Visibility = utilisateur.IdRole == CaristeRoleId
            ? Visibility.Visible
            : Visibility.Collapsed;

>>>>>>> hotfix/ImportationCSV
        CaristeStockageMenu.Visibility = utilisateur.IdRole == CaristeRoleId
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private static string NomRole(int idRole) => idRole switch
    {
        ResponsableRoleId => "Responsable",
        CaristeRoleId => "Cariste",
        PreparateurRoleId => "Préparateur",
        _ => "Utilisateur"
    };

    private void SuiviCommandes_Click(object sender, RoutedEventArgs e)
    {
        ContentFrame.Navigate(new CommandesPage(estResponsable: true));
    }

    private void AfficherTableauDeBord()
    {
        ContentFrame.Navigate(new CommandesPage(estResponsable: true, estTableauDeBord: true));
    }

    private void MesCommandes_Click(object sender, RoutedEventArgs e)
    {
        ContentFrame.Navigate(new CommandesPage(
            utilisateur.IdZone,
            idPreparateur: utilisateur.IdUtilisateur,
            estPreparateur: true));
    }

    private void AccueilMenu_Click(object sender, RoutedEventArgs e)
    {
        if (utilisateur.IdRole == CaristeRoleId)
        {
            ContentFrame.Navigate(new RackStoragePage());
            return;
        }

        AfficherTableauDeBord();
    }

<<<<<<< HEAD
    private void StockageHauteur_Click(object sender, RoutedEventArgs e)
    {
        ContentFrame.Navigate(new RackStoragePage());
    }

    private void ListeDemandes_Click(object sender, RoutedEventArgs e)
    {
        ContentFrame.Navigate(new DemandesPage(utilisateur.IdUtilisateur, MarquerDemandeCommeLue));
    }

    private void MarquerDemandeCommeLue(int idDemande)
    {
        unreadDemandIds.Remove(idDemande);
        MettreAJourCompteurDemandes();
    }

    private async void FenetrePrincipale_Loaded(object sender, RoutedEventArgs e)
    {
        if (utilisateur.IdRole != CaristeRoleId)
        {
            return;
        }

        await ActualiserDemandesAsync();
        demandesTimer.Start();
    }

    private async void DemandesTimer_Tick(object? sender, EventArgs e)
    {
        await ActualiserDemandesAsync();
    }

    private async Task ActualiserDemandesAsync()
    {
        if (isCheckingDemandes)
        {
            return;
        }

        isCheckingDemandes = true;
        try
        {
            IReadOnlyList<DemandeNotification> demandes = await StoredProcedureExecutor.QueryListAsync(
                "dbo.ListerDemandesPalette",
                reader => new DemandeNotification(
                    reader.GetInt32(reader.GetOrdinal("idDemande")),
                    reader.GetString(reader.GetOrdinal("statut")),
                    reader.GetString(reader.GetOrdinal("produit")),
                    reader.GetString(reader.GetOrdinal("zone")),
                    reader.GetString(reader.GetOrdinal("preparateur"))));

            List<DemandeNotification> demandesActives = demandes
                .Where(demande => demande.Statut is "Demandee" or "EnCours")
                .ToList();

            HashSet<int> idsActifs = demandesActives.Select(demande => demande.Id).ToHashSet();

            if (activeDemandIds is null)
            {
                activeDemandIds = idsActifs;
                unreadDemandIds.UnionWith(idsActifs);
                MettreAJourCompteurDemandes();
                AfficherNotification(demandesActives);
            }
            else
            {
                List<DemandeNotification> nouvellesDemandes = demandesActives
                    .Where(demande => !activeDemandIds.Contains(demande.Id))
                    .ToList();
                unreadDemandIds.UnionWith(nouvellesDemandes.Select(demande => demande.Id));
                activeDemandIds = idsActifs;
                unreadDemandIds.IntersectWith(idsActifs);
                MettreAJourCompteurDemandes();
                AfficherNotification(nouvellesDemandes);
            }
        }
        catch (SqlException ex)
        {
            Debug.WriteLine($"Erreur SQL {ex.Number} lors de la vérification des demandes de palettes : {ex.Message}");
        }
        finally
        {
            isCheckingDemandes = false;
        }
    }

    private void AfficherNotification(IReadOnlyList<DemandeNotification> demandes)
    {
        if (demandes.Count == 0)
        {
            return;
        }

        string titre = demandes.Count == 1
            ? "Nouvelle demande de palette"
            : $"{demandes.Count} nouvelles demandes de palettes";
        // On crée un message en listant chaque demande avec son produit, sa zone et le préparateur qui l'a demandée séparés par des sauts de lignes (Environment.NewLine)
        string message = string.Join(
            Environment.NewLine,
            demandes.Select(demande => $"• {demande.Produit} · Zone {demande.Zone} · demandée par {demande.Preparateur}"));

        notificationService.ShowInformation(titre, message);
    }

    private void MettreAJourCompteurDemandes()
    {
        CaristeDemandesMenu.Header = unreadDemandIds.Count == 0
            ? "Demandes de palettes"
            : $"Demandes de palettes ({unreadDemandIds.Count})";
    }

    private void FenetrePrincipale_Closed(object? sender, EventArgs e)
    {
        demandesTimer.Stop();
    }
=======
    private void ImporterCommandes_Click(object sender, RoutedEventArgs e)
    {
        OpenFileDialog dialogue = new OpenFileDialog
        {
            Title = "Sélectionner un fichier CSV",
            Filter = "Fichiers CSV (*.csv)|*.csv|Tous les fichiers (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialogue.ShowDialog(this) == true)
        {
            ContentFrame.Navigate(new ImportationCommandesPage(dialogue.FileName));
        }
    }

    private void CommandesImportees_Click(object sender, RoutedEventArgs e)
    {
        ContentFrame.Navigate(new CommandesPage(estResponsable: true));
    }

    private void RepartitionCommandes_Click(object sender, RoutedEventArgs e)
        => ContentFrame.Content = null;

    private void AssignerPreparateurs_Click(object sender, RoutedEventArgs e)
        => ContentFrame.Content = null;

    private void ComptesUtilisateurs_Click(object sender, RoutedEventArgs e)
        => ContentFrame.Content = null;

    private void RolesEtZones_Click(object sender, RoutedEventArgs e)
        => ContentFrame.Content = null;

    private void DemanderPalette_Click(object sender, RoutedEventArgs e)
        => ContentFrame.Content = null;

    private void PalettesDisponibles_Click(object sender, RoutedEventArgs e)
        => ContentFrame.Content = null;

    private void ListeDemandes_Click(object sender, RoutedEventArgs e)
        => ContentFrame.Content = null;

    private void DetailsDemande_Click(object sender, RoutedEventArgs e)
        => ContentFrame.Content = null;

    private void ConfirmerDeplacement_Click(object sender, RoutedEventArgs e)
        => ContentFrame.Content = null;

    private void EtatRacks_Click(object sender, RoutedEventArgs e)
        => ContentFrame.Content = null;
>>>>>>> hotfix/ImportationCSV

    private void LogoutMenu_Click(object sender, RoutedEventArgs e)
    {
        LoginPage loginWindow = new LoginPage();
        loginWindow.Show();
        Close();
    }
}