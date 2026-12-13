using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using Microsoft.Data.SqlClient;
using Microsoft.Win32;
using Mousquetaire.Class;
using Mousquetaire.Data;
using Mousquetaire.Services;

namespace Mousquetaire;

public partial class FenetrePrincipale : Window
{
    // Constantes pour les rôles d'utilisateur
    private const int ResponsableRoleId = 1;
    private const int CaristeRoleId = 2;
    private const int PreparateurRoleId = 3;

    // Intervalle de temps pour vérifier les nouvelles demandes de palettes (en secondes) pour les notifications de cariste
    private static readonly TimeSpan IntervalleVerificationDemandes = TimeSpan.FromSeconds(10);


    private readonly Utilisateur utilisateur;
    private readonly DispatcherTimer demandesTimer;
    private readonly INotificationService notificationService;
    private HashSet<int>? activeDemandIds;
    private readonly HashSet<int> unreadDemandIds = new();
    private bool isCheckingDemandes;

    private record DemandeNotification(int Id, string Statut, string Produit, string Zone, string Preparateur);

    public FenetrePrincipale(Utilisateur utilisateur)
        : this(utilisateur, null)
    {
    }
 
    public FenetrePrincipale(Utilisateur utilisateur, INotificationService? notificationService)
    {
        InitializeComponent();
        // On initialise les champs de la classe avec les paramètres fournis et on configure le timer pour vérifier les demandes de palettes
        this.utilisateur = utilisateur;
        this.notificationService = notificationService ?? new WpfNotificationService(this);
        demandesTimer = new DispatcherTimer { Interval = IntervalleVerificationDemandes };
        demandesTimer.Tick += DemandesTimer_Tick;
        Loaded += FenetrePrincipale_Loaded;
        Closed += FenetrePrincipale_Closed;

        // Mise à jour du texte de statut de l'utilisateur avec son prénom, nom et rôle
        UserStatusText.Text = $"Connecté : {utilisateur.Prenom} {utilisateur.Nom} | {NomRole(utilisateur.IdRole)}";
        ConfigurerMenu();

        // Navigation vers la page appropriée en fonction du rôle de l'utilisateur
        if (utilisateur.IdRole == CaristeRoleId)
        {
            ContentFrame.Navigate(new RackStoragePage());
        }
        else
        {
            AfficherTableauDeBord();
        }
    }

    // Configure la visibilité des éléments du menu en fonction du rôle de l'utilisateur
    private void ConfigurerMenu()
    {
        AccueilMenu.Visibility = utilisateur.IdRole == CaristeRoleId
            ? Visibility.Collapsed
            : Visibility.Visible;
        ResponsableCommandesMenu.Visibility = utilisateur.IdRole == ResponsableRoleId
            ? Visibility.Visible
            : Visibility.Collapsed;
        ResponsableUtilisateursMenu.Visibility = utilisateur.IdRole == ResponsableRoleId
            ? Visibility.Visible
            : Visibility.Collapsed;
        PreparateurCommandesMenu.Visibility = utilisateur.IdRole == PreparateurRoleId
            ? Visibility.Visible
            : Visibility.Collapsed;
        CaristeDemandesMenu.Visibility = utilisateur.IdRole == CaristeRoleId
            ? Visibility.Visible
            : Visibility.Collapsed;
        CaristeStockageMenu.Visibility = utilisateur.IdRole == CaristeRoleId
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    // Retourne le nom du rôle en fonction de l'identifiant du rôle
    private static string NomRole(int idRole) => idRole switch
    {
        ResponsableRoleId => "Responsable",
        CaristeRoleId => "Cariste",
        PreparateurRoleId => "Préparateur",
        // Cas par défaut pour le switch
        _ => "Utilisateur"
    };

    private void SuiviCommandes_Click(object sender, RoutedEventArgs e)
    {
        // Navigation vers la page de suivi des commandes pour les responsables
        ContentFrame.Navigate(new CommandesPage(estResponsable: true));
    }

    private void AfficherTableauDeBord()
    {
        // Navigation vers la page de tableau de bord pour les responsables
        ContentFrame.Navigate(new CommandesPage(estResponsable: true, estTableauDeBord: true));
    }

    private void MesCommandes_Click(object sender, RoutedEventArgs e)
    {
        // Navigation vers la page des commandes pour le préparateur connecté
        ContentFrame.Navigate(new CommandesPage(utilisateur.IdZone, idPreparateur: utilisateur.IdUtilisateur, estPreparateur: true));
    }

    private void AccueilMenu_Click(object sender, RoutedEventArgs e)
    {
        // Navigation vers la page des Racks de stockage si l'utilisateur est un cariste, sinon vers le tableau de bord
        if (utilisateur.IdRole == CaristeRoleId)
        {
            ContentFrame.Navigate(new RackStoragePage());
            return;
        }

        AfficherTableauDeBord();
    }

    private void StockageHauteur_Click(object sender, RoutedEventArgs e)
    {
        // Navigation vers la page des Racks de stockage
        ContentFrame.Navigate(new RackStoragePage());
    }

    private void ListeDemandes_Click(object sender, RoutedEventArgs e)
    {
        // Navigation vers la page des demandes de palettes pour le cariste connecté
        ContentFrame.Navigate(new DemandesPage(utilisateur.IdUtilisateur, MarquerDemandeCommeLue));
    }

    private void MarquerDemandeCommeLue(int idDemande)
    {
        // Suppression de l'identifiant de la demande de la liste des demandes non lues et mise à jour du compteur
        unreadDemandIds.Remove(idDemande);
        MettreAJourCompteurDemandes();
    }

    private async void FenetrePrincipale_Loaded(object sender, RoutedEventArgs e)
    {
        // Vérification du rôle de l'utilisateur pour déterminer s'il est un cariste
        if (utilisateur.IdRole != CaristeRoleId)
        {
            return;
        }
        // Démarrage de la vérification des demandes de palettes pour les caristes
        await ActualiserDemandesAsync();
        demandesTimer.Start();
    }

    private async void DemandesTimer_Tick(object? sender, EventArgs e)
    {
        // Vérification périodique des demandes de palettes pour les caristes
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
        // Arrêt du timer de vérification des demandes de palettes lorsque la fenêtre principale est fermée
        demandesTimer.Stop();
    }

    private void ImporterCommandes_Click(object sender, RoutedEventArgs e)
    {
        // Ouverture d'une boîte de dialogue pour sélectionner un fichier CSV à importer
        OpenFileDialog dialogue = new OpenFileDialog
        {
            Title = "Sélectionner un fichier CSV",
            Filter = "Fichiers CSV (*.csv)|*.csv|Tous les fichiers (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialogue.ShowDialog(this) == true)
        {
            // Navigation vers la page d'importation des commandes avec le chemin du fichier sélectionné
            ContentFrame.Navigate(new ImportationCommandesPage(dialogue.FileName));
        }
    }

    private void GestionUtilisateurs_Click(object sender, RoutedEventArgs e)
    {
        // Navigation vers la page de gestion des utilisateurs si l'utilisateur connecté est un responsable
        if (utilisateur.IdRole == ResponsableRoleId)
        {
            ContentFrame.Navigate(new GestionUtilisateursPage(utilisateur));
        }
    }

    private void LogoutMenu_Click(object sender, RoutedEventArgs e)
    {
        // Déconnexion de l'utilisateur en ouvrant la page de connexion et en fermant la fenêtre principale
        LoginPage loginWindow = new LoginPage();
        loginWindow.Show();
        Close();
    }
}