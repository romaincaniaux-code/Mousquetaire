using Microsoft.Data.SqlClient;
using Microsoft.Win32;
using Mousquetaire.Data;
using System.Data;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Mousquetaire;

public sealed class LigneImport
{
    // Propriétés représentant les informations d'une ligne de commande importée
    public string CleProduit { get; init; } = "";
    public string Produit { get; init; } = "";
    public int Quantite { get; init; }
    public string Zone { get; init; } = "";
}

public partial class ImportationCommandesPage : Page
{
    // Liste des lignes de commande importées depuis le fichier CSV
    private readonly List<LigneImport> lignes = new();

    public ImportationCommandesPage()
    {
        InitializeComponent();
    }

    public ImportationCommandesPage(string cheminCsv) : this()
    {
        FichierText.Text = Path.GetFileName(cheminCsv);

        // Lecture du fichier CSV et traitement des lignes pour créer des objets LigneImport
        try
        {
            // Lecture de toutes les lignes du fichier CSV
            string[] lignesCsv = File.ReadAllLines(cheminCsv);

            for (int i = 1; i < lignesCsv.Length; i++)
            {
                // Ignorer les lignes vides
                if (string.IsNullOrWhiteSpace(lignesCsv[i]))
                    continue;

                string[] colonnes = lignesCsv[i].Split(',');
                if (colonnes.Length < 4 ||
                    !int.TryParse(colonnes[2].Trim(), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out int quantite) ||
                    quantite <= 0)
                {
                    throw new FormatException($"La ligne {i + 1} du CSV est invalide.");
                }

                // Conversion de la zone en majuscules pour correspondre aux valeurs attendues
                string zone = colonnes[3].Trim().ToUpperInvariant() switch
                {
                    "SEC" => "Sec",
                    "DPH" => "DPH",
                    "LIQUIDE" => "Liquide",
                    _ => throw new FormatException(
                        $"Zone inconnue à la ligne {i + 1} du CSV.")
                };

                // Création d'un objet LigneImport avec les données extraites de la ligne CSV
                lignes.Add(new LigneImport
                {
                    CleProduit = colonnes[0].Trim(),
                    Produit = colonnes[1].Trim(),
                    Quantite = quantite,
                    Zone = zone
                });
            }

            LignesCommandesGrid.ItemsSource = lignes;
            ResumeText.Text = $"{lignes.Count} ligne(s) importée(s)";
            AfficherTotaux();
        }
        catch (IOException ex)
        {
            ErreurText.Text = $"Impossible de lire le fichier : {ex.Message}";
        }
        catch (FormatException ex)
        {
            ErreurText.Text = ex.Message;
        }
    }

    private void AfficherTotaux()
    {
        string Resume(string zone)
        {
            // Filtrer les lignes par zone et calculer le nombre de produits et la somme des quantités pour cette zone
            List<LigneImport> produits = lignes.Where(x => x.Zone == zone).ToList();
            return $"{zone} — {produits.Count} produits · " +
                   $"{produits.Sum(x => x.Quantite)} unités";
        }

        SecResumeText.Text = Resume("Sec");
        DphResumeText.Text = Resume("DPH");
        LiquideResumeText.Text = Resume("Liquide");
    }

    private async void Valider_Click(object sender, RoutedEventArgs e)
    {
        ErreurText.Text = "";

        if (lignes.Count == 0)
        {
            ErreurText.Text = "Aucune ligne valide à importer.";
            return;
        }

        DataTable table = new DataTable();
        table.Columns.Add("Libelle", typeof(string));
        table.Columns.Add("Quantite", typeof(int));
        table.Columns.Add("Zone", typeof(string));

        // Remplissage de la DataTable avec les lignes importées pour l'insertion dans la base de données   
        foreach (LigneImport ligne in lignes)
            table.Rows.Add(ligne.Produit, ligne.Quantite, ligne.Zone);

        try
        {
            // TODO : Utiliser StoredProcedureExecutor.QueryListAsync pour exécuter la procédure stockée d'importation de commande

            await using SqlConnection connexion =
                new SqlConnection(DatabaseConfiguration.ConnectionString);
            await using SqlCommand commande =
                new SqlCommand("dbo.ImporterCommande", connexion)
                {
                    CommandType = CommandType.StoredProcedure
                };

            SqlParameter paramLignes =
                commande.Parameters.Add("@Lignes", SqlDbType.Structured);
            paramLignes.TypeName = "dbo.LigneImportCommande";
            paramLignes.Value = table;

            await connexion.OpenAsync();
            object? idCommande = await commande.ExecuteScalarAsync();

            MessageBox.Show(
                $"Commande {idCommande} importée avec succès.",
                "Import terminé",
                MessageBoxButton.OK,
                MessageBoxImage.Information);
        }
        catch (SqlException ex)
        {
            ErreurText.Text = $"Erreur SQL {ex.Number} : {ex.Message}";
        }
    }

    private void ImporterCsv_Click(object sender, RoutedEventArgs e)
    {
        // Ouvrir un dialogue pour sélectionner un fichier CSV à importer
        OpenFileDialog dialogue = new OpenFileDialog
        {
            Title = "Sélectionner un fichier CSV",
            Filter = "Fichiers CSV (*.csv)|*.csv|Tous les fichiers (*.*)|*.*",
            CheckFileExists = true
        };

        if (dialogue.ShowDialog() == true)
        {
            NavigationService?.Navigate(
                new ImportationCommandesPage(dialogue.FileName));
        }
    }

}