USE [PrepOrder]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE [dbo].[PreleverLigneCommande]
	@idCommande INT,
	@idProduit INT,
	@idPreparateur INT
AS
BEGIN
	SET NOCOUNT ON;
	SET XACT_ABORT ON;

	DECLARE @idZone INT;
	DECLARE @quantite INT;
	DECLARE @quantitePreparee INT;
	DECLARE @idPreparation INT;
	DECLARE @stockPicking INT;
	DECLARE @quantiteRestante INT;
	DECLARE @idPalette INT;
	DECLARE @quantitePalette INT;
	DECLARE @quantiteAUtiliser INT;

	BEGIN TRY
		BEGIN TRANSACTION;

		SELECT @idPreparation = pr.idPreparation,
			   @idZone = p.idZone,
			   @quantite = l.quantite,
			   @quantitePreparee = l.quantitePreparee
		FROM dbo.Preparation AS pr WITH (UPDLOCK, HOLDLOCK)
		INNER JOIN dbo.LigneCommande AS l WITH (UPDLOCK, HOLDLOCK)
			ON l.idCommande = pr.idCommande
		INNER JOIN dbo.Produit AS p
			ON p.idProduit = l.idProduit
		   AND p.idZone = pr.idZone
		INNER JOIN dbo.Utilisateur AS u
			ON u.idUtilisateur = @idPreparateur
		   AND u.idRole = 3
		   AND u.actif = 1
		   AND u.idZone = p.idZone
		WHERE pr.idCommande = @idCommande
		  AND l.idProduit = @idProduit;

		IF @idPreparation IS NULL
		BEGIN
			THROW 51001, N'Le préparateur ne peut pas traiter cette préparation de zone ou le produit est introuvable.', 1;
		END;

		IF @quantitePreparee >= @quantite
		BEGIN
			COMMIT TRANSACTION;
			SELECT CAST(1 AS BIT) AS succes,
				   CAST(N'Ce produit est déjà entièrement préparé.' AS NVARCHAR(200)) AS message;
			RETURN;
		END;

		SELECT @stockPicking = COALESCE(SUM(pa.quantite), 0)
		FROM dbo.Palette AS pa WITH (UPDLOCK, HOLDLOCK)
		INNER JOIN dbo.Emplacement AS e WITH (UPDLOCK, HOLDLOCK)
			ON e.idEmplacement = pa.idEmplacement
		WHERE pa.idProduit = @idProduit
		  AND e.idZone = @idZone
		  AND e.etage = 0;

		SET @quantiteRestante = @quantite - @quantitePreparee;

		IF @stockPicking < @quantiteRestante
		BEGIN
			COMMIT TRANSACTION;
			SELECT CAST(0 AS BIT) AS succes,
				   CAST(N'Stock insuffisant en picking : quantité demandée ' AS NVARCHAR(200))
					   + CAST(@quantiteRestante AS NVARCHAR(20))
					   + N', quantité disponible '
					   + CAST(@stockPicking AS NVARCHAR(20))
					   + N'.' AS message;
			RETURN;
		END;

		DECLARE palettesCursor CURSOR LOCAL FAST_FORWARD FOR
			SELECT pa.idPalette,
				   pa.quantite
			FROM dbo.Palette AS pa WITH (UPDLOCK, HOLDLOCK)
			INNER JOIN dbo.Emplacement AS e WITH (UPDLOCK, HOLDLOCK)
				ON e.idEmplacement = pa.idEmplacement
			WHERE pa.idProduit = @idProduit
			  AND e.idZone = @idZone
			  AND e.etage = 0
			  AND pa.quantite > 0
			ORDER BY pa.idPalette;

		OPEN palettesCursor;
		FETCH NEXT FROM palettesCursor INTO @idPalette, @quantitePalette;

		WHILE @quantiteRestante > 0 AND @@FETCH_STATUS = 0
		BEGIN
			SET @quantiteAUtiliser = CASE
				WHEN @quantitePalette >= @quantiteRestante THEN @quantiteRestante
				ELSE @quantitePalette
			END;

			UPDATE dbo.Palette
			SET quantite = quantite - @quantiteAUtiliser
			WHERE idPalette = @idPalette;

			SET @quantiteRestante = @quantiteRestante - @quantiteAUtiliser;
			FETCH NEXT FROM palettesCursor INTO @idPalette, @quantitePalette;
		END;

		CLOSE palettesCursor;
		DEALLOCATE palettesCursor;

		IF @quantiteRestante > 0
		BEGIN
			THROW 51002, N'Le stock en picking a changé pendant le prélèvement. Réessayez.', 1;
		END;

		UPDATE dbo.Preparation
		SET dateDebut = COALESCE(dateDebut, SYSDATETIME()),
			statut = N'EnCours'
		WHERE idPreparation = @idPreparation
		  AND statut <> N'Terminee';

		UPDATE dbo.LigneCommande
		SET quantitePreparee = @quantite,
			statut = N'Preparee'
		WHERE idCommande = @idCommande
		  AND idProduit = @idProduit;

		COMMIT TRANSACTION;

		SELECT CAST(1 AS BIT) AS succes,
			   CAST(N'Produit prélevé : stock mis à jour et préparation enregistrée.' AS NVARCHAR(200)) AS message;
	END TRY
	BEGIN CATCH
		IF CURSOR_STATUS('local', 'palettesCursor') >= 0
		BEGIN
			CLOSE palettesCursor;
		END;

		IF CURSOR_STATUS('local', 'palettesCursor') > -3
		BEGIN
			DEALLOCATE palettesCursor;
		END;

		IF XACT_STATE() <> 0
		BEGIN
			ROLLBACK TRANSACTION;
		END;

		THROW;
	END CATCH;
END;
GO
