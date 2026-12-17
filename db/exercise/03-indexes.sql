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

CREATE INDEX IX_ExerciseTickets_Title
    ON dbo.Tickets(Title);
GO

CREATE INDEX IX_ExerciseTickets_DescriptionPrefix
    ON dbo.Tickets(DescriptionPrefix);
GO

/*
Los dos índices hacen indexables los predicados de prefijo sobre el título y la
descripción. Medir con datos representativos: comparar plan de ejecución real,
SET STATISTICS IO, TIME ON y estadísticas actualizadas antes y después.
Un predicado LIKE '%texto%' o una función sobre la columna puede forzar un scan.
El optimizador aún puede preferir un scan si el prefijo devuelve muchas filas.
*/
