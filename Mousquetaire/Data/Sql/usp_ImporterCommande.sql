USE [PrepOrder]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE [dbo].[ImporterCommande]
	@Lignes dbo.LigneImportCommande READONLY
AS
BEGIN
	SET NOCOUNT ON;
	SET XACT_ABORT ON;

	BEGIN TRY
		BEGIN TRANSACTION;

		IF NOT EXISTS (SELECT 1 FROM @Lignes)
			THROW 50001, N'Le CSV ne contient aucune ligne.', 1;

		IF EXISTS (SELECT 1 FROM @Lignes WHERE Quantite <= 0 OR Libelle = N'')
			THROW 50002, N'Un produit ou une quantité est invalide.', 1;

		IF EXISTS
		(
			SELECT 1
			FROM @Lignes AS l
			LEFT JOIN dbo.Zone AS z ON z.libelle = l.Zone
			WHERE z.idZone IS NULL
		)
			THROW 50003, N'Le CSV contient une zone inconnue.', 1;

		IF EXISTS
		(
			SELECT Libelle
			FROM @Lignes
			GROUP BY Libelle
			HAVING COUNT(DISTINCT Zone) > 1
		)
			THROW 50004, N'Un même produit est associé à plusieurs zones.', 1;

		IF EXISTS
		(
			SELECT 1
			FROM @Lignes AS l
			INNER JOIN dbo.Zone AS z ON z.libelle = l.Zone
			INNER JOIN dbo.Produit AS p ON p.libelle = l.Libelle
			WHERE p.idZone <> z.idZone
		)
			THROW 50005, N'La zone du CSV ne correspond pas à celle du produit en base.', 1;

		INSERT INTO dbo.Produit (libelle, idZone)
		SELECT DISTINCT l.Libelle, z.idZone
		FROM @Lignes AS l
		INNER JOIN dbo.Zone AS z ON z.libelle = l.Zone
		WHERE NOT EXISTS
		(
			SELECT 1
			FROM dbo.Produit AS p WITH (UPDLOCK, HOLDLOCK)
			WHERE p.libelle = l.Libelle
		);

		INSERT INTO dbo.Commande DEFAULT VALUES;
		DECLARE @IdCommande INT = CONVERT(INT, SCOPE_IDENTITY());

		INSERT INTO dbo.LigneCommande (idCommande, idProduit, quantite)
		SELECT @IdCommande, p.idProduit, SUM(l.Quantite)
		FROM @Lignes AS l
		INNER JOIN dbo.Produit AS p ON p.libelle = l.Libelle
		GROUP BY p.idProduit;

		INSERT INTO dbo.Preparation (statut, idCommande, idZone, idUtilisateur)
		SELECT N'AAssigner',
			   @IdCommande,
			   z.idZone,
			   NULL
		FROM
		(
			SELECT DISTINCT p.idZone
			FROM dbo.LigneCommande AS lc
			INNER JOIN dbo.Produit AS p ON p.idProduit = lc.idProduit
			WHERE lc.idCommande = @IdCommande
		) AS zones
		INNER JOIN dbo.Zone AS z ON z.idZone = zones.idZone;

		COMMIT TRANSACTION;
		SELECT @IdCommande AS IdCommande;
	END TRY
	BEGIN CATCH
		IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
		THROW;
	END CATCH;
END;
GO
