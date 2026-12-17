-- DESTRUCTIVO: elimina HelpdeskDb y todos sus datos antes de crearla de nuevo.
USE [master];
GO

IF DB_ID(N'HelpdeskDb') IS NOT NULL
BEGIN
    ALTER DATABASE [HelpdeskDb] SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE [HelpdeskDb];
END;
GO

CREATE DATABASE [HelpdeskDb];
GO
