USE [PrepOrder]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE [dbo].[ListerUtilisateursGestion]
AS
BEGIN
	SET NOCOUNT ON;

	SELECT u.idUtilisateur,
		   u.login,
		   u.nom,
		   u.prenom,
		   u.actif,
		   u.idRole,
		   r.libelle AS role,
		   u.idZone,
		   z.libelle AS zone
	FROM dbo.Utilisateur AS u
	INNER JOIN dbo.Role AS r ON r.idRole = u.idRole
	LEFT JOIN dbo.Zone AS z ON z.idZone = u.idZone
	ORDER BY u.nom, u.prenom, u.login;
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[ListerRolesGestion]
AS
BEGIN
	SET NOCOUNT ON;

	SELECT idRole, libelle
	FROM dbo.Role
	ORDER BY idRole;
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[ListerZonesGestion]
AS
BEGIN
	SET NOCOUNT ON;

	SELECT idZone, libelle
	FROM dbo.Zone
	ORDER BY libelle;
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[EnregistrerUtilisateurGestion]
	@idUtilisateur INT = NULL,
	@login NVARCHAR(50),
	@nom NVARCHAR(100),
	@prenom NVARCHAR(100),
	@motDePasse NVARCHAR(100) = NULL,
	@idRole INT,
	@idZone INT = NULL
AS
BEGIN
	SET NOCOUNT ON;
	SET XACT_ABORT ON;

	SET @login = LTRIM(RTRIM(@login));
	SET @nom = LTRIM(RTRIM(@nom));
	SET @prenom = LTRIM(RTRIM(@prenom));

	IF @login = N'' OR @nom = N'' OR @prenom = N''
		THROW 52001, N'Le nom, le prénom et l’identifiant sont obligatoires.', 1;

	IF NOT EXISTS (SELECT 1 FROM dbo.Role WHERE idRole = @idRole)
		THROW 52002, N'Le rôle sélectionné est introuvable.', 1;

	IF @idRole = 3 AND (@idZone IS NULL OR NOT EXISTS (SELECT 1 FROM dbo.Zone WHERE idZone = @idZone))
		THROW 52003, N'Un préparateur doit être affecté à une zone valide.', 1;

	IF @idRole <> 3
		SET @idZone = NULL;

	IF @idUtilisateur IS NULL AND NULLIF(LTRIM(RTRIM(@motDePasse)), N'') IS NULL
		THROW 52004, N'Un mot de passe est obligatoire pour créer un compte.', 1;

	BEGIN TRY
		BEGIN TRANSACTION;

		IF EXISTS
		(
			SELECT 1
			FROM dbo.Utilisateur WITH (UPDLOCK, HOLDLOCK)
			WHERE login = @login
			  AND (@idUtilisateur IS NULL OR idUtilisateur <> @idUtilisateur)
		)
			THROW 52005, N'Cet identifiant est déjà utilisé.', 1;

		IF @idUtilisateur IS NULL
		BEGIN
			DECLARE @selNouveau UNIQUEIDENTIFIER = NEWID();

			INSERT INTO dbo.Utilisateur
				(login, motDePasseHash, sel, nom, prenom, actif, dateCreation, idRole, idZone)
			VALUES
				(@login,
				 HASHBYTES('SHA2_256', CONCAT(CAST(@selNouveau AS NVARCHAR(36)), @motDePasse)),
				 @selNouveau,
				 @nom,
				 @prenom,
				 1,
				 SYSUTCDATETIME(),
				 @idRole,
				 @idZone);

			SET @idUtilisateur = CONVERT(INT, SCOPE_IDENTITY());
		END
		ELSE
		BEGIN
			IF NOT EXISTS (SELECT 1 FROM dbo.Utilisateur WITH (UPDLOCK, HOLDLOCK) WHERE idUtilisateur = @idUtilisateur)
				THROW 52006, N'Le compte à modifier est introuvable.', 1;

			IF NULLIF(@motDePasse, N'') IS NULL
			BEGIN
				UPDATE dbo.Utilisateur
				SET login = @login,
					nom = @nom,
					prenom = @prenom,
					idRole = @idRole,
					idZone = @idZone
				WHERE idUtilisateur = @idUtilisateur;
			END
			ELSE
			BEGIN
				DECLARE @nouveauSel UNIQUEIDENTIFIER = NEWID();
				UPDATE dbo.Utilisateur
				SET login = @login,
					nom = @nom,
					prenom = @prenom,
					idRole = @idRole,
					idZone = @idZone,
					sel = @nouveauSel,
					motDePasseHash = HASHBYTES('SHA2_256', CONCAT(CAST(@nouveauSel AS NVARCHAR(36)), @motDePasse))
				WHERE idUtilisateur = @idUtilisateur;
			END;
		END;

		COMMIT TRANSACTION;
		SELECT @idUtilisateur AS idUtilisateur;
	END TRY
	BEGIN CATCH
		IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
		THROW;
	END CATCH;
END;
GO

CREATE OR ALTER PROCEDURE [dbo].[SupprimerUtilisateurGestion]
	@idUtilisateur INT,
	@idResponsableConnecte INT
AS
BEGIN
	SET NOCOUNT ON;
	SET XACT_ABORT ON;

	IF @idUtilisateur = @idResponsableConnecte
		THROW 52007, N'Le responsable connecté ne peut pas supprimer son propre compte.', 1;

	BEGIN TRY
		BEGIN TRANSACTION;

		IF NOT EXISTS (SELECT 1 FROM dbo.Utilisateur WITH (UPDLOCK, HOLDLOCK) WHERE idUtilisateur = @idUtilisateur)
			THROW 52008, N'Le compte à supprimer est introuvable.', 1;

		IF EXISTS
		(
			SELECT 1
			FROM dbo.Utilisateur AS cible
			WHERE cible.idUtilisateur = @idUtilisateur
			  AND cible.idRole = 1
			  AND cible.actif = 1
			  AND (SELECT COUNT(*)
				   FROM dbo.Utilisateur WITH (UPDLOCK, HOLDLOCK)
				   WHERE idRole = 1 AND actif = 1) <= 1
		)
			THROW 52009, N'Impossible de supprimer le dernier compte responsable actif.', 1;

		IF EXISTS
		(
			SELECT 1
			FROM dbo.DemandePalette
			WHERE idPreparateur = @idUtilisateur OR idCariste = @idUtilisateur
		)
			THROW 52010, N'Ce compte est associé à des demandes de palettes conservées dans l’historique et ne peut pas être supprimé.', 1;

		UPDATE dbo.Preparation
		SET idUtilisateur = NULL
		WHERE idUtilisateur = @idUtilisateur;

		DELETE FROM dbo.Utilisateur
		WHERE idUtilisateur = @idUtilisateur;

		COMMIT TRANSACTION;
	END TRY
	BEGIN CATCH
		IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
		THROW;
	END CATCH;
END;
GO
