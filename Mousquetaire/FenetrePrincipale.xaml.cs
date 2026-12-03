<<<<<<< HEAD
using Microsoft.Win32;
using Mousquetaire.Models;
using System.Security.Cryptography;
using System.Windows;
using System.IO;
=======
using System.Windows;
using Mousquetaire.Models;
>>>>>>> origin/dev

namespace Mousquetaire;

public partial class FenetrePrincipale : Window
{
    private const int ResponsableRoleId = 1;
    private const int CaristeRoleId = 2;
    private const int PreparateurRoleId = 3;

    private readonly Utilisateur utilisateur;

    public FenetrePrincipale(Utilisateur utilisateur)
    {
        InitializeComponent();

        this.utilisateur = utilisateur;
        UserStatusText.Text = $"Connecté : {utilisateur.Prenom} {utilisateur.Nom}";
        ConfigurerMenu();
    }

    private void ConfigurerMenu()
    {
        ResponsableCommandesMenu.Visibility = utilisateur.IdRole == ResponsableRoleId
            ? Visibility.Visible
            : Visibility.Collapsed;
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
        CaristeStockageMenu.Visibility = utilisateur.IdRole == CaristeRoleId
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void SuiviCommandes_Click(object sender, RoutedEventArgs e)
    {
<<<<<<< HEAD
        ContentFrame.Navigate(new CommandesPage());
=======
        ContentFrame.Navigate(new CommandesPage(estResponsable: true));
>>>>>>> origin/dev
    }

    private void MesCommandes_Click(object sender, RoutedEventArgs e)
    {
<<<<<<< HEAD
        ContentFrame.Navigate(new CommandesPage(utilisateur.IdZone, utilisateur.IdUtilisateur));
=======
        ContentFrame.Navigate(new CommandesPage(
            utilisateur.IdZone,
            idPreparateur: utilisateur.IdUtilisateur,
            estPreparateur: true));
>>>>>>> origin/dev
    }

    private void AccueilMenu_Click(object sender, RoutedEventArgs e)
    {
        ContentFrame.Content = null;
    }

<<<<<<< HEAD
    private void ImporterCommandes_Click(object sender, RoutedEventArgs e)
    {
        var dialogue = new OpenFileDialog
        {
            Title = "Sélectionner un fichier CSV",
            Filter = "Fichiers CSV (*.csv)|*.csv|Tous les fichiers (*.*)|*.*",
            CheckFileExists = true,
            Multiselect = false
        };

        if (dialogue.ShowDialog(this) == true)
            CommandesImporterClick(dialogue.FileName);
    }


 private void CommandesImporterClick(string cheminCsv)
    {
        ContentFrame.Navigate(new ImportationCommandesPage(cheminCsv));
    
    }

    private void CommandesImportees_Click(object sender, RoutedEventArgs e)
    {
        ContentFrame.Navigate(new CommandesPage());
    }
=======
    private void ImporterCommandes_Click(object sender, RoutedEventArgs e) => ContentFrame.Content = null;
    private void CommandesImportees_Click(object sender, RoutedEventArgs e) => ContentFrame.Content = null;
>>>>>>> origin/dev
    private void RepartitionCommandes_Click(object sender, RoutedEventArgs e) => ContentFrame.Content = null;
    private void AssignerPreparateurs_Click(object sender, RoutedEventArgs e) => ContentFrame.Content = null;
    private void ComptesUtilisateurs_Click(object sender, RoutedEventArgs e) => ContentFrame.Content = null;
    private void RolesEtZones_Click(object sender, RoutedEventArgs e) => ContentFrame.Content = null;
<<<<<<< HEAD
    private void DetailsCommandes_Click(object sender, RoutedEventArgs e) => ContentFrame.Content = null;
    private void StatutPreparation_Click(object sender, RoutedEventArgs e) => ContentFrame.Content = null;
=======
>>>>>>> origin/dev
    private void DemanderPalette_Click(object sender, RoutedEventArgs e) => ContentFrame.Content = null;
    private void PalettesDisponibles_Click(object sender, RoutedEventArgs e) => ContentFrame.Content = null;
    private void ListeDemandes_Click(object sender, RoutedEventArgs e) => ContentFrame.Content = null;
    private void DetailsDemande_Click(object sender, RoutedEventArgs e) => ContentFrame.Content = null;
    private void ConfirmerDeplacement_Click(object sender, RoutedEventArgs e) => ContentFrame.Content = null;
    private void EtatRacks_Click(object sender, RoutedEventArgs e) => ContentFrame.Content = null;

    private void LogoutMenu_Click(object sender, RoutedEventArgs e)
    {
<<<<<<< HEAD
        var loginWindow = new MainWindow();
=======
        MainWindow loginWindow = new MainWindow();
>>>>>>> origin/dev
        loginWindow.Show();
        Close();
    }
}
