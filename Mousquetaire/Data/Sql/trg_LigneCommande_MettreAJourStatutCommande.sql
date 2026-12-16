USE [PrepOrder]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER TRIGGER [dbo].[trg_LigneCommande_MettreAJourStatutCommande]
ON [dbo].[LigneCommande]
AFTER INSERT, UPDATE, DELETE
AS
BEGIN
	SET NOCOUNT ON;

	;WITH CommandesModifiees AS
	(
		SELECT idCommande FROM inserted
		UNION
		SELECT idCommande FROM deleted
	),
	AvancementParZone AS
	(
		SELECT l.idCommande,
			   p.idZone,
			   SUM(l.quantite) AS quantiteTotale,
			   SUM(l.quantitePreparee) AS quantitePreparee
		FROM dbo.LigneCommande AS l
		INNER JOIN dbo.Produit AS p ON p.idProduit = l.idProduit
		INNER JOIN CommandesModifiees AS cm ON cm.idCommande = l.idCommande
		GROUP BY l.idCommande, p.idZone
	)
	UPDATE pr
	SET pr.statut = CASE
		WHEN az.quantiteTotale IS NULL OR az.quantitePreparee = 0 THEN N'AAssigner'
		WHEN az.quantitePreparee >= az.quantiteTotale THEN N'Terminee'
		ELSE N'EnCours'
	END,
	pr.dateFin = CASE
		WHEN az.quantiteTotale IS NOT NULL AND az.quantitePreparee >= az.quantiteTotale
			THEN COALESCE(pr.dateFin, SYSDATETIME())
		ELSE NULL
	END
	FROM dbo.Preparation AS pr
	INNER JOIN CommandesModifiees AS cm ON cm.idCommande = pr.idCommande
	LEFT JOIN AvancementParZone AS az
		ON az.idCommande = pr.idCommande
	   AND az.idZone = pr.idZone
	WHERE pr.statut <> CASE
		WHEN az.quantiteTotale IS NULL OR az.quantitePreparee = 0 THEN N'AAssigner'
		WHEN az.quantitePreparee >= az.quantiteTotale THEN N'Terminee'
		ELSE N'EnCours'
	END
	OR (az.quantiteTotale IS NOT NULL
		AND az.quantitePreparee >= az.quantiteTotale
		AND pr.dateFin IS NULL)
	OR ((az.quantiteTotale IS NULL OR az.quantitePreparee < az.quantiteTotale)
		AND pr.dateFin IS NOT NULL);

	;WITH CommandesModifiees AS
	(
		SELECT idCommande FROM inserted
		UNION
		SELECT idCommande FROM deleted
	),
	AvancementParCommande AS
	(
		SELECT l.idCommande,
			   SUM(l.quantite) AS quantiteTotale,
			   SUM(l.quantitePreparee) AS quantitePreparee
		FROM dbo.LigneCommande AS l
		INNER JOIN CommandesModifiees AS cm ON cm.idCommande = l.idCommande
		GROUP BY l.idCommande
	)
	UPDATE c
	SET c.statut = CASE
		WHEN ac.quantiteTotale IS NULL OR ac.quantitePreparee = 0 THEN N'Importee'
		WHEN ac.quantitePreparee >= ac.quantiteTotale THEN N'Terminee'
		ELSE N'EnCours'
	END
	FROM dbo.Commande AS c
	INNER JOIN CommandesModifiees AS cm ON cm.idCommande = c.idCommande
	LEFT JOIN AvancementParCommande AS ac ON ac.idCommande = c.idCommande
	WHERE c.statut <> CASE
		WHEN ac.quantiteTotale IS NULL OR ac.quantitePreparee = 0 THEN N'Importee'
		WHEN ac.quantitePreparee >= ac.quantiteTotale THEN N'Terminee'
		ELSE N'EnCours'
	END;
END;
GO
