USE [PrepOrder]
GO
SET ANSI_NULLS ON
SET QUOTED_IDENTIFIER ON
SET NOCOUNT ON
GO

IF COL_LENGTH(N'dbo.Emplacement', N'idProduitPicking') IS NULL
BEGIN
	ALTER TABLE dbo.Emplacement ADD idProduitPicking INT NULL;
END;

IF COL_LENGTH(N'dbo.Emplacement', N'quantiteMaxPicking') IS NULL
BEGIN
	ALTER TABLE dbo.Emplacement ADD quantiteMaxPicking INT NULL;
END;
GO

BEGIN TRY
	BEGIN TRANSACTION;

	IF EXISTS
	(
		SELECT affectations.idProduit
		FROM
		(
			SELECT e.idEmplacement, pa.idProduit
			FROM dbo.Palette AS pa
			INNER JOIN dbo.Emplacement AS e ON e.idEmplacement = pa.idEmplacement
			WHERE e.etage = 0
			  AND pa.quantite > 0

			UNION

			SELECT e.idEmplacement, d.idProduit
			FROM dbo.DemandePalette AS d
			INNER JOIN dbo.Emplacement AS e ON e.idEmplacement = d.idEmplacement
			WHERE e.etage = 0
			  AND d.statut IN (N'Demandee', N'EnCours')
		) AS affectations
		GROUP BY affectations.idProduit
		HAVING COUNT(DISTINCT affectations.idEmplacement) > 1
	)
	BEGIN
		THROW 51030, N'Plusieurs emplacements de picking sont utilisés pour un même produit. Consolidez les stocks avant la migration.', 1;
	END;

	IF EXISTS
	(
		SELECT affectations.idEmplacement
		FROM
		(
			SELECT e.idEmplacement, pa.idProduit
			FROM dbo.Palette AS pa
			INNER JOIN dbo.Emplacement AS e ON e.idEmplacement = pa.idEmplacement
			WHERE e.etage = 0
			  AND pa.quantite > 0

			UNION

			SELECT e.idEmplacement, d.idProduit
			FROM dbo.DemandePalette AS d
			INNER JOIN dbo.Emplacement AS e ON e.idEmplacement = d.idEmplacement
			WHERE e.etage = 0
			  AND d.statut IN (N'Demandee', N'EnCours')
		) AS affectations
		GROUP BY affectations.idEmplacement
		HAVING COUNT(DISTINCT affectations.idProduit) > 1
	)
	BEGIN
		THROW 51031, N'Un emplacement de picking contient plusieurs produits. Corrigez les affectations avant la migration.', 1;
	END;

	;WITH Affectations AS
	(
		SELECT e.idEmplacement, MIN(affectations.idProduit) AS idProduit
		FROM dbo.Emplacement AS e
		INNER JOIN
		(
			SELECT emplacement.idEmplacement, pa.idProduit
			FROM dbo.Palette AS pa
			INNER JOIN dbo.Emplacement AS emplacement ON emplacement.idEmplacement = pa.idEmplacement
			WHERE emplacement.etage = 0
			  AND pa.quantite > 0

			UNION

			SELECT emplacement.idEmplacement, d.idProduit
			FROM dbo.DemandePalette AS d
			INNER JOIN dbo.Emplacement AS emplacement ON emplacement.idEmplacement = d.idEmplacement
			WHERE emplacement.etage = 0
			  AND d.statut IN (N'Demandee', N'EnCours')
		) AS affectations ON affectations.idEmplacement = e.idEmplacement
		WHERE e.etage = 0
		GROUP BY e.idEmplacement
	)
	UPDATE e
	SET idProduitPicking = affectations.idProduit
	FROM dbo.Emplacement AS e
	INNER JOIN Affectations AS affectations ON affectations.idEmplacement = e.idEmplacement
	WHERE e.idProduitPicking IS NULL;

	UPDATE e
	SET quantiteMaxPicking = capacite.quantiteMax
	FROM dbo.Emplacement AS e
	CROSS APPLY
	(
		SELECT MAX(pa.quantite) AS quantiteMax
		FROM dbo.Palette AS pa
		INNER JOIN dbo.Emplacement AS hauteur ON hauteur.idEmplacement = pa.idEmplacement
		WHERE pa.idProduit = e.idProduitPicking
		  AND pa.quantite > 0
		  AND hauteur.etage > 0
	) AS capacite
	WHERE e.etage = 0
	  AND e.idProduitPicking IS NOT NULL
	  AND e.quantiteMaxPicking IS NULL
	  AND capacite.quantiteMax IS NOT NULL;

	IF NOT EXISTS
	(
		SELECT 1
		FROM sys.foreign_keys
		WHERE name = N'FK_Emplacement_ProduitPicking'
		  AND parent_object_id = OBJECT_ID(N'dbo.Emplacement')
	)
	BEGIN
		ALTER TABLE dbo.Emplacement WITH CHECK
		ADD CONSTRAINT FK_Emplacement_ProduitPicking
		FOREIGN KEY (idProduitPicking) REFERENCES dbo.Produit (idProduit);
	END;

	IF NOT EXISTS
	(
		SELECT 1
		FROM sys.check_constraints
		WHERE name = N'CK_Emplacement_QuantiteMaxPicking'
		  AND parent_object_id = OBJECT_ID(N'dbo.Emplacement')
	)
	BEGIN
		ALTER TABLE dbo.Emplacement WITH CHECK
		ADD CONSTRAINT CK_Emplacement_QuantiteMaxPicking
		CHECK (quantiteMaxPicking IS NULL OR quantiteMaxPicking > 0);
	END;

	IF NOT EXISTS
	(
		SELECT 1
		FROM sys.check_constraints
		WHERE name = N'CK_Emplacement_ProduitPickingCapacite'
		  AND parent_object_id = OBJECT_ID(N'dbo.Emplacement')
	)
	BEGIN
		ALTER TABLE dbo.Emplacement WITH CHECK
		ADD CONSTRAINT CK_Emplacement_ProduitPickingCapacite
		CHECK (idProduitPicking IS NOT NULL OR quantiteMaxPicking IS NULL);
	END;

	IF NOT EXISTS
	(
		SELECT 1
		FROM sys.indexes
		WHERE name = N'UX_Emplacement_ProduitPicking'
		  AND object_id = OBJECT_ID(N'dbo.Emplacement')
	)
	BEGIN
		CREATE UNIQUE INDEX UX_Emplacement_ProduitPicking
		ON dbo.Emplacement (idProduitPicking)
		WHERE idProduitPicking IS NOT NULL;
	END;

	COMMIT TRANSACTION;
END TRY
BEGIN CATCH
	IF XACT_STATE() <> 0
	BEGIN
		ROLLBACK TRANSACTION;
	END;

	THROW;
END CATCH;
GO
