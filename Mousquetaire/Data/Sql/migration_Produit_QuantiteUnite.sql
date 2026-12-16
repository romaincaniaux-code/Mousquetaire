USE [PrepOrder]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

IF COL_LENGTH(N'dbo.Produit', N'quantite') IS NULL
BEGIN
	ALTER TABLE dbo.Produit ADD quantite DECIMAL(10, 3) NULL;
END;
GO

IF COL_LENGTH(N'dbo.Produit', N'unite') IS NULL
BEGIN
	ALTER TABLE dbo.Produit ADD unite NVARCHAR(20) NULL;
END;
GO

UPDATE p
SET p.libelle = produits.nouveauLibelle,
	p.quantite = produits.quantite,
	p.unite = produits.unite
FROM dbo.Produit AS p
INNER JOIN
(
	VALUES
		(N'Pates Spaghetti 500 g', N'Pates Spaghetti', CAST(500 AS DECIMAL(10, 3)), N'g'),
		(N'Riz Basmati 1 kg', N'Riz Basmati', CAST(1 AS DECIMAL(10, 3)), N'kg'),
		(N'The Vert x25', N'The Vert', CAST(25 AS DECIMAL(10, 3)), N'x'),
		(N'Deodorant Spray 150 ml', N'Deodorant Spray', CAST(150 AS DECIMAL(10, 3)), N'ml')
) AS produits(ancienLibelle, nouveauLibelle, quantite, unite)
	ON p.libelle = produits.ancienLibelle;
GO

UPDATE p
SET p.quantite = 1,
	p.unite = N'x'
FROM dbo.Produit AS p
WHERE p.quantite IS NULL
  AND p.libelle IN
  (
	  N'Ampoule LED E27',
	  N'Baume a Levres',
	  N'Brosse a Dents Souple',
	  N'Desodorisant WC',
	  N'Gants Menage Taille M'
  );
GO

;WITH Base AS
(
	SELECT p.idProduit,
		   p.libelle,
		   LTRIM(RTRIM(p.libelle)) AS texte
	FROM dbo.Produit AS p
	WHERE p.quantite IS NULL
), Token1 AS
(
	SELECT *,
		   RIGHT(texte, CHARINDEX(N' ', REVERSE(texte) + N' ') - 1) AS dernier
	FROM Base
), Prefix1 AS
(
	SELECT *,
		   CASE WHEN LEN(texte) > LEN(dernier)
				THEN LEFT(texte, LEN(texte) - LEN(dernier) - 1)
				ELSE N''
		   END AS avantDernier,
		   TRY_CONVERT(DECIMAL(10, 3), REPLACE(SUBSTRING(dernier, 2, 30), N',', N'.')) AS nombreX
	FROM Token1
), Token2 AS
(
	SELECT *,
		   RIGHT(avantDernier, CHARINDEX(N' ', REVERSE(avantDernier) + N' ') - 1) AS avantDernierToken
	FROM Prefix1
), Prefix2 AS
(
	SELECT *,
		   CASE WHEN LEN(avantDernier) > LEN(avantDernierToken)
				THEN LEFT(avantDernier, LEN(avantDernier) - LEN(avantDernierToken) - 1)
				ELSE N''
		   END AS avantToken2,
		   TRY_CONVERT(DECIMAL(10, 3), REPLACE(avantDernierToken, N',', N'.')) AS nombreAvantUnit
	FROM Token2
), Token3 AS
(
	SELECT *,
		   RIGHT(avantToken2, CHARINDEX(N' ', REVERSE(avantToken2) + N' ') - 1) AS tokenAvantNombre
	FROM Prefix2
), Prefix3 AS
(
	SELECT *,
		   CASE WHEN LEN(avantToken2) > LEN(tokenAvantNombre)
				THEN LEFT(avantToken2, LEN(avantToken2) - LEN(tokenAvantNombre) - 1)
				ELSE N''
		   END AS libelleCompose,
		   TRY_CONVERT(DECIMAL(10, 3), REPLACE(tokenAvantNombre, N',', N'.')) AS nombreCompose
	FROM Token3
), Parsed AS
(
	SELECT *,
		   CASE
			   WHEN LEFT(dernier, 1) = N'x'
				AND nombreX IS NOT NULL
				AND avantDernierToken IN (N'g', N'kg', N'ml', N'cl', N'L', N'm')
				AND nombreCompose IS NOT NULL THEN nombreCompose
			   WHEN LEFT(dernier, 1) = N'x' AND nombreX IS NOT NULL THEN nombreX
			   WHEN dernier IN (N'g', N'kg', N'ml', N'cl', N'L', N'm')
				AND nombreAvantUnit IS NOT NULL THEN nombreAvantUnit
		   END AS quantiteCalculee,
		   CASE
			   WHEN LEFT(dernier, 1) = N'x'
				AND nombreX IS NOT NULL
				AND avantDernierToken IN (N'g', N'kg', N'ml', N'cl', N'L', N'm')
				AND nombreCompose IS NOT NULL THEN avantDernierToken + N' ' + dernier
			   WHEN LEFT(dernier, 1) = N'x' AND nombreX IS NOT NULL THEN N'x'
			   WHEN dernier IN (N'g', N'kg', N'ml', N'cl', N'L', N'm')
				AND nombreAvantUnit IS NOT NULL THEN dernier
		   END AS uniteCalculee,
		   CASE
			   WHEN LEFT(dernier, 1) = N'x'
				AND nombreX IS NOT NULL
				AND avantDernierToken IN (N'g', N'kg', N'ml', N'cl', N'L', N'm')
				AND nombreCompose IS NOT NULL THEN libelleCompose
			   WHEN LEFT(dernier, 1) = N'x' AND nombreX IS NOT NULL THEN avantDernier
			   WHEN dernier IN (N'g', N'kg', N'ml', N'cl', N'L', N'm')
				AND nombreAvantUnit IS NOT NULL THEN avantToken2
		   END AS libelleCalcule
	FROM Prefix3
)
UPDATE p
SET p.libelle = parsed.libelleCalcule,
	p.quantite = parsed.quantiteCalculee,
	p.unite = parsed.uniteCalculee
FROM dbo.Produit AS p
INNER JOIN Parsed AS parsed ON parsed.idProduit = p.idProduit
WHERE p.quantite IS NULL
  AND parsed.quantiteCalculee IS NOT NULL;
GO
