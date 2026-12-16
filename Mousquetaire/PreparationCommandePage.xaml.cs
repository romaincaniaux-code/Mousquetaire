using Microsoft.Data.SqlClient;
using Mousquetaire.Class;
using Mousquetaire.Data;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Mousquetaire;

public partial class PreparationCommandePage : Page
{
    private readonly int idCommande;
    private readonly int? idZone;
    private readonly int? idPreparateur;

    public PreparationCommandePage(int idCommande, int? idZone, int? idPreparateur)
    {
        InitializeComponent();
        this.idCommande = idCommande;
        this.idZone = idZone;
        this.idPreparateur = idPreparateur;
        // Mise à jour du titre de la page avec l'identifiant de la commande (D4 -> Décimal de longueur 4 : 12 devient 0012)
        TitreText.Text = $"Préparation CMD-{idCommande:D4}";
        Loaded += PreparationCommandePage_Loaded;
    }

    private async void PreparationCommandePage_Loaded(object sender, RoutedEventArgs e)
    {
        await ChargerPreparationAsync();
    }

    private async Task<bool> ChargerPreparationAsync()
    {
        StatusText.Text = "Chargement de la préparation...";

        try
        {
            // Appel de la procédure stockée pour récupérer les lignes de commande et les palettes disponibles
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
                    Magasin = reader.GetString(reader.GetOrdinal("magasin")),
                    Zone = reader.GetString(reader.GetOrdinal("zone")),
                    Quantite = reader.GetInt32(reader.GetOrdinal("quantite")),
                    QuantitePreparee = reader.GetInt32(reader.GetOrdinal("quantitePreparee")),
                    QuantitePicking = reader.GetInt32(reader.GetOrdinal("quantitePicking")),
                    QuantiteMaxPicking = reader.IsDBNull(reader.GetOrdinal("quantiteMaxPicking"))
                        ? null
                        : reader.GetInt32(reader.GetOrdinal("quantiteMaxPicking")),
                    Emplacement = reader.GetString(reader.GetOrdinal("emplacement")),
                    StatutPreparation = reader.GetString(reader.GetOrdinal("statutPreparation"))
                },
                new SqlParameter("@idCommande", System.Data.SqlDbType.Int)
                {
                    Value = idCommande
                },
                new SqlParameter("@idZone", System.Data.SqlDbType.Int)
                {
                    Value = idZone.HasValue ? idZone.Value : DBNull.Value
                });

            IReadOnlyList<PaletteDisponible> palettes = await StoredProcedureExecutor.QueryListAsync(
                "dbo.ListerPalettesCommande",
                reader => new PaletteDisponible
                {
                    IdPalette = reader.GetInt32(reader.GetOrdinal("idPalette")),
                    Produit = reader.GetString(reader.GetOrdinal("produit")),
                    QuantiteProduit = reader.IsDBNull(reader.GetOrdinal("quantiteProduit"))
                        ? null
                        : reader.GetDecimal(reader.GetOrdinal("quantiteProduit")),
                    UniteProduit = reader.IsDBNull(reader.GetOrdinal("uniteProduit"))
                        ? string.Empty
                        : reader.GetString(reader.GetOrdinal("uniteProduit")),
                    Quantite = reader.GetInt32(reader.GetOrdinal("quantite")),
                    Emplacement = reader.GetString(reader.GetOrdinal("emplacement")),
                    Etage = reader.GetInt32(reader.GetOrdinal("etage"))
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
            PalettesPickingListView.ItemsSource = palettes
                .Where(palette => palette.Etage == 0)
                .ToList();
            PalettesEtagesListView.ItemsSource = palettes
                .Where(palette => palette.Etage > 0)
                .ToList();
            if (lignes.Count > 0)
            {
                TitreText.Text = $"Préparation CMD-{idCommande:D4} | {lignes[0].Magasin} | Zone {lignes[0].Zone}";
            }

            int quantiteTotale = lignes.Sum(ligne => ligne.Quantite);
            int quantitePreparee = lignes.Sum(ligne => ligne.QuantitePreparee);
            ProgressValue.Value = quantiteTotale == 0
                ? 0
                : quantitePreparee * 100.0 / quantiteTotale;
            ProgressText.Text = $"{quantitePreparee} / {quantiteTotale} unités préparées";

            string statut = lignes.Count == 0 ? "—" : FormaterStatut(lignes[0].StatutPreparation);
            StatutPreparationText.Text = statut;
            int palettesPicking = palettes.Count(palette => palette.Etage == 0);
            int palettesReserve = palettes.Count(palette => palette.Etage > 0);
            StatusText.Text = lignes.Count == 0
                ? "Aucun produit à préparer dans cette zone."
                : $"{lignes.Count} produit(s) · {palettesPicking} palette(s) en picking · {palettesReserve} palette(s) en réserve.";
            return true;
        }
        catch (SqlException ex)
        {
            StatusText.Text = $"Erreur SQL {ex.Number} : {ex.Message}";
            return false;
        }
    }

    private async void PreleverProduit_Click(object sender, RoutedEventArgs e)
    {
        // Vérification que l'événement provient d'un CheckBox et que la ligne de commande associée est valide
        if (sender is not CheckBox { DataContext: LigneCommandeDetail ligne, IsChecked: true } checkBox)
        {
            return;
        }

        checkBox.IsEnabled = false;
        string message;

        try
        {
            // Vérification que l'identifiant du préparateur connecté est disponible
            if (!idPreparateur.HasValue)
            {
                throw new InvalidOperationException("L’identifiant du préparateur connecté est indisponible.");
            }

            ResultatOperationPreparation? resultat = await StoredProcedureExecutor.QuerySingleAsync(
                "dbo.PreleverLigneCommande",
                reader => new ResultatOperationPreparation
                {
                    Succes = reader.GetBoolean(reader.GetOrdinal("succes")),
                    Message = reader.GetString(reader.GetOrdinal("message"))
                },
                new SqlParameter("@idCommande", System.Data.SqlDbType.Int)
                {
                    Value = idCommande
                },
                new SqlParameter("@idProduit", System.Data.SqlDbType.Int)
                {
                    Value = ligne.IdProduit
                },
                new SqlParameter("@idPreparateur", System.Data.SqlDbType.Int)
                {
                    Value = idPreparateur.Value
                });

            if (resultat is null)
            {
                throw new InvalidOperationException("La procédure de prélèvement n’a retourné aucun résultat.");
            }

            message = resultat.Message;
        }
        catch (SqlException ex)
        {
            message = $"Erreur SQL {ex.Number} : {ex.Message}";
        }
        catch (InvalidOperationException ex)
        {
            message = ex.Message;
        }

        bool chargementReussi = await ChargerPreparationAsync();
        if (chargementReussi)
        {
            StatusText.Text = message;
        }
    }

    // Gestionnaire d'événement pour le changement de taille du ListView, afin d'ajuster la largeur de la colonne flexible
    private void Tableau_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (sender is not ListView listView)
        {
            return;
        }
        // Utilisation de Dispatcher.BeginInvoke pour s'assurer que l'ajustement de la colonne se fait après le rendu du ListView
        Dispatcher.BeginInvoke(new Action(() => AjusterColonneFlexible(listView)), DispatcherPriority.Loaded);
    }

    // Ajuste la colonne principale pour qu'elle occupe l'espace restant dans le tableau.
    private void AjusterColonneFlexible(ListView listView)
    {
        if (listView.View is not GridView gridView)
        {
            return;
        }
        
        // La colonne Produit est flexible dans le tableau des produits ; la deuxième colonne l'est dans les tableaux de palettes.
        int colonneFlexible = ReferenceEquals(listView, ProduitsListView) ? 2 : 1;
        double largeurMinimum = colonneFlexible == 2 ? 180 : 115;
        if (gridView.Columns.Count <= colonneFlexible)
        {
            return;
        }
        
        // Utilise la largeur visible du contenu, sans compter la barre de défilement.
        ScrollViewer? scrollViewer = TrouverEnfantVisuel<ScrollViewer>(listView);
        double largeurDisponible = scrollViewer?.ViewportWidth ?? listView.ActualWidth;
        if (largeurDisponible <= 0)
        {
            return;
        }

        // Calcule l'espace déjà utilisé par toutes les autres colonnes.
        double largeurAutresColonnes = 0;
        for (int index = 0; index < gridView.Columns.Count; index++)
        {
            if (index != colonneFlexible)
            {
                largeurAutresColonnes += gridView.Columns[index].ActualWidth;
            }
        }

        // Garde une largeur minimale pour la colonne, même si le tableau est étroit.
        gridView.Columns[colonneFlexible].Width = Math.Max(largeurMinimum, largeurDisponible - largeurAutresColonnes);
    }

    // Recherche récursivement dans l'arbre visuel, car le ScrollViewer est créé par le modèle du ListView.
    private static T? TrouverEnfantVisuel<T>(DependencyObject parent) where T : DependencyObject
    {
        int nombreEnfants = VisualTreeHelper.GetChildrenCount(parent);
        for (int index = 0; index < nombreEnfants; index++)
        {
            DependencyObject enfant = VisualTreeHelper.GetChild(parent, index);
            if (enfant is T elementRecherche)
            {
                return elementRecherche;
            }

            T? descendant = TrouverEnfantVisuel<T>(enfant);
            if (descendant is not null)
            {
                return descendant;
            }
        }

        return null;
    }

    private static string FormaterStatut(string statut)
    {
        return statut switch
        {
            "AAssigner" or "Assignee" => "À préparer",
            "EnCours" => "En cours",
            "Terminee" => "Terminée",
            _ => statut
        };
    }

    private void Retour_Click(object sender, RoutedEventArgs e)
    {
        if (NavigationService?.CanGoBack == true)
        {
            NavigationService.GoBack();
        }
    }
}