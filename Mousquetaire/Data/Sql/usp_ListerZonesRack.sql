USE [PrepOrder]
GO
SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

CREATE OR ALTER PROCEDURE [dbo].[ListerZonesRack]
AS
BEGIN
	SET NOCOUNT ON;

	SELECT z.idZone,
		   z.libelle
	FROM dbo.Zone AS z
	WHERE EXISTS
	(
		SELECT 1
		FROM dbo.Emplacement AS e
		WHERE e.idZone = z.idZone
	)
	ORDER BY z.libelle;
END;
GO
