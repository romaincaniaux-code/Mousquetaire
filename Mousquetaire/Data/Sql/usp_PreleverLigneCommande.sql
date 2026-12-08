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
	DECLARE @idPreparation INT;
	DECLARE @quantite INT;
	DECLARE @quantitePreparee INT;
	DECLARE @stockPicking INT;
	DECLARE @quantiteAprelever INT;
	DECLARE @quantiteRestantePicking INT;
	DECLARE @quantiteRestante INT;
	DECLARE @idPalette INT;
	DECLARE @quantitePalette INT;
	DECLARE @quantiteAUtiliser INT;
	DECLARE @idEmplacementPicking INT;
	DECLARE @demandeActive BIT = 0;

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
		  AND e.etage = 0
		  AND e.idProduitPicking = @idProduit;

		SET @quantiteRestante = @quantite - @quantitePreparee;
		SET @quantiteAprelever = CASE
			WHEN @stockPicking < @quantiteRestante THEN @stockPicking
			ELSE @quantiteRestante
		END;
		SET @quantiteRestante = @quantiteRestante - @quantiteAprelever;
		SET @quantiteRestantePicking = @quantiteAprelever;

		IF @quantiteRestante > 0
		BEGIN
			IF EXISTS
			(
				SELECT 1
				FROM dbo.DemandePalette AS d WITH (UPDLOCK, HOLDLOCK)
				INNER JOIN dbo.Emplacement AS e ON e.idEmplacement = d.idEmplacement
				WHERE d.idProduit = @idProduit
				  AND e.idZone = @idZone
				  AND d.statut IN (N'Demandee', N'EnCours')
			)
			BEGIN
				SET @demandeActive = 1;
			END
			ELSE
			BEGIN
				SELECT TOP 1 @idEmplacementPicking = e.idEmplacement
				FROM dbo.Emplacement AS e WITH (UPDLOCK, HOLDLOCK)
				WHERE e.idZone = @idZone
				  AND e.etage = 0
				  AND
				  (
					  e.idProduitPicking = @idProduit
					  OR
					  (
						  e.idProduitPicking IS NULL
						  AND NOT EXISTS
						  (
							  SELECT 1
							  FROM dbo.Emplacement AS emplacementAffecte
							  WHERE emplacementAffecte.idProduitPicking = @idProduit
						  )
					  )
				  )
				  AND NOT EXISTS
				  (
					  SELECT 1
					  FROM dbo.Palette AS pa WITH (UPDLOCK, HOLDLOCK)
					  WHERE pa.idEmplacement = e.idEmplacement
						AND pa.idProduit <> @idProduit
				  )
				  AND NOT EXISTS
				  (
					  SELECT 1
					  FROM dbo.DemandePalette AS d WITH (UPDLOCK, HOLDLOCK)
					  WHERE d.idEmplacement = e.idEmplacement
						AND d.statut IN (N'Demandee', N'EnCours')
				  )
				ORDER BY CASE WHEN e.idProduitPicking = @idProduit THEN 0 ELSE 1 END,
						 e.idEmplacement;

				IF @idEmplacementPicking IS NULL
				BEGIN
					COMMIT TRANSACTION;
					SELECT CAST(0 AS BIT) AS succes,
						   CAST(N'Aucun emplacement libre en picking pour demander une palette.' AS NVARCHAR(200)) AS message;
					RETURN;
				END;

				UPDATE dbo.Emplacement
				SET idProduitPicking = @idProduit
				WHERE idEmplacement = @idEmplacementPicking
				  AND (idProduitPicking = @idProduit OR idProduitPicking IS NULL);

				IF @@ROWCOUNT <> 1
				BEGIN
					THROW 51003, N'L’emplacement de picking a été affecté à un autre produit. Réessayez.', 1;
				END;
			END;
		END;

		WHILE @quantiteRestantePicking > 0
		BEGIN
			SET @idPalette = NULL;

			SELECT TOP 1 @idPalette = pa.idPalette,
						 @quantitePalette = pa.quantite
			FROM dbo.Palette AS pa WITH (UPDLOCK, HOLDLOCK)
			INNER JOIN dbo.Emplacement AS e WITH (UPDLOCK, HOLDLOCK)
				ON e.idEmplacement = pa.idEmplacement
			WHERE pa.idProduit = @idProduit
			  AND e.idZone = @idZone
			  AND e.etage = 0
			  AND e.idProduitPicking = @idProduit
			  AND pa.quantite > 0
			ORDER BY pa.idPalette;

			IF @idPalette IS NULL
			BEGIN
				THROW 51002, N'Le stock en picking a changé pendant le prélèvement. Réessayez.', 1;
			END;

			SET @quantiteAUtiliser = CASE
				WHEN @quantitePalette >= @quantiteRestantePicking THEN @quantiteRestantePicking
				ELSE @quantitePalette
			END;

			UPDATE dbo.Palette
			SET quantite = quantite - @quantiteAUtiliser
			WHERE idPalette = @idPalette;

			SET @quantiteRestantePicking = @quantiteRestantePicking - @quantiteAUtiliser;
		END;

		IF @quantiteRestante > 0 AND @demandeActive = 0
		BEGIN
			INSERT INTO dbo.DemandePalette (statut, dateDemande, idProduit, idPreparateur, idEmplacement)
			VALUES (N'Demandee', SYSDATETIME(), @idProduit, @idPreparateur, @idEmplacementPicking);
		END;

		IF @stockPicking > 0
		BEGIN
			UPDATE dbo.Preparation
			SET dateDebut = COALESCE(dateDebut, SYSDATETIME()),
				statut = N'EnCours'
			WHERE idPreparation = @idPreparation
			  AND statut <> N'Terminee';

			UPDATE dbo.LigneCommande
			SET quantitePreparee = quantitePreparee + @quantiteAprelever,
				statut = CASE
					WHEN quantitePreparee + @quantiteAprelever >= quantite THEN N'Preparee'
					ELSE N'APreparer'
				END
			WHERE idCommande = @idCommande
			  AND idProduit = @idProduit;
		END;

		COMMIT TRANSACTION;

		SELECT CAST(1 AS BIT) AS succes,
			   CASE
				   WHEN @quantiteRestante = 0
					   THEN CONCAT(N'Produit entièrement préparé. ', @quantiteAprelever, N' unité(s) prélevée(s).')
				   WHEN @demandeActive = 1 AND @quantiteAprelever = 0
					   THEN N'Aucun stock disponible en picking. La demande de palette est en attente.'
				   WHEN @demandeActive = 1
					   THEN CONCAT(@quantiteAprelever, N' unité(s) prélevée(s). Une demande de palette est déjà en attente.')
				   ELSE CONCAT(@quantiteAprelever, N' unité(s) prélevée(s). Une demande de palette complète a été créée.')
			   END AS message;
	END TRY
	BEGIN CATCH
		IF XACT_STATE() <> 0
		BEGIN
			ROLLBACK TRANSACTION;
		END;

		THROW;
	END CATCH;
END;
GO
