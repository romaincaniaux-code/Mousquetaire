using Microsoft.Data.SqlClient;
using Mousquetaire.Class;
using Mousquetaire.Data;
<<<<<<< HEAD
=======
using Mousquetaire.Models;
using System.Windows;
using System.Windows.Controls;
>>>>>>> hotfix/ImportationCSV

namespace Mousquetaire;

public partial class DetailCommandePage : Page
{
    private readonly int idCommande;
    private readonly int? idZone;

    public DetailCommandePage(int idCommande, int? idZone)
    {
        InitializeComponent();
        this.idCommande = idCommande;
        this.idZone = idZone;
        TitreText.Text = $"Commande CMD-{idCommande}";
        Loaded += DetailCommandePage_Loaded;
    }

    private async void DetailCommandePage_Loaded(object sender, RoutedEventArgs e)
    {
        StatusText.Text = "Chargement des produits...";

        try
        {
            // IReadOnlyList -> Collection Read Only
            // Await -> Asynchrone pour éviter de bloqué
            // l'application lors de l'exec de la ProcStockée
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
        if (NavigationService?.CanGoBack == true)
        {
            NavigationService.GoBack();
        }
    }
}