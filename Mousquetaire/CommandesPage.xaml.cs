using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using Microsoft.Data.SqlClient;
using Mousquetaire.Data;
using Mousquetaire.Models;

namespace Mousquetaire;

public partial class CommandesPage : Page
{
    private readonly int? idZone;

    public CommandesPage(int? idZone = null, bool estResponsable = false)
    {
        InitializeComponent();
        this.idZone = idZone;

        if (!estResponsable)
        {
            CommandesGridView.Columns.Remove(PreparateurColumn);
            CommandesGridView.Columns.Remove(StatutGlobalColumn);
        }

        Loaded += CommandesPage_Loaded;
    }

    private async void CommandesPage_Loaded(object sender, RoutedEventArgs e)
    {
        StatusText.Text = "Chargement des commandes...";
        StatusText.Visibility = Visibility.Visible;

        try
        {
            var commandes = await StoredProcedureExecutor.QueryListAsync(
                "dbo.ListerSuiviCommandes",
                reader =>
                {
                    var quantite = reader.GetInt32(reader.GetOrdinal("quantite"));
                    var quantitePreparee = reader.GetInt32(reader.GetOrdinal("quantitePreparee"));
                    var statutCommande = FormaterStatut(
                        reader.GetString(reader.GetOrdinal("statutCommande")));
                    var statutPreparation = FormaterStatut(
                        reader.GetString(reader.GetOrdinal("statutPreparation")));
                    var avancement = quantite == 0
                        ? 0
                        : Math.Round((double)quantitePreparee / quantite * 100);

                    return new CommandeSuivi
                    {
                        IdCommande = reader.GetInt32(reader.GetOrdinal("idCommande")),
                        Zone = reader.GetString(reader.GetOrdinal("zone")),
                        Preparateur = reader.GetString(reader.GetOrdinal("preparateur")),
                        Avancement = string.Create(
                            CultureInfo.CurrentCulture,
                            $"{avancement:0}% ({quantitePreparee}/{quantite})"),
                        StatutZone = statutPreparation,
                        StatutGlobal = statutCommande,
                        Magasin = reader.GetString(reader.GetOrdinal("magasin"))
                    };
                },
                new SqlParameter("@statut", System.Data.SqlDbType.NVarChar, 20)
                {
                    Value = DBNull.Value
                },
                new SqlParameter("@idMagasin", System.Data.SqlDbType.Int)
                {
                    Value = DBNull.Value
                },
                new SqlParameter("@idZone", System.Data.SqlDbType.Int)
                {
                    Value = idZone.HasValue ? idZone.Value : DBNull.Value
                });

            CommandesListView.ItemsSource = commandes;
            StatusText.Text = commandes.Count == 0
                ? "Aucune commande à afficher."
                : $"{commandes.Count} commande(s) affichée(s).";
        }
        catch (SqlException ex)
        {
            StatusText.Text = $"Erreur SQL {ex.Number} : {ex.Message}";
        }
    }

    private static string FormaterStatut(string statut)
    {
        return statut switch
        {
            "EnCours" => "En cours",
            "Importee" => "Importée",
            "Terminee" => "Terminée",
            var valeur => valeur
        };
    }
}
