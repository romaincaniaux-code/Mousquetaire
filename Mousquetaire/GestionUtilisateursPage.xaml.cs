using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using Microsoft.Data.SqlClient;
using Mousquetaire.Class;
using Mousquetaire.Services;

namespace Mousquetaire;

public partial class GestionUtilisateursPage : Page
{
    private const int ResponsableRoleId = 1;
    private const int PreparateurRoleId = 3;

    private readonly Utilisateur utilisateurConnecte;
    private readonly GestionUtilisateursService service = new();
    private readonly ObservableCollection<UtilisateurGestion> utilisateurs = new();
    private ICollectionView? vueUtilisateurs;
    private int? idUtilisateurModifie;
    private bool chargementFormulaire;

    public GestionUtilisateursPage(Utilisateur utilisateurConnecte)
    {
        if (utilisateurConnecte.IdRole != ResponsableRoleId)
        {
            throw new UnauthorizedAccessException("Seul un responsable peut gérer les comptes utilisateurs.");
        }

        InitializeComponent();
        this.utilisateurConnecte = utilisateurConnecte;
        vueUtilisateurs = CollectionViewSource.GetDefaultView(utilisateurs);
        vueUtilisateurs.Filter = FiltrerUtilisateur;
        UtilisateursDataGrid.ItemsSource = vueUtilisateurs;
        Loaded += Page_Loaded;
        InitialiserCreation();
    }

    private async void Page_Loaded(object sender, RoutedEventArgs e)
    {
        await ChargerDonneesAsync();
    }

    private async Task ChargerDonneesAsync(int? idSelectionne = null)
    {
        try
        {
            Task<IReadOnlyList<UtilisateurGestion>> tacheUtilisateurs = service.ListerUtilisateursAsync();
            Task<IReadOnlyList<OptionGestionUtilisateur>> tacheRoles = service.ListerRolesAsync();
            Task<IReadOnlyList<OptionGestionUtilisateur>> tacheZones = service.ListerZonesAsync();
            await Task.WhenAll(tacheUtilisateurs, tacheRoles, tacheZones);

            utilisateurs.Clear();
            foreach (UtilisateurGestion utilisateur in tacheUtilisateurs.Result)
            {
                utilisateurs.Add(utilisateur);
            }

            RoleComboBox.ItemsSource = tacheRoles.Result;
            ZoneComboBox.ItemsSource = tacheZones.Result;
            vueUtilisateurs?.Refresh();

            UtilisateursDataGrid.SelectedItem = idSelectionne.HasValue
                ? utilisateurs.FirstOrDefault(utilisateur => utilisateur.IdUtilisateur == idSelectionne.Value)
                : null;

            if (UtilisateursDataGrid.SelectedItem is null && idSelectionne.HasValue)
            {
                InitialiserCreation();
            }

            EffacerStatut();
        }
        catch (SqlException ex)
        {
            AfficherStatut($"Erreur SQL {ex.Number} : {ex.Message}");
        }
    }

    private bool FiltrerUtilisateur(object item)
    {
        if (item is not UtilisateurGestion utilisateur)
        {
            return false;
        }

        string recherche = RechercheTextBox?.Text.Trim() ?? string.Empty;
        if (recherche.Length == 0)
        {
            return true;
        }

        return utilisateur.NomComplet.Contains(recherche, StringComparison.CurrentCultureIgnoreCase)
            || utilisateur.Login.Contains(recherche, StringComparison.CurrentCultureIgnoreCase)
            || utilisateur.LibelleRole.Contains(recherche, StringComparison.CurrentCultureIgnoreCase)
            || (utilisateur.LibelleZone?.Contains(recherche, StringComparison.CurrentCultureIgnoreCase) ?? false)
            || utilisateur.LibelleStatut.Contains(recherche, StringComparison.CurrentCultureIgnoreCase);
    }

    private void RechercheTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        vueUtilisateurs?.Refresh();
    }

    private void UtilisateursDataGrid_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (UtilisateursDataGrid.SelectedItem is UtilisateurGestion utilisateur)
        {
            ChargerUtilisateurDansFormulaire(utilisateur);
        }
    }

    private void NouvelUtilisateur_Click(object sender, RoutedEventArgs e)
    {
        InitialiserCreation();
    }

    private void InitialiserCreation()
    {
        idUtilisateurModifie = null;
        chargementFormulaire = true;
        FormTitleText.Text = "Nouvel utilisateur";
        NomTextBox.Text = string.Empty;
        PrenomTextBox.Text = string.Empty;
        LoginTextBox.Text = string.Empty;
        MotDePasseBox.Clear();
        MotDePasseAideText.Text = "Mot de passe requis pour créer le compte.";
        RoleComboBox.SelectedItem = null;
        ZoneComboBox.SelectedItem = null;
        ZonePanel.Visibility = Visibility.Collapsed;
        EnregistrerButton.Content = "Créer";
        SupprimerButton.Visibility = Visibility.Collapsed;
        chargementFormulaire = false;
        UtilisateursDataGrid.SelectedItem = null;
        EffacerStatut();
    }

    private void ChargerUtilisateurDansFormulaire(UtilisateurGestion utilisateur)
    {
        idUtilisateurModifie = utilisateur.IdUtilisateur;
        chargementFormulaire = true;
        FormTitleText.Text = $"Modifier : {utilisateur.NomComplet}";
        NomTextBox.Text = utilisateur.Nom;
        PrenomTextBox.Text = utilisateur.Prenom;
        LoginTextBox.Text = utilisateur.Login;
        MotDePasseBox.Clear();
        MotDePasseAideText.Text = "Laisser vide pour conserver le mot de passe existant.";
        RoleComboBox.SelectedValue = utilisateur.IdRole;
        ZoneComboBox.SelectedValue = utilisateur.IdZone;
        ZonePanel.Visibility = utilisateur.IdRole == PreparateurRoleId ? Visibility.Visible : Visibility.Collapsed;
        EnregistrerButton.Content = "Enregistrer";
        SupprimerButton.Visibility = Visibility.Visible;
        SupprimerButton.IsEnabled = utilisateur.IdUtilisateur != utilisateurConnecte.IdUtilisateur;
        SupprimerButton.ToolTip = SupprimerButton.IsEnabled
            ? null
            : "Le responsable connecté ne peut pas supprimer son propre compte.";
        chargementFormulaire = false;
        EffacerStatut();
    }

    private void RoleComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (RoleComboBox.SelectedItem is OptionGestionUtilisateur role && role.Id == PreparateurRoleId)
        {
            ZonePanel.Visibility = Visibility.Visible;
        }
        else
        {
            ZonePanel.Visibility = Visibility.Collapsed;
            if (!chargementFormulaire)
            {
                ZoneComboBox.SelectedItem = null;
            }
        }
    }

    private async void Enregistrer_Click(object sender, RoutedEventArgs e)
    {
        string nom = NomTextBox.Text.Trim();
        string prenom = PrenomTextBox.Text.Trim();
        string login = LoginTextBox.Text.Trim();
        string motDePasse = MotDePasseBox.Password;
        int? idEnModification = idUtilisateurModifie;
        bool creation = !idEnModification.HasValue;

        if (string.IsNullOrWhiteSpace(nom) || string.IsNullOrWhiteSpace(prenom) || string.IsNullOrWhiteSpace(login))
        {
            AfficherStatut("Veuillez renseigner le nom, le prénom et l’identifiant.");
            return;
        }

        if (RoleComboBox.SelectedItem is not OptionGestionUtilisateur role)
        {
            AfficherStatut("Veuillez sélectionner un rôle.");
            return;
        }

        int? idZone = null;
        if (role.Id == PreparateurRoleId)
        {
            if (ZoneComboBox.SelectedItem is not OptionGestionUtilisateur zone)
            {
                AfficherStatut("Veuillez attribuer une zone au préparateur.");
                return;
            }

            idZone = zone.Id;
        }

        if (creation && string.IsNullOrWhiteSpace(motDePasse))
        {
            AfficherStatut("Veuillez définir un mot de passe pour le nouvel utilisateur.");
            return;
        }

        try
        {
            int idEnregistre = await service.EnregistrerAsync(
                idEnModification,
                login,
                nom,
                prenom,
                motDePasse,
                role.Id,
                idZone);

            await ChargerDonneesAsync(idEnregistre);
            if (creation)
            {
                AfficherStatut("Le compte a été créé.", estErreur: false);
            }
            else
            {
                AfficherStatut("Les modifications ont été enregistrées.", estErreur: false);
            }
        }
        catch (SqlException ex)
        {
            AfficherStatut($"Erreur SQL {ex.Number} : {ex.Message}");
        }
    }

    private void Annuler_Click(object sender, RoutedEventArgs e)
    {
        if (UtilisateursDataGrid.SelectedItem is UtilisateurGestion utilisateur)
        {
            ChargerUtilisateurDansFormulaire(utilisateur);
        }
        else
        {
            InitialiserCreation();
        }
    }

    private async void Supprimer_Click(object sender, RoutedEventArgs e)
    {
        if (idUtilisateurModifie is not int idUtilisateur || idUtilisateur == utilisateurConnecte.IdUtilisateur)
        {
            return;
        }

        MessageBoxResult confirmation = MessageBox.Show(
            Window.GetWindow(this),
            "Cette suppression est définitive. Voulez-vous vraiment supprimer ce compte ?",
            "Confirmer la suppression",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No);
        if (confirmation != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            await service.SupprimerAsync(idUtilisateur, utilisateurConnecte.IdUtilisateur);
            InitialiserCreation();
            await ChargerDonneesAsync();
            AfficherStatut("Le compte a été supprimé.", estErreur: false);
        }
        catch (SqlException ex)
        {
            AfficherStatut($"Erreur SQL {ex.Number} : {ex.Message}");
        }
    }

    private void AfficherStatut(string message, bool estErreur = true)
    {
        StatutText.Text = message;
        StatutText.Foreground = estErreur
            ? System.Windows.Media.Brushes.Firebrick
            : System.Windows.Media.Brushes.SeaGreen;
        StatutText.Visibility = Visibility.Visible;
    }

    private void EffacerStatut()
    {
        StatutText.Text = string.Empty;
        StatutText.Visibility = Visibility.Collapsed;
    }
}
