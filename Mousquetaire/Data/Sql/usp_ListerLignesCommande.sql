USE [PrepOrder]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE [dbo].[ListerLignesCommande]
	@idCommande INT,
	@idZone INT = NULL
AS
BEGIN
	SET NOCOUNT ON;

	SELECT l.idProduit,
		   p.libelle AS produit,
		   p.quantite AS quantiteProduit,
		   p.unite AS uniteProduit,
		   m.libelle AS magasin,
		   z.libelle AS zone,
		   l.quantite,
		   l.quantitePreparee,
		   l.statut AS statutLigne,
		   COALESCE(
			   (SELECT TOP 1 e.code
				FROM dbo.Emplacement AS e
				WHERE e.idProduitPicking = p.idProduit
				  AND e.etage = 0),
			   N'') AS emplacement,
		   (SELECT COALESCE(SUM(pa.quantite), 0)
			FROM dbo.Palette AS pa
			INNER JOIN dbo.Emplacement AS e ON e.idEmplacement = pa.idEmplacement
			WHERE pa.idProduit = p.idProduit
			  AND e.idZone = p.idZone
			  AND e.idProduitPicking = p.idProduit
			  AND e.etage = 0) AS quantitePicking,
		   (SELECT e.quantiteMaxPicking
			FROM dbo.Emplacement AS e
			WHERE e.idProduitPicking = p.idProduit
			  AND e.etage = 0) AS quantiteMaxPicking,
		   pr.statut AS statutPreparation
	FROM dbo.LigneCommande AS l
	INNER JOIN dbo.Produit AS p ON p.idProduit = l.idProduit
	INNER JOIN dbo.Preparation AS pr
		ON pr.idCommande = l.idCommande
	   AND pr.idZone = p.idZone
	INNER JOIN dbo.Zone AS z ON z.idZone = p.idZone
	INNER JOIN dbo.Commande AS c ON c.idCommande = l.idCommande
	INNER JOIN dbo.Magasin AS m ON m.idMagasin = c.idMagasin
	WHERE l.idCommande = @idCommande
	  AND (@idZone IS NULL OR p.idZone = @idZone)
	ORDER BY p.libelle;
END;
GO
