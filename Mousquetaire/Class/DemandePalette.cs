<<<<<<< HEAD
using System;
using System.Collections.Generic;

namespace Mousquetaire.Class;
=======
namespace Mousquetaire.Models;
>>>>>>> hotfix/ImportationCSV

public partial class DemandePalette
{
    public int IdDemande { get; set; }

    public string NumeroDemande => $"DEM-{IdDemande:D4}";

    public string Statut { get; set; } = null!;

    public string StatutAffichage => Statut switch
    {
        "Demandee" => "Demandée",
        "EnCours" => "En cours",
        "Confirmee" => "Confirmée",
        // _ -> Cas par défaut pour gérer les valeurs inattendues
        _ => "Inconnu"
    };

    public DateTime DateDemande { get; set; }

    public string Preparateur { get; set; } = string.Empty;

    public string Produit { get; set; } = string.Empty;

    public string Zone { get; set; } = string.Empty;

    public DateTime? DateConfirmation { get; set; }

    public int IdProduit { get; set; }

    public int IdPreparateur { get; set; }

    public int? IdCariste { get; set; }

    public int? IdPalette { get; set; }

    public int IdEmplacement { get; set; }

    public int? IdEmplacementPicking { get; set; }

    public string? EmplacementPicking { get; set; }

    public int? QuantiteMaxPicking { get; set; }

    public virtual Utilisateur? IdCaristeNavigation { get; set; }

    public virtual Emplacement IdEmplacementNavigation { get; set; } = null!;

    public virtual Palette? IdPaletteNavigation { get; set; }

    public virtual Utilisateur IdPreparateurNavigation { get; set; } = null!;

    public virtual Produit IdProduitNavigation { get; set; } = null!;
}