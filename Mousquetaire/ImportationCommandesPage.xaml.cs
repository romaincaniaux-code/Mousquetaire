using Microsoft.Data.SqlClient;
using Microsoft.Win32;
using Mousquetaire.Data;
using System.Data;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Mousquetaire;

//! Une ligne de commande lue dans le CSV
public class LigneImport
{
    public string CleProduit { get; set; } = "";
    public string Produit { get; set; } = "";
    public int Quantite { get; set; }
    public string Zone { get; set; } = "";
}

public partial class ImportationCommandesPage : Page
{
    private List<LigneImport> lignes = new List<LigneImport>();

    public ImportationCommandesPage()
    {
        InitializeComponent();
    }

    public ImportationCommandesPage(string cheminCsv) : this()
    {
        FichierText.Text = Path.GetFileName(cheminCsv);
        ChargerCsv(cheminCsv);
    }

    //! Lit le fichier CSV et affiche les lignes
    private void ChargerCsv(string cheminCsv)
    {
        try
        {
            // Lecture de toutes les lignes du fichier CSV
            string[] lignesCsv = File.ReadAllLines(cheminCsv);

            //! On commence à 1 pour sauter la ligne des titres
            for (int i = 1; i < lignesCsv.Length; i++)
            {
                //! On traite seulement les lignes non vides
                if (lignesCsv[i].Trim() != "")
                {
                    LigneImport ligne = LireLigne(lignesCsv[i], i + 1);
                    lignes.Add(ligne);
                }
            }

            LignesCommandesGrid.ItemsSource = lignes;
            ResumeText.Text = $"{lignes.Count} ligne(s) importée(s)";

            SecResumeText.Text = CalculerResume("Sec");
            DphResumeText.Text = CalculerResume("DPH");
            LiquideResumeText.Text = CalculerResume("Liquide");
        }
        catch (IOException ex)
        {
            ErreurText.Text = $"Impossible de lire le fichier : {ex.Message}";
        }
        catch (FormatException ex)
        {
            //! Une ligne est fausse : on n'importe rien
            lignes.Clear();
            ErreurText.Text = ex.Message;
        }
    }

    //! Transforme une ligne de texte en objet LigneImport
    private LigneImport LireLigne(string texte, int numero)
    {
        string[] colonnes = texte.Split(',');

        if (colonnes.Length < 4)
        {
            throw new FormatException($"Ligne {numero} : il manque des colonnes.");
        }

        int quantite;
        bool estUnNombre = int.TryParse(colonnes[2], out quantite);

        if (!estUnNombre || quantite <= 0)
        {
            throw new FormatException($"Ligne {numero} : quantité invalide.");
        }

        LigneImport ligne = new LigneImport();
        ligne.CleProduit = colonnes[0].Trim();
        ligne.Produit = colonnes[1].Trim();
        ligne.Quantite = quantite;
        ligne.Zone = LireZone(colonnes[3], numero);

        return ligne;
    }

    //! Vérifie la zone et retourne son nom correct
    private string LireZone(string texte, int numero)
    {
        switch (texte.Trim().ToUpper())
        {
            case "SEC":
                return "Sec";
            case "DPH":
                return "DPH";
            case "LIQUIDE":
                return "Liquide";
            default:
                throw new FormatException($"Ligne {numero} : zone inconnue.");
        }
    }

    //! Compte les produits et les unités d'une zone
    private string CalculerResume(string zone)
    {
        int nbProduits = 0;
        int nbUnites = 0;

        foreach (LigneImport ligne in lignes)
        {
            if (ligne.Zone == zone)
            {
                nbProduits++;
                nbUnites += ligne.Quantite;
            }
        }

        return $"{zone} — {nbProduits} produits · {nbUnites} unités";
    }

    //! Envoie la commande à la base de données
    private async void Valider_Click(object sender, RoutedEventArgs e)
    {
        ErreurText.Text = "";

        if (lignes.Count == 0)
        {
            ErreurText.Text = "Aucune ligne valide à importer.";
            return;
        }

        //! Tableau attendu par la procédure stockée
        DataTable table = new DataTable();
        table.Columns.Add("Libelle", typeof(string));
        table.Columns.Add("Quantite", typeof(int));
        table.Columns.Add("Zone", typeof(string));

        // Remplissage de la DataTable avec les lignes importées pour l'insertion dans la base de données   
        foreach (LigneImport ligne in lignes)
        {
            table.Rows.Add(ligne.Produit, ligne.Quantite, ligne.Zone);
        }

        try
        {
            using (SqlConnection connexion = new SqlConnection(DatabaseConfiguration.ConnectionString))
            using (SqlCommand commande = new SqlCommand("dbo.ImporterCommande", connexion))
            {
                commande.CommandType = CommandType.StoredProcedure;

                SqlParameter parametre = commande.Parameters.Add("@Lignes", SqlDbType.Structured);
                parametre.TypeName = "dbo.LigneImportCommande";
                parametre.Value = table;

                await connexion.OpenAsync();
                var idCommande = await commande.ExecuteScalarAsync();

                MessageBox.Show($"Commande {idCommande} importée avec succès.");
            }
        }
        catch (SqlException ex)
        {
            ErreurText.Text = $"Erreur SQL {ex.Number} : {ex.Message}";
        }
    }

    //! Choisit un fichier CSV puis recharge la page
    private void ImporterCsv_Click(object sender, RoutedEventArgs e)
    {
        OpenFileDialog dialogue = new OpenFileDialog();
        dialogue.Title = "Sélectionner un fichier CSV";
        dialogue.Filter = "Fichiers CSV (*.csv)|*.csv";

        if (dialogue.ShowDialog() == true)
        {
            NavigationService.Navigate(new ImportationCommandesPage(dialogue.FileName));
        }
    }
}