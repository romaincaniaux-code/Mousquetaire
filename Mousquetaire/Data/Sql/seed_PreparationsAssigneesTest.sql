USE [PrepOrder]
GO
SET NOCOUNT ON
GO

;WITH PreparationsAAttribuer AS
(
	SELECT pr.idPreparation,
		   u.idUtilisateur,
		   ROW_NUMBER() OVER
		   (
			   PARTITION BY pr.idZone
			   ORDER BY pr.idPreparation
		   ) AS numeroDansZone
	FROM dbo.Preparation AS pr
	INNER JOIN dbo.Utilisateur AS u
		ON u.idZone = pr.idZone
	   AND u.idRole = 3
	   AND u.actif = 1
	WHERE pr.idUtilisateur IS NULL
)
UPDATE pr
SET pr.idUtilisateur = pa.idUtilisateur,
	pr.statut = N'Assignee'
FROM dbo.Preparation AS pr
INNER JOIN PreparationsAAttribuer AS pa
	ON pa.idPreparation = pr.idPreparation
WHERE pa.numeroDansZone <= 5;
GO

SELECT pr.idPreparation,
	   pr.idCommande,
	   z.libelle AS zone,
	   u.prenom + N' ' + u.nom AS preparateur,
	   pr.statut
FROM dbo.Preparation AS pr
INNER JOIN dbo.Utilisateur AS u ON u.idUtilisateur = pr.idUtilisateur
INNER JOIN dbo.Zone AS z ON z.idZone = pr.idZone
WHERE u.idRole = 3
  AND u.actif = 1
  AND pr.statut = N'Assignee'
ORDER BY z.libelle, pr.idPreparation;
GO
