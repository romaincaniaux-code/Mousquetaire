using System.Windows;
using Mousquetaire.Class;

namespace Mousquetaire;

public partial class FenetrePrincipale : Window
{
    private const int ResponsableRoleId = 1;
    private const int CaristeRoleId = 2;
    private const int PreparateurRoleId = 3;

    private readonly Utilisateur utilisateur;

    public int IdUtilisateurConnecte => utilisateur.IdUtilisateur;

    public FenetrePrincipale(Utilisateur utilisateur)
    {
        InitializeComponent();

        this.utilisateur = utilisateur;
        UserStatusText.Text = $"Connecté : {utilisateur.Prenom} {utilisateur.Nom} · {NomRole(utilisateur.IdRole)}";
        ConfigurerMenu();
        if (utilisateur.IdRole == CaristeRoleId)
        {
            ContentFrame.Navigate(new RackStoragePage(utilisateur.IdUtilisateur));
        }
        else
        {
            AfficherTableauDeBord();
        }
    }

    private void ConfigurerMenu()
    {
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

    private void AfficherCommandes()
    {
        if (utilisateur.IdRole == PreparateurRoleId)
        {
            ContentFrame.Navigate(new CommandesPage(
                utilisateur.IdZone,
                idPreparateur: utilisateur.IdUtilisateur,
                estPreparateur: true));
            return;
        }

        ContentFrame.Navigate(new CommandesPage(estResponsable: utilisateur.IdRole == ResponsableRoleId));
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
            ContentFrame.Navigate(new RackStoragePage(utilisateur.IdUtilisateur));
            return;
        }

        AfficherTableauDeBord();
    }

    private void StockageHauteur_Click(object sender, RoutedEventArgs e)
    {
        ContentFrame.Navigate(new RackStoragePage(utilisateur.IdUtilisateur));
    }

    private void ListeDemandes_Click(object sender, RoutedEventArgs e)
    {
        ContentFrame.Navigate(new DemandesPage(utilisateur.IdUtilisateur));
    }

    private void LogoutMenu_Click(object sender, RoutedEventArgs e)
    {
        LoginPage loginWindow = new LoginPage();
        loginWindow.Show();
        Close();
    }
}
