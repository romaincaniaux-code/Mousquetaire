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
		   pa.quantite,
		   e.code AS emplacement
	FROM dbo.Palette AS pa
	INNER JOIN dbo.Produit AS p ON p.idProduit = pa.idProduit
	INNER JOIN dbo.Emplacement AS e ON e.idEmplacement = pa.idEmplacement
	WHERE e.etage > 0
	  AND (@idZone IS NULL OR e.idZone = @idZone)
	  AND EXISTS
	  (
		  SELECT 1
		  FROM dbo.LigneCommande AS l
		  INNER JOIN dbo.Produit AS pc ON pc.idProduit = l.idProduit
		  WHERE l.idCommande = @idCommande
			AND pc.idProduit = pa.idProduit
			AND pc.idZone = e.idZone
	  )
	ORDER BY p.libelle, e.etage, e.code;
END;
GO
