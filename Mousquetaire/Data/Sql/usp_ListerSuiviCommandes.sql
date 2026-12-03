USE [PrepOrder]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE [dbo].[ListerSuiviCommandes]
	@statut    NVARCHAR(20) = NULL,
	@idMagasin INT          = NULL,
	@idZone    INT          = NULL
AS
BEGIN
	SET NOCOUNT ON;

	SELECT c.idCommande,
		   c.dateImport,
		   c.statut AS statutCommande,
		   m.idMagasin,
		   m.libelle AS magasin,
		   m.adresse AS adresseMagasin,
		   pr.idPreparation,
		   pr.statut AS statutPreparation,
		   pr.dateDebut,
		   pr.dateFin,
		   z.idZone,
		   z.libelle AS zone,
		   t.nbLignes,
		   t.quantite,
		   t.quantitePreparee,
		   t.nbProblemes
	FROM dbo.Commande AS c
	INNER JOIN dbo.Magasin AS m ON m.idMagasin = c.idMagasin
	INNER JOIN dbo.Preparation AS pr ON pr.idCommande = c.idCommande
	INNER JOIN dbo.Zone AS z ON z.idZone = pr.idZone
	INNER JOIN
	(
		SELECT l.idCommande,
			   p.idZone,
			   COUNT(*) AS nbLignes,
			   SUM(l.quantite) AS quantite,
			   SUM(l.quantitePreparee) AS quantitePreparee,
			   SUM(CASE WHEN l.statut IN (N'Manquante', N'Endommagee') THEN 1 ELSE 0 END) AS nbProblemes
		FROM dbo.LigneCommande AS l
		INNER JOIN dbo.Produit AS p ON p.idProduit = l.idProduit
		GROUP BY l.idCommande, p.idZone
	) AS t ON t.idCommande = c.idCommande
		 AND t.idZone = pr.idZone
	WHERE (@statut IS NULL OR c.statut = @statut)
	  AND (@idMagasin IS NULL OR c.idMagasin = @idMagasin)
	  AND (@idZone IS NULL OR pr.idZone = @idZone)
	ORDER BY c.dateImport DESC, c.idCommande, z.libelle;
END;
GO
