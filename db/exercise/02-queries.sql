USE [HelpdeskDbExercise];
GO

SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
GO

-- Parámetros de muestra. El consumidor debe escapar ~, %, _, [ en ese orden y
-- añadir % al final antes de ejecutar la consulta de búsqueda.
DECLARE @Status nvarchar(12) = NULL;
DECLARE @Priority nvarchar(10) = NULL;
DECLARE @Page int = 1;
DECLARE @PageSize int = 10;
DECLARE @Offset int = (@Page - 1) * @PageSize;
DECLARE @Pattern nvarchar(401) = N'network%';
DECLARE @Days int = 7;

-- Listado paginado, creador y total de comentarios, incluyendo tickets sin comentarios.
SELECT t.Id, t.Title, t.Priority, t.Status, t.CreatedAt, u.DisplayName AS CreatedBy,
       COUNT(c.Id) AS CommentCount
FROM dbo.Tickets AS t
JOIN dbo.Users AS u ON u.Id = t.CreatedBy
LEFT JOIN dbo.Comments AS c ON c.TicketId = t.Id
WHERE (@Status IS NULL OR t.Status = @Status)
  AND (@Priority IS NULL OR t.Priority = @Priority)
GROUP BY t.Id, t.Title, t.Priority, t.Status, t.CreatedAt, u.DisplayName
ORDER BY t.CreatedAt DESC, t.Id DESC
OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;


-- Top 5 usuarios por tickets creados en el último mes.
SELECT TOP (5) u.Id, u.DisplayName, COUNT_BIG(*) AS TicketCount
FROM dbo.Users AS u
JOIN dbo.Tickets AS t ON t.CreatedBy = u.Id
WHERE t.CreatedAt >= DATEADD(MONTH, -1, SYSUTCDATETIME())
GROUP BY u.Id, u.DisplayName
ORDER BY COUNT_BIG(*) DESC, u.Id;

-- Búsqueda insensible a mayúsculas por prefijo en título o descripción.
SELECT t.Id, t.Title, t.Description, t.Priority, t.Status, t.CreatedAt
FROM dbo.Tickets AS t
WHERE t.Title LIKE @Pattern ESCAPE N'~'
   OR t.DescriptionPrefix LIKE @Pattern ESCAPE N'~'
ORDER BY t.CreatedAt DESC, t.Id DESC;

-- Tickets vencidos: creados hace más de X días y todavía no cerrados.
SELECT t.Id, t.Title, t.Status, t.CreatedAt
FROM dbo.Tickets AS t
WHERE t.CreatedAt < DATEADD(DAY, -@Days, SYSUTCDATETIME())
  AND t.Status <> N'Closed'
ORDER BY t.CreatedAt, t.Id;
GO
