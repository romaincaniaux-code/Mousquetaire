USE [PrepOrder]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE [dbo].[ListerPalettesEnHauteurProduit]
	@idProduit INT,
	@idDemande INT
AS
BEGIN
	SET NOCOUNT ON;

	SELECT pa.idPalette,
		   pa.quantite,
		   e.code AS emplacement,
		   e.etage
	FROM dbo.Palette AS pa
	INNER JOIN dbo.Emplacement AS e ON e.idEmplacement = pa.idEmplacement
	INNER JOIN dbo.Produit AS p ON p.idProduit = pa.idProduit
	WHERE pa.idProduit = @idProduit
	  AND pa.quantite > 0
	  AND e.etage > 0
	  AND e.idZone = p.idZone
	  AND NOT EXISTS
	  (
		  SELECT 1
		  FROM dbo.DemandePalette AS d
		  WHERE d.idPalette = pa.idPalette
			AND d.idDemande <> @idDemande
			AND d.statut IN (N'Demandee', N'EnCours')
	  )
	ORDER BY e.etage, e.code;
END;
GO
