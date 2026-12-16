USE [PrepOrder]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE [dbo].[ConfirmerDemandePalette]
	@idDemande INT,
	@idPalette INT,
	@idCariste INT,
	@idEmplacementDestination INT
AS
BEGIN
	SET NOCOUNT ON;
	SET XACT_ABORT ON;

	DECLARE @idProduit INT;
	DECLARE @statut NVARCHAR(40);
	DECLARE @idProduitPalette INT;
	DECLARE @quantitePalette INT;
	DECLARE @idEmplacementSource INT;
	DECLARE @zoneSource INT;
	DECLARE @etageSource INT;
	DECLARE @zoneDestination INT;
	DECLARE @etageDestination INT;
	DECLARE @idProduitAffecte INT;
	DECLARE @quantiteMaxPicking INT;
	DECLARE @idPalettePicking INT;
	DECLARE @quantitePicking INT;
	DECLARE @idProduitPalettePicking INT;
	DECLARE @idPaletteDemande INT;

	BEGIN TRY
		BEGIN TRANSACTION;

		SELECT @idProduit = d.idProduit,
			   @statut = d.statut,
			   @idPaletteDemande = d.idPalette
		FROM dbo.DemandePalette AS d WITH (UPDLOCK, HOLDLOCK)
		WHERE d.idDemande = @idDemande;

		IF @idProduit IS NULL
		BEGIN
			THROW 51011, N'La demande sélectionnée est introuvable.', 1;
		END;

		IF @statut NOT IN (N'Demandee', N'EnCours')
		BEGIN
			THROW 51012, N'Cette demande n’est plus en attente de confirmation.', 1;
		END;

		IF @idPaletteDemande IS NOT NULL AND @idPaletteDemande <> @idPalette
		BEGIN
			THROW 51013, N'La demande est déjà associée à une autre palette.', 1;
		END;

		IF NOT EXISTS
		(
			SELECT 1
			FROM dbo.Utilisateur AS u WITH (UPDLOCK, HOLDLOCK)
			WHERE u.idUtilisateur = @idCariste
			  AND u.idRole = 2
			  AND u.actif = 1
		)
		BEGIN
			THROW 51014, N'L’utilisateur connecté n’est pas un cariste actif.', 1;
		END;

		SELECT @idProduitPalette = pa.idProduit,
			   @quantitePalette = pa.quantite,
			   @idEmplacementSource = pa.idEmplacement,
			   @zoneSource = e.idZone,
			   @etageSource = e.etage
		FROM dbo.Palette AS pa WITH (UPDLOCK, HOLDLOCK)
		INNER JOIN dbo.Emplacement AS e WITH (UPDLOCK, HOLDLOCK)
			ON e.idEmplacement = pa.idEmplacement
		WHERE pa.idPalette = @idPalette
		  AND pa.quantite > 0;

		IF @idProduitPalette IS NULL
		   OR @idProduitPalette <> @idProduit
		   OR @etageSource <= 0
		BEGIN
			THROW 51015, N'La palette choisie n’est plus disponible en hauteur pour ce produit.', 1;
		END;

		SELECT @zoneDestination = e.idZone,
			   @etageDestination = e.etage,
			   @idProduitAffecte = e.idProduitPicking,
			   @quantiteMaxPicking = e.quantiteMaxPicking
		FROM dbo.Emplacement AS e WITH (UPDLOCK, HOLDLOCK)
		WHERE e.idEmplacement = @idEmplacementDestination;

		IF @zoneDestination IS NULL
		   OR @zoneDestination <> @zoneSource
		   OR @etageDestination <> 0
		   OR (@idProduitAffecte IS NOT NULL AND @idProduitAffecte <> @idProduit)
		BEGIN
			THROW 51016, N'L’emplacement de destination n’est pas réservé à ce produit dans cette zone de picking.', 1;
		END;

		IF @quantiteMaxPicking IS NOT NULL AND @quantitePalette > @quantiteMaxPicking
		BEGIN
			THROW 51021, N'La palette dépasse la capacité maximale de cet emplacement de picking.', 1;
		END;

		IF EXISTS
		(
			SELECT 1
			FROM dbo.DemandePalette AS d WITH (UPDLOCK, HOLDLOCK)
			WHERE d.idPalette = @idPalette
			  AND d.idDemande <> @idDemande
			  AND d.statut IN (N'Demandee', N'EnCours')
		)
		BEGIN
			THROW 51019, N'Cette palette est déjà réservée à une autre demande.', 1;
		END;

		IF EXISTS
		(
			SELECT 1
			FROM dbo.DemandePalette AS d WITH (UPDLOCK, HOLDLOCK)
			WHERE d.idEmplacement = @idEmplacementDestination
			  AND d.idDemande <> @idDemande
			  AND d.statut IN (N'Demandee', N'EnCours')
		)
		BEGIN
			THROW 51020, N'L’emplacement de picking est déjà réservé à une autre demande.', 1;
		END;

		SELECT @idPalettePicking = pa.idPalette,
			   @quantitePicking = pa.quantite,
			   @idProduitPalettePicking = pa.idProduit
		FROM dbo.Palette AS pa WITH (UPDLOCK, HOLDLOCK)
		WHERE pa.idEmplacement = @idEmplacementDestination;

		IF COALESCE(@quantitePicking, 0) > 0
		BEGIN
			THROW 51017, N'L’emplacement de picking demandé contient encore du stock.', 1;
		END;

		IF @idPalettePicking IS NOT NULL AND @idProduitPalettePicking <> @idProduit
		BEGIN
			THROW 51016, N'La palette vide présente à cet emplacement appartient à un autre produit.', 1;
		END;

		IF @idPalettePicking IS NOT NULL
		BEGIN
			UPDATE dbo.Palette
			SET quantite = @quantitePalette
			WHERE idPalette = @idPalettePicking
			  AND quantite = 0
			  AND idProduit = @idProduit;

			IF @@ROWCOUNT <> 1
			BEGIN
				THROW 51018, N'La palette vide a changé pendant le réapprovisionnement. Actualisez la liste.', 1;
			END;

			UPDATE dbo.Palette
			SET quantite = 0
			WHERE idPalette = @idPalette
			  AND idEmplacement = @idEmplacementSource
			  AND quantite = @quantitePalette;
		END
		ELSE
		BEGIN
			UPDATE dbo.Palette
			SET idEmplacement = @idEmplacementDestination
			WHERE idPalette = @idPalette
			  AND idEmplacement = @idEmplacementSource
			  AND quantite = @quantitePalette;
		END;

		IF @@ROWCOUNT <> 1
		BEGIN
			THROW 51018, N'La palette a été déplacée par une autre opération. Actualisez la liste.', 1;
		END;

		UPDATE dbo.Emplacement
		SET idProduitPicking = @idProduit,
			quantiteMaxPicking = COALESCE(quantiteMaxPicking, @quantitePalette)
		WHERE idEmplacement = @idEmplacementDestination
		  AND (idProduitPicking = @idProduit OR idProduitPicking IS NULL);

		IF @@ROWCOUNT <> 1
		BEGIN
			THROW 51016, N'L’emplacement de picking a été affecté à un autre produit.', 1;
		END;

		UPDATE dbo.DemandePalette
		SET idEmplacement = @idEmplacementDestination,
			idPalette = COALESCE(@idPalettePicking, @idPalette),
			idCariste = @idCariste,
			statut = N'Confirmee',
			dateConfirmation = SYSDATETIME()
		WHERE idDemande = @idDemande;

		COMMIT TRANSACTION;

		SELECT CAST(1 AS BIT) AS succes,
			   CAST(N'Palette complète déplacée en picking et demande confirmée.' AS NVARCHAR(200)) AS message;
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
