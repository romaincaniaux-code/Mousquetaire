using System.Data;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;
using Mousquetaire.Data;

namespace Mousquetaire;

public sealed class LigneImport
{
    public string CleProduit { get; init; } = "";
    public string Produit { get; init; } = "";
    public int Quantite { get; init; }
    public string Zone { get; init; } = "";
}

public partial class ImportationCommandesPage : Page
{
    private readonly List<LigneImport> lignes = new();

    public ImportationCommandesPage()
    {
        InitializeComponent();
        Loaded += (_, _) => ChargerPreparateurs();
    }

    public ImportationCommandesPage(string cheminCsv) : this()
    {
        FichierText.Text = Path.GetFileName(cheminCsv);

        try
        {
            var lignesCsv = File.ReadAllLines(cheminCsv);

            for (var i = 1; i < lignesCsv.Length; i++)
            {
                if (string.IsNullOrWhiteSpace(lignesCsv[i]))
                    continue;

                var colonnes = lignesCsv[i].Split(',');
                if (colonnes.Length < 4 ||
                    !int.TryParse(colonnes[2].Trim(), NumberStyles.Integer,
                        CultureInfo.InvariantCulture, out var quantite) ||
                    quantite <= 0)
                {
                    throw new FormatException($"La ligne {i + 1} du CSV est invalide.");
                }

                var zone = colonnes[3].Trim().ToUpperInvariant() switch
                {
                    "SEC" => "Sec",
                    "DPH" => "DPH",
                    "LIQUIDE" => "Liquide",
                    _ => throw new FormatException(
                        $"Zone inconnue à la ligne {i + 1} du CSV.")
                };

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
            var produits = lignes.Where(x => x.Zone == zone).ToList();
            return $"{zone} — {produits.Count} produits · " +
                   $"{produits.Sum(x => x.Quantite)} unités";
        }

        SecResumeText.Text = Resume("Sec");
        DphResumeText.Text = Resume("DPH");
        LiquideResumeText.Text = Resume("Liquide");
    }

    private void ChargerPreparateurs()
    {
        try
        {
            using var connexion = new SqlConnection(DatabaseConfiguration.ConnectionString);
            using var commande = new SqlCommand(
                "dbo.ListerPreparateursImport", connexion)
            {
                CommandType = CommandType.StoredProcedure
            };

            var table = new DataTable();
            using var adaptateur = new SqlDataAdapter(commande);
            adaptateur.Fill(table);

            RemplirListe(PreparateurSecCombo, table, "Sec");
            RemplirListe(PreparateurDphCombo, table, "DPH");
            RemplirListe(PreparateurLiquideCombo, table, "Liquide");

            PreparateursDisponiblesText.Text =
                $"{table.Rows.Count} préparateur(s) disponible(s)";
        }
        catch (SqlException ex)
        {
            ErreurText.Text = $"Erreur SQL {ex.Number} : {ex.Message}";
        }
    }

    private static void RemplirListe(ComboBox liste, DataTable table, string zone)
    {
        liste.ItemsSource = new DataView(table) { RowFilter = $"Zone = '{zone}'" };
        liste.DisplayMemberPath = "Nom";
        liste.SelectedValuePath = "idUtilisateur";
    }

    private async void Valider_Click(object sender, RoutedEventArgs e)
    {
        ErreurText.Text = "";

        if (lignes.Count == 0)
        {
            ErreurText.Text = "Aucune ligne valide à importer.";
            return;
        }

        int? sec = IdSelectionne(PreparateurSecCombo);
        int? dph = IdSelectionne(PreparateurDphCombo);
        int? liquide = IdSelectionne(PreparateurLiquideCombo);

        foreach (var zone in lignes.Select(x => x.Zone).Distinct())
        {
            if ((zone == "Sec" && sec is null) ||
                (zone == "DPH" && dph is null) ||
                (zone == "Liquide" && liquide is null))
            {
                ErreurText.Text = $"Choisis un préparateur pour la zone {zone}.";
                return;
            }
        }

        var table = new DataTable();
        table.Columns.Add("Libelle", typeof(string));
        table.Columns.Add("Quantite", typeof(int));
        table.Columns.Add("Zone", typeof(string));

        foreach (var ligne in lignes)
            table.Rows.Add(ligne.Produit, ligne.Quantite, ligne.Zone);

        try
        {
            await using var connexion =
                new SqlConnection(DatabaseConfiguration.ConnectionString);
            await using var commande =
                new SqlCommand("dbo.ImporterCommande", connexion)
                {
                    CommandType = CommandType.StoredProcedure
                };

            var paramLignes = commande.Parameters.Add("@Lignes", SqlDbType.Structured);
            paramLignes.TypeName = "dbo.LigneImportCommande";
            paramLignes.Value = table;

            commande.Parameters.Add("@IdPreparateurSec", SqlDbType.Int).Value =
                (object?)sec ?? DBNull.Value;
            commande.Parameters.Add("@IdPreparateurDph", SqlDbType.Int).Value =
                (object?)dph ?? DBNull.Value;
            commande.Parameters.Add("@IdPreparateurLiquide", SqlDbType.Int).Value =
                (object?)liquide ?? DBNull.Value;

            await connexion.OpenAsync();
            var idCommande = await commande.ExecuteScalarAsync();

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

    private static int? IdSelectionne(ComboBox liste)
    {
        return liste.SelectedValue is int id ? id : null;
    }
}