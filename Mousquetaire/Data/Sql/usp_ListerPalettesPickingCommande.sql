USE [PrepOrder]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE [dbo].[ListerPalettesPickingCommande]
	@idCommande INT,
	@idZone INT = NULL
AS
BEGIN
	SET NOCOUNT ON;

	SELECT pa.idPalette,
		   p.libelle AS produit,
		   p.quantite AS quantiteProduit,
		   p.unite AS uniteProduit,
		   pa.quantite,
		   e.code AS emplacement
	FROM dbo.Palette AS pa
	INNER JOIN dbo.Produit AS p ON p.idProduit = pa.idProduit
	INNER JOIN dbo.Emplacement AS e ON e.idEmplacement = pa.idEmplacement
	WHERE pa.quantite > 0
	  AND e.etage > 0
	  AND (@idZone IS NULL OR e.idZone = @idZone)
	  AND EXISTS
	  (
		  SELECT 1
		  FROM dbo.LigneCommande AS l
		  WHERE l.idCommande = @idCommande
			AND l.idProduit = pa.idProduit
	  )
	  AND p.idZone = e.idZone
	ORDER BY p.libelle, e.etage, e.code;
END;
GO
