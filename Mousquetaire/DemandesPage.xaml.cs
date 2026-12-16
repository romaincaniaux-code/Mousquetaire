using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;
using Mousquetaire.Class;
using Mousquetaire.Data;

namespace Mousquetaire
{
    public partial class DemandesPage : Page
    {
        private readonly int idCariste;
        private readonly Action<int>? demandeConsultee;

        // On ajoute des parametres pour l'identifiant du cariste et une action à exécuter lorsqu'une demande est consultée
        public DemandesPage(int idCariste, Action<int>? demandeConsultee = null)
        {
            InitializeComponent();
            this.idCariste = idCariste;
            this.demandeConsultee = demandeConsultee;
        }

        // Gestionnaire d'événement pour le changement de sélection dans la ListView des demandes
        private async void DemandesListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            PaletteDeplaceeCheckBox.IsChecked = false;
            PalettesEtagesListView.SelectedItem = null;

            // Vérification que l'élément sélectionné est bien une demande de palette
            if (DemandesListView.SelectedItem is not DemandePalette demande)
            {
                DetailsFields.Visibility = Visibility.Collapsed;
                DetailsPlaceholder.Visibility = Visibility.Visible;
                PalettesEtagesListView.ItemsSource = null;
                PalettesStatusText.Text = "Sélectionnez une demande pour afficher les emplacements.";
                MettreAJourActionsConfirmation();
                return;
            }
            // On invoque l'action de consultation de la demande
            demandeConsultee?.Invoke(demande.IdDemande);

            DetailsNumero.Text = demande.NumeroDemande;
            DetailsHeure.Text = demande.DateDemande.ToString("dd/MM/yyyy HH:mm");
            DetailsPreparateur.Text = demande.Preparateur;
            DetailsProduit.Text = demande.Produit;
            DetailsZone.Text = demande.Zone;
            DetailsEmplacementPicking.Text = demande.IdEmplacementPicking is int idEmplacementPicking
                ? $"{demande.EmplacementPicking ?? "Indisponible"} — capacité max. {demande.QuantiteMaxPicking?.ToString() ?? "à définir"}"
                    + (idEmplacementPicking == demande.IdEmplacement ? string.Empty : " (autre emplacement libre)")
                : "Aucun emplacement libre";
            DetailsStatut.Text = demande.StatutAffichage;
            DetailsPlaceholder.Visibility = Visibility.Collapsed;
            DetailsFields.Visibility = Visibility.Visible;

            PalettesStatusText.Text = "Chargement des emplacements...";
            PalettesEtagesListView.ItemsSource = null;

            // On récupère la liste des palettes disponibles pour le produit de la demande via une procédure stockée
            try
            {
                IReadOnlyList<PaletteDisponible> palettes = await StoredProcedureExecutor.QueryListAsync(
                    "dbo.ListerPalettesEnHauteurProduit",
                    reader => new PaletteDisponible
                    {
                        IdPalette = reader.GetInt32(reader.GetOrdinal("idPalette")),
                        Emplacement = reader.GetString(reader.GetOrdinal("emplacement")),
                        Etage = reader.GetInt32(reader.GetOrdinal("etage")),
                        Quantite = reader.GetInt32(reader.GetOrdinal("quantite"))
                    },
                    new SqlParameter("@idProduit", System.Data.SqlDbType.Int)
                    {
                        Value = demande.IdProduit
                    },
                    new SqlParameter("@idDemande", System.Data.SqlDbType.Int)
                    {
                        Value = demande.IdDemande
                    });

                if (DemandesListView.SelectedItem != demande)
                {
                    return;
                }
                // Si la demande a un IdPalette spécifique, on filtre la liste des palettes pour ne garder que celle-ci
                if (demande.IdPalette.HasValue)
                {
                    palettes = palettes
                        .Where(palette => palette.IdPalette == demande.IdPalette.Value)
                        .ToList();
                }

                PalettesEtagesListView.ItemsSource = palettes;
                PalettesStatusText.Text = palettes.Count == 0
                    ? "Aucune palette de ce produit en hauteur."
                    : $"{palettes.Count} palette(s) complète(s) disponible(s).";
                MettreAJourActionsConfirmation();
            }
            catch (SqlException ex)
            {
                if (DemandesListView.SelectedItem == demande)
                {
                    PalettesStatusText.Text = $"Erreur SQL {ex.Number} : {ex.Message}";
                    MettreAJourActionsConfirmation();
                }
            }
        }

        private void PalettesEtagesListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            MettreAJourActionsConfirmation();
        }

        private void Confirmation_CheckChanged(object sender, RoutedEventArgs e)
        {
            MettreAJourActionsConfirmation();
        }

        private async void ConfirmerStockage_Click(object sender, RoutedEventArgs e)
        {
            // 
            if (DemandesListView.SelectedItem is not DemandePalette demande
                || demande.IdEmplacementPicking is not int idEmplacementPicking
                || PalettesEtagesListView.SelectedItem is not PaletteDisponible palette
                || PaletteDeplaceeCheckBox.IsChecked != true)
            {
                return;
            }
         
            ConfirmerStockageButton.IsEnabled = false;

            // On appelle la procédure stockée pour confirmer le stockage de la palette dans l'emplacement de picking
            try
            {
                ResultatOperationPreparation? resultat = await StoredProcedureExecutor.QuerySingleAsync(
                    "dbo.ConfirmerDemandePalette",
                    reader => new ResultatOperationPreparation
                    {
                        Succes = reader.GetBoolean(reader.GetOrdinal("succes")),
                        Message = reader.GetString(reader.GetOrdinal("message"))
                    },
                    new SqlParameter("@idDemande", System.Data.SqlDbType.Int) { Value = demande.IdDemande },
                    new SqlParameter("@idPalette", System.Data.SqlDbType.Int) { Value = palette.IdPalette },
                    new SqlParameter("@idCariste", System.Data.SqlDbType.Int) { Value = idCariste },
                    new SqlParameter("@idEmplacementDestination", System.Data.SqlDbType.Int) { Value = idEmplacementPicking });

                if (resultat is null)
                {
                    StatusText.Text = "La procédure de confirmation n’a retourné aucun résultat.";
                    return;
                }

                if (resultat.Succes)
                {
                    // Si la confirmation a réussi, on recharge la liste des demandes pour refléter les changements (async pour ne pas bloquer l'interface)
                    await ChargerDemandesAsync();
                }

                StatusText.Text = resultat.Message;
            }
            catch (SqlException ex)
            {
                StatusText.Text = $"Erreur SQL {ex.Number} : {ex.Message}";
            }
            // S'execute dans les deux cas (Try / Catch) pour mettre à jour l'état des boutons et cases à cocher
            finally
            {
                MettreAJourActionsConfirmation();
            }
        }

        private async void DemandesPage_Loaded(object sender, RoutedEventArgs e)
        {
            await ChargerDemandesAsync();
        }

        // Chargement d'une procédure stockée pour récupérer la liste des demandes de palettes et les afficher dans la ListView
        private async Task<bool> ChargerDemandesAsync(int? idDemandeSelectionnee = null)
        {
            StatusText.Text = "Chargement des demandes...";
            try
            {
                IReadOnlyList<DemandePalette> demandes = await StoredProcedureExecutor.QueryListAsync(
                    "dbo.ListerDemandesPalette",
                    reader => new DemandePalette
                    {
                        IdDemande = reader.GetInt32(reader.GetOrdinal("idDemande")),
                        IdProduit = reader.GetInt32(reader.GetOrdinal("idProduit")),
                        IdEmplacement = reader.GetInt32(reader.GetOrdinal("idEmplacement")),
                        IdEmplacementPicking = reader.IsDBNull(reader.GetOrdinal("idEmplacementPicking"))
                            ? null
                            : reader.GetInt32(reader.GetOrdinal("idEmplacementPicking")),
                        EmplacementPicking = reader.IsDBNull(reader.GetOrdinal("emplacementPicking"))
                            ? null
                            : reader.GetString(reader.GetOrdinal("emplacementPicking")),
                        QuantiteMaxPicking = reader.IsDBNull(reader.GetOrdinal("quantiteMaxPicking"))
                            ? null
                            : reader.GetInt32(reader.GetOrdinal("quantiteMaxPicking")),
                        IdPalette = reader.IsDBNull(reader.GetOrdinal("idPalette"))
                            ? null
                            : reader.GetInt32(reader.GetOrdinal("idPalette")),
                        DateDemande = reader.GetDateTime(reader.GetOrdinal("dateDemande")),
                        Preparateur = reader.GetString(reader.GetOrdinal("preparateur")),
                        Produit = reader.GetString(reader.GetOrdinal("produit")),
                        Zone = reader.GetString(reader.GetOrdinal("zone")),
                        Statut = reader.GetString(reader.GetOrdinal("statut"))
                    });
                DemandesListView.ItemsSource = demandes;
                if (idDemandeSelectionnee.HasValue)
                {
                    DemandesListView.SelectedItem = demandes.FirstOrDefault(demande => demande.IdDemande == idDemandeSelectionnee.Value);
                }
                StatusText.Text = demandes.Count == 0
                    ? "Aucune demande enregistrée."
                    : $"{demandes.Count} demande(s) affichée(s).";
                return true;
            }
            catch (SqlException ex)
            {
                StatusText.Text = $"Erreur SQL {ex.Number} : {ex.Message}";
                return false;
            }
        }

        private void MettreAJourActionsConfirmation()
        {
            // Vérification que la demande sélectionnée est valide pour la confirmation
            bool demandeValide = false;
            if (DemandesListView.SelectedItem is DemandePalette demande)
            {
                bool statutValide = demande.Statut == "Demandee"
                    || demande.Statut == "EnCours";
                bool emplacementPickingExiste = demande.IdEmplacementPicking.HasValue;
                demandeValide = statutValide && emplacementPickingExiste;
            }

            bool paletteSelectionnee = PalettesEtagesListView.SelectedItem is PaletteDisponible;
            bool peutConfirmer = demandeValide && paletteSelectionnee;

            PaletteDeplaceeCheckBox.IsEnabled = peutConfirmer;
            bool paletteDeplaceeConfirmee = PaletteDeplaceeCheckBox.IsChecked == true;
            ConfirmerStockageButton.IsEnabled = peutConfirmer && paletteDeplaceeConfirmee;
        }
    }
}
