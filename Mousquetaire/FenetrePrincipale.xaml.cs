using System.Windows;
using System.Windows.Threading;
using Microsoft.Data.SqlClient;
using Mousquetaire.Class;
using Mousquetaire.Data;

namespace Mousquetaire;

public partial class FenetrePrincipale : Window
{
    private const int ResponsableRoleId = 1;
    private const int CaristeRoleId = 2;
    private const int PreparateurRoleId = 3;
    private static readonly TimeSpan IntervalleVerificationDemandes = TimeSpan.FromSeconds(10);

    private readonly Utilisateur utilisateur;
    private readonly DispatcherTimer demandesTimer;
    private HashSet<int>? activeDemandIds;
    private readonly HashSet<int> unreadDemandIds = new();
    private bool isCheckingDemandes;
    private bool notificationErrorVisible;

    private sealed record DemandeNotification(int Id, string Statut);

    public FenetrePrincipale(Utilisateur utilisateur)
    {
        InitializeComponent();

        demandesTimer = new DispatcherTimer { Interval = IntervalleVerificationDemandes };
        demandesTimer.Tick += DemandesTimer_Tick;
        Loaded += FenetrePrincipale_Loaded;
        Closed += FenetrePrincipale_Closed;

        this.utilisateur = utilisateur;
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
                    reader.GetString(reader.GetOrdinal("statut"))));

            List<DemandeNotification> demandesActives = demandes
                .Where(demande => demande.Statut is "Demandee" or "EnCours")
                .ToList();

            HashSet<int> idsActifs = demandesActives.Select(demande => demande.Id).ToHashSet();
            notificationErrorVisible = false;

            if (activeDemandIds is null)
            {
                activeDemandIds = idsActifs;
                unreadDemandIds.UnionWith(idsActifs);
            }
            else
            {
                unreadDemandIds.UnionWith(idsActifs.Except(activeDemandIds));
                activeDemandIds = idsActifs;
            }

            unreadDemandIds.IntersectWith(idsActifs);
            MettreAJourCompteurDemandes();
        }
        catch (SqlException ex)
        {
            if (!notificationErrorVisible)
            {
                MessageBox.Show(
                    this,
                    $"Impossible de vérifier les demandes de palettes (erreur SQL {ex.Number}).",
                    "Notifications indisponibles",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                notificationErrorVisible = true;
            }
        }
        finally
        {
            isCheckingDemandes = false;
        }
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

    private void LogoutMenu_Click(object sender, RoutedEventArgs e)
    {
        LoginPage loginWindow = new LoginPage();
        loginWindow.Show();
        Close();
    }
}
