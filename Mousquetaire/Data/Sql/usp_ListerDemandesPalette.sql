USE [PrepOrder]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE [dbo].[ListerDemandesPalette]
AS
BEGIN
	SET NOCOUNT ON;

	SELECT d.idDemande,
		   d.idProduit,
		   d.idEmplacement,
		   COALESCE(emplacementLibre.idEmplacement, CASE WHEN d.statut = N'Confirmee' THEN d.idEmplacement END) AS idEmplacementPicking,
		   COALESCE(emplacementLibre.code, CASE WHEN d.statut = N'Confirmee' THEN e.code END) AS emplacementPicking,
		   COALESCE(emplacementLibre.quantiteMaxPicking, CASE WHEN d.statut = N'Confirmee' THEN e.quantiteMaxPicking END) AS quantiteMaxPicking,
		   d.idPalette,
		   d.dateDemande,
		   CONCAT(u.prenom, N' ', u.nom) AS preparateur,
		   p.libelle AS produit,
		   z.libelle AS zone,
		   d.statut
	FROM dbo.DemandePalette AS d
	INNER JOIN dbo.Utilisateur AS u ON u.idUtilisateur = d.idPreparateur
	INNER JOIN dbo.Produit AS p ON p.idProduit = d.idProduit
	INNER JOIN dbo.Emplacement AS e ON e.idEmplacement = d.idEmplacement
	INNER JOIN dbo.Zone AS z ON z.idZone = e.idZone
	OUTER APPLY
	(
		SELECT TOP (1) eLibre.idEmplacement,
					  eLibre.code,
					  eLibre.quantiteMaxPicking
		FROM dbo.Emplacement AS eLibre
		WHERE d.statut IN (N'Demandee', N'EnCours')
		  AND eLibre.idZone = e.idZone
		  AND eLibre.etage = 0
		  AND
		  (
			  eLibre.idProduitPicking = d.idProduit
			  OR
			  (
				  eLibre.idProduitPicking IS NULL
				  AND NOT EXISTS
				  (
					  SELECT 1
					  FROM dbo.Emplacement AS emplacementAffecte
					  WHERE emplacementAffecte.idProduitPicking = d.idProduit
				  )
			  )
		  )
		  AND NOT EXISTS
		  (
			  SELECT 1
			  FROM dbo.Palette AS pa
			  WHERE pa.idEmplacement = eLibre.idEmplacement
				AND pa.idProduit <> d.idProduit
		  )
		  AND NOT EXISTS
		  (
			  SELECT 1
			  FROM dbo.DemandePalette AS autreDemande
			  WHERE autreDemande.idEmplacement = eLibre.idEmplacement
				AND autreDemande.idDemande <> d.idDemande
				AND autreDemande.statut IN (N'Demandee', N'EnCours')
		  )
		ORDER BY CASE WHEN eLibre.idEmplacement = d.idEmplacement THEN 0 ELSE 1 END,
				 CASE WHEN eLibre.idProduitPicking = d.idProduit THEN 0 ELSE 1 END,
				 eLibre.idEmplacement
	) AS emplacementLibre
	ORDER BY d.dateDemande DESC, d.idDemande DESC;
END;
GO
