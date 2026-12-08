USE [PrepOrder]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE [dbo].[ListerEmplacementsRack]
	@idZone INT,
	@allee INT
AS
BEGIN
	SET NOCOUNT ON;

	WITH Niveaux AS
	(
		SELECT niveau.etage
		FROM (VALUES (0), (1), (2), (3)) AS niveau(etage)
	), Numeros AS
	(
		SELECT numero.numero
		FROM (VALUES (1), (2), (3), (4), (5), (6), (7), (8), (9), (10)) AS numero(numero)
	), Grille AS
	(
		SELECT niveaux.etage,
			   numeros.numero
		FROM Niveaux AS niveaux
		CROSS JOIN Numeros AS numeros
	)
	SELECT e.idEmplacement,
		   COALESCE(e.code, CONCAT(N'A', RIGHT(CONCAT(N'00', @allee), 2), N'_E', RIGHT(CONCAT(N'00', niveaux.etage), 2), N'_', RIGHT(CONCAT(N'00', numeros.numero), 2))) AS code,
		   @allee AS allee,
		   niveaux.etage,
		   numeros.numero,
		   COALESCE(pa.idProduit, e.idProduitPicking, demande.idProduit) AS idProduit,
		   p.libelle AS produit,
		   pa.idPalette,
		   pa.quantite,
		   e.quantiteMaxPicking,
		   demande.idDemande
	FROM Grille AS grille
	INNER JOIN Niveaux AS niveaux ON niveaux.etage = grille.etage
	INNER JOIN Numeros AS numeros ON numeros.numero = grille.numero
	LEFT JOIN dbo.Emplacement AS e
		ON e.idZone = @idZone
	   AND e.allee = @allee
	   AND e.etage = grille.etage
	   AND e.numero = grille.numero
	OUTER APPLY
	(
		SELECT TOP (1) pa.idPalette,
					  pa.idProduit,
					  pa.quantite
		FROM dbo.Palette AS pa
		WHERE pa.idEmplacement = e.idEmplacement
		ORDER BY CASE WHEN pa.quantite > 0 THEN 0 ELSE 1 END, pa.idPalette
	) AS pa
	OUTER APPLY
	(
		SELECT TOP (1) d.idDemande,
					  d.idProduit
		FROM dbo.DemandePalette AS d
		WHERE d.idEmplacement = e.idEmplacement
		  AND d.statut IN (N'Demandee', N'EnCours')
		ORDER BY d.dateDemande, d.idDemande
	) AS demande
	LEFT JOIN dbo.Produit AS p ON p.idProduit = COALESCE(pa.idProduit, e.idProduitPicking, demande.idProduit)
	ORDER BY niveaux.etage DESC, numeros.numero;
END;
GO
