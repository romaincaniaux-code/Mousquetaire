using System.Data;
using Microsoft.Data.SqlClient;
using Mousquetaire.Data;

namespace Mousquetaire.Services;

public sealed record OptionGestionUtilisateur(int Id, string Libelle);

public sealed record UtilisateurGestion(
    int IdUtilisateur,
    string Login,
    string Nom,
    string Prenom,
    bool Actif,
    int IdRole,
    string LibelleRole,
    int? IdZone,
    string? LibelleZone)
{
    public string NomComplet => $"{Prenom} {Nom}";
    public string LibelleStatut => Actif ? "Actif" : "Inactif";
}

public sealed class GestionUtilisateursService
{
    public Task<IReadOnlyList<UtilisateurGestion>> ListerUtilisateursAsync()
    {
        return StoredProcedureExecutor.QueryListAsync(
            "dbo.ListerUtilisateursGestion",
            reader => new UtilisateurGestion(
                reader.GetInt32(reader.GetOrdinal("idUtilisateur")),
                reader.GetString(reader.GetOrdinal("login")),
                reader.GetString(reader.GetOrdinal("nom")),
                reader.GetString(reader.GetOrdinal("prenom")),
                reader.GetBoolean(reader.GetOrdinal("actif")),
                reader.GetInt32(reader.GetOrdinal("idRole")),
                reader.GetString(reader.GetOrdinal("role")),
                reader.IsDBNull(reader.GetOrdinal("idZone")) ? null : reader.GetInt32(reader.GetOrdinal("idZone")),
                reader.IsDBNull(reader.GetOrdinal("zone")) ? null : reader.GetString(reader.GetOrdinal("zone"))));
    }

    public Task<IReadOnlyList<OptionGestionUtilisateur>> ListerRolesAsync()
    {
        return ListerOptionsAsync(
            "dbo.ListerRolesGestion",
            "idRole");
    }

    public Task<IReadOnlyList<OptionGestionUtilisateur>> ListerZonesAsync()
    {
        return ListerOptionsAsync(
            "dbo.ListerZonesGestion",
            "idZone");
    }

    public async Task<int> EnregistrerAsync(
        int? idUtilisateur,
        string login,
        string nom,
        string prenom,
        string motDePasse,
        int idRole,
        int? idZone)
    {
        await using SqlConnection connexion = new SqlConnection(DatabaseConfiguration.ConnectionString);
        await using SqlCommand commande = new SqlCommand("dbo.EnregistrerUtilisateurGestion", connexion)
        {
            CommandType = CommandType.StoredProcedure
        };

        commande.Parameters.Add("@idUtilisateur", SqlDbType.Int).Value = idUtilisateur.HasValue
            ? idUtilisateur.Value
            : DBNull.Value;
        commande.Parameters.Add("@login", SqlDbType.NVarChar, 50).Value = login;
        commande.Parameters.Add("@nom", SqlDbType.NVarChar, 100).Value = nom;
        commande.Parameters.Add("@prenom", SqlDbType.NVarChar, 100).Value = prenom;
        commande.Parameters.Add("@motDePasse", SqlDbType.NVarChar, 100).Value = string.IsNullOrEmpty(motDePasse)
            ? DBNull.Value
            : motDePasse;
        commande.Parameters.Add("@idRole", SqlDbType.Int).Value = idRole;
        commande.Parameters.Add("@idZone", SqlDbType.Int).Value = idZone.HasValue
            ? idZone.Value
            : DBNull.Value;

        await connexion.OpenAsync();
        object? resultat = await commande.ExecuteScalarAsync();
        if (resultat is null || resultat == DBNull.Value)
        {
            throw new InvalidOperationException("La procédure d’enregistrement n’a pas retourné l’identifiant du compte.");
        }

        return Convert.ToInt32(resultat);
    }

    public async Task SupprimerAsync(int idUtilisateur, int idResponsableConnecte)
    {
        await using SqlConnection connexion = new SqlConnection(DatabaseConfiguration.ConnectionString);
        await using SqlCommand commande = new SqlCommand("dbo.SupprimerUtilisateurGestion", connexion)
        {
            CommandType = CommandType.StoredProcedure
        };

        commande.Parameters.Add("@idUtilisateur", SqlDbType.Int).Value = idUtilisateur;
        commande.Parameters.Add("@idResponsableConnecte", SqlDbType.Int).Value = idResponsableConnecte;

        await connexion.OpenAsync();
        await commande.ExecuteNonQueryAsync();
    }

    private static Task<IReadOnlyList<OptionGestionUtilisateur>> ListerOptionsAsync(
        string nomProcedure,
        string nomColonneId)
    {
        return StoredProcedureExecutor.QueryListAsync(
            nomProcedure,
            reader => new OptionGestionUtilisateur(
                reader.GetInt32(reader.GetOrdinal(nomColonneId)),
                reader.GetString(reader.GetOrdinal("libelle"))));
    }
}
