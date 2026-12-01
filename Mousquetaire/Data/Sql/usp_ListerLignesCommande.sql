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
		   m.libelle AS magasin,
		   z.libelle AS zone,
		   l.quantite,
		   l.quantitePreparee,
		   l.statut AS statutLigne,
		   COALESCE(emplacement.code, N'') AS emplacement,
		   stock.quantitePicking,
		   pr.statut AS statutPreparation
	FROM dbo.LigneCommande AS l
	INNER JOIN dbo.Produit AS p ON p.idProduit = l.idProduit
	INNER JOIN dbo.Preparation AS pr
		ON pr.idCommande = l.idCommande
	   AND pr.idZone = p.idZone
	INNER JOIN dbo.Zone AS z ON z.idZone = p.idZone
	INNER JOIN dbo.Commande AS c ON c.idCommande = l.idCommande
	INNER JOIN dbo.Magasin AS m ON m.idMagasin = c.idMagasin
	OUTER APPLY
	(
		SELECT TOP (1) e.code
		FROM dbo.Palette AS pa
		INNER JOIN dbo.Emplacement AS e ON e.idEmplacement = pa.idEmplacement
		WHERE pa.idProduit = p.idProduit
		  AND e.etage = 0
		ORDER BY pa.idPalette
	) AS emplacement
	OUTER APPLY
	(
		SELECT COALESCE(SUM(pa.quantite), 0) AS quantitePicking
		FROM dbo.Palette AS pa
		INNER JOIN dbo.Emplacement AS e ON e.idEmplacement = pa.idEmplacement
		WHERE pa.idProduit = p.idProduit
		  AND e.idZone = p.idZone
		  AND e.etage = 0
	) AS stock
	WHERE l.idCommande = @idCommande
	  AND (@idZone IS NULL OR p.idZone = @idZone)
	ORDER BY p.libelle;
END;
GO
