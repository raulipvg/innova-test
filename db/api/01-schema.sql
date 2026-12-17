USE [HelpdeskDb];
GO

SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET QUOTED_IDENTIFIER ON;
SET NUMERIC_ROUNDABORT OFF;
GO

IF OBJECT_ID(N'dbo.Users', N'U') IS NOT NULL
   OR OBJECT_ID(N'dbo.Tickets', N'U') IS NOT NULL
   OR OBJECT_ID(N'dbo.Comments', N'U') IS NOT NULL
    THROW 50001, 'HelpdeskDb ya contiene parte del esquema. Ejecuta primero 00-create-database.sql.', 1;
GO

CREATE TABLE dbo.Users
(
    Id uniqueidentifier NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    Email nvarchar(320) NULL,
    DisplayName nvarchar(120) NULL,
    Subject nvarchar(256) COLLATE Latin1_General_100_BIN2 NOT NULL
);
GO

CREATE UNIQUE INDEX UX_Users_Subject ON dbo.Users(Subject);
GO

CREATE TABLE dbo.Tickets
(
    Id uniqueidentifier NOT NULL CONSTRAINT PK_Tickets PRIMARY KEY,
    Title nvarchar(120) COLLATE Latin1_General_100_CI_AS NOT NULL,
    Description nvarchar(2000) COLLATE Latin1_General_100_CI_AS NOT NULL,
    DescriptionPrefix AS CONVERT(nvarchar(200), LEFT(Description, 200)) COLLATE Latin1_General_100_CI_AS PERSISTED,
    Priority nvarchar(10) NOT NULL,
    Status nvarchar(12) NOT NULL,
    CreatedAt datetimeoffset(3) NOT NULL,
    UpdatedAt datetimeoffset(3) NOT NULL,
    CreatedBy uniqueidentifier NOT NULL,
    CONSTRAINT FK_Tickets_Users_CreatedBy FOREIGN KEY (CreatedBy) REFERENCES dbo.Users(Id),
    CONSTRAINT CK_Tickets_Title_Length CHECK (LEN(LTRIM(RTRIM(Title))) BETWEEN 5 AND 120),
    CONSTRAINT CK_Tickets_Description_Length CHECK (LEN(LTRIM(RTRIM(Description))) BETWEEN 10 AND 2000),
    CONSTRAINT CK_Tickets_Priority CHECK (Priority IN (N'Low', N'Medium', N'High', N'Critical')),
    CONSTRAINT CK_Tickets_Status CHECK (Status IN (N'Open', N'InProgress', N'Resolved', N'Closed'))
);
GO

CREATE TABLE dbo.Comments
(
    Id uniqueidentifier NOT NULL CONSTRAINT PK_Comments PRIMARY KEY,
    TicketId uniqueidentifier NOT NULL,
    CommentText nvarchar(1000) NOT NULL,
    CreatedAt datetimeoffset(3) NOT NULL,
    CreatedBy uniqueidentifier NOT NULL,
    CONSTRAINT FK_Comments_Tickets FOREIGN KEY (TicketId) REFERENCES dbo.Tickets(Id),
    CONSTRAINT FK_Comments_Users_CreatedBy FOREIGN KEY (CreatedBy) REFERENCES dbo.Users(Id),
    CONSTRAINT CK_Comments_Text_Length CHECK (LEN(LTRIM(RTRIM(CommentText))) BETWEEN 2 AND 1000)
);
GO

CREATE INDEX IX_Tickets_Title ON dbo.Tickets(Title);
CREATE INDEX IX_Tickets_DescriptionPrefix ON dbo.Tickets(DescriptionPrefix);
CREATE INDEX IX_Comments_TicketId_CreatedAt_Id ON dbo.Comments(TicketId, CreatedAt, Id);
GO
