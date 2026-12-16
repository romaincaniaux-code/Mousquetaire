using Microsoft.Data.SqlClient;
using Mousquetaire.Class;
using Mousquetaire.Data;
using System.Windows;
using System.Windows.Controls;

namespace Mousquetaire;

public partial class DetailCommandePage : Page
{
    private readonly int idCommande;
    private readonly int? idZone;

    // Paramètre pour afficher le détail d'une commande spécifique avec un identifiant de zone optionnel
    public DetailCommandePage(int idCommande, int? idZone)
    {
        InitializeComponent();
        this.idCommande = idCommande;
        this.idZone = idZone;
        // Mise à jour du titre de la page avec l'identifiant de la commande
        TitreText.Text = $"Commande CMD-{idCommande}";
        Loaded += DetailCommandePage_Loaded;
    }

    private async void DetailCommandePage_Loaded(object sender, RoutedEventArgs e)
    {
        StatusText.Text = "Chargement des produits...";

        try
        {
            // IReadOnlyList -> Collection Read Only
            // Await -> Asynchrone pour éviter de bloqué l'application lors de l'execution de la procédure stockée
            IReadOnlyList<LigneCommandeDetail> lignes = await StoredProcedureExecutor.QueryListAsync(
                "dbo.ListerLignesCommande",
                reader => new LigneCommandeDetail
                {
                    IdProduit = reader.GetInt32(reader.GetOrdinal("idProduit")),
                    Produit = reader.GetString(reader.GetOrdinal("produit")),
                    QuantiteProduit = reader.IsDBNull(reader.GetOrdinal("quantiteProduit"))
                        ? null
                        : reader.GetDecimal(reader.GetOrdinal("quantiteProduit")),
                    UniteProduit = reader.IsDBNull(reader.GetOrdinal("uniteProduit"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("uniteProduit")),
                    Quantite = reader.GetInt32(reader.GetOrdinal("quantite")),
                    QuantitePreparee = reader.GetInt32(reader.GetOrdinal("quantitePreparee"))
                },
                new SqlParameter("@idCommande", System.Data.SqlDbType.Int)
                {
                    Value = idCommande
                },
                new SqlParameter("@idZone", System.Data.SqlDbType.Int)
                {
                    Value = idZone.HasValue ? idZone.Value : DBNull.Value
                });

            ProduitsListView.ItemsSource = lignes;

            StatusText.Text = lignes.Count == 0
                ? "Aucun produit à préparer dans cette zone."
                : $"{lignes.Count} produit(s) à préparer.";
        }
        catch (SqlException ex)
        {
            StatusText.Text = $"Erreur SQL {ex.Number} : {ex.Message}";
        }
    }

    private void Retour_Click(object sender, RoutedEventArgs e)
    {
        // On tire avantage du NavigationService de WPF pour revenir à la page précédente si possible
        if (NavigationService?.CanGoBack == true)
        {
            // Retour à la page précédente dans l'historique de navigation de WPF
            NavigationService.GoBack();
        }
    }
}