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

SET NOCOUNT ON;
SET XACT_ABORT ON;

BEGIN TRY
    BEGIN TRANSACTION;

    INSERT dbo.Users (Id, Email, DisplayName, Subject)
    SELECT seed.Id, seed.Email, seed.DisplayName, seed.Subject
    FROM (VALUES
        (CONVERT(uniqueidentifier, '10000000-0000-0000-0000-000000000001'), N'demo-user@helpdesk.local', N'Demo User', N'demo-user'),
        (CONVERT(uniqueidentifier, '10000000-0000-0000-0000-000000000002'), N'ana.garcia@example.test', N'Ana García', N'soporte-ana'),
        (CONVERT(uniqueidentifier, '10000000-0000-0000-0000-000000000003'), N'luis.moreno@example.test', N'Luis Moreno', N'empleado-luis')
    ) AS seed(Id, Email, DisplayName, Subject)
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Users AS existing WHERE existing.Subject = seed.Subject
    );

    INSERT dbo.Tickets (Id, Title, Description, Priority, Status, CreatedAt, UpdatedAt, CreatedBy)
    SELECT seed.Id, seed.Title, seed.Description, seed.Priority, seed.Status,
           seed.CreatedAt, seed.UpdatedAt, creator.Id
    FROM (VALUES
        (CONVERT(uniqueidentifier, '20000000-0000-0000-0000-000000000001'), N'VPN se desconecta al iniciar sesión', N'La conexión VPN se interrumpe pocos minutos después de iniciar la jornada.', N'Critical', N'Open', CONVERT(datetimeoffset(3), '2026-12-15T08:30:00+00:00'), CONVERT(datetimeoffset(3), '2026-12-15T08:30:00+00:00'), N'empleado-luis'),
        (CONVERT(uniqueidentifier, '20000000-0000-0000-0000-000000000002'), N'No puedo acceder al correo', N'Outlook solicita la contraseña repetidamente desde esta mañana.', N'High', N'InProgress', CONVERT(datetimeoffset(3), '2026-12-14T10:15:00+00:00'), CONVERT(datetimeoffset(3), '2026-12-15T09:00:00+00:00'), N'demo-user'),
        (CONVERT(uniqueidentifier, '20000000-0000-0000-0000-000000000003'), N'Impresora sin conexión', N'La impresora del segundo piso aparece desconectada para todo el equipo.', N'Medium', N'Open', CONVERT(datetimeoffset(3), '2026-12-13T14:20:00+00:00'), CONVERT(datetimeoffset(3), '2026-12-13T14:20:00+00:00'), N'empleado-luis'),
        (CONVERT(uniqueidentifier, '20000000-0000-0000-0000-000000000004'), N'Instalar actualización de nómina', N'Solicito ayuda para instalar la actualización aprobada del sistema de nómina.', N'Low', N'Resolved', CONVERT(datetimeoffset(3), '2026-12-12T11:00:00+00:00'), CONVERT(datetimeoffset(3), '2026-12-13T16:45:00+00:00'), N'demo-user'),
        (CONVERT(uniqueidentifier, '20000000-0000-0000-0000-000000000005'), N'Acceso al recurso compartido', N'El equipo de ventas no puede abrir la carpeta compartida de clientes.', N'Medium', N'Closed', CONVERT(datetimeoffset(3), '2026-12-11T09:10:00+00:00'), CONVERT(datetimeoffset(3), '2026-12-12T13:30:00+00:00'), N'empleado-luis'),
        (CONVERT(uniqueidentifier, '20000000-0000-0000-0000-000000000006'), N'Equipo se reinicia solo', N'La estación de diseño se ha reiniciado inesperadamente tres veces hoy.', N'Critical', N'InProgress', CONVERT(datetimeoffset(3), '2026-12-10T08:05:00+00:00'), CONVERT(datetimeoffset(3), '2026-12-14T12:00:00+00:00'), N'empleado-luis'),
        (CONVERT(uniqueidentifier, '20000000-0000-0000-0000-000000000007'), N'Configurar segundo monitor', N'Necesito ayuda para conectar y configurar un segundo monitor en mi puesto.', N'Low', N'Open', CONVERT(datetimeoffset(3), '2026-12-09T15:40:00+00:00'), CONVERT(datetimeoffset(3), '2026-12-09T15:40:00+00:00'), N'demo-user'),
        (CONVERT(uniqueidentifier, '20000000-0000-0000-0000-000000000008'), N'Error al guardar informe', N'La aplicación muestra un error al guardar el informe mensual en PDF.', N'High', N'Resolved', CONVERT(datetimeoffset(3), '2026-12-08T10:25:00+00:00'), CONVERT(datetimeoffset(3), '2026-12-10T11:15:00+00:00'), N'empleado-luis'),
        (CONVERT(uniqueidentifier, '20000000-0000-0000-0000-000000000009'), N'Teléfono IP sin audio', N'El teléfono IP permite iniciar llamadas, pero no se escucha audio en ningún sentido.', N'Critical', N'Closed', CONVERT(datetimeoffset(3), '2026-12-07T07:50:00+00:00'), CONVERT(datetimeoffset(3), '2026-12-09T17:20:00+00:00'), N'demo-user'),
        (CONVERT(uniqueidentifier, '20000000-0000-0000-0000-000000000010'), N'Solicitud de acceso a proyecto', N'Solicito acceso de lectura al espacio compartido del proyecto Atlas.', N'Medium', N'InProgress', CONVERT(datetimeoffset(3), '2026-12-06T13:00:00+00:00'), CONVERT(datetimeoffset(3), '2026-12-08T09:35:00+00:00'), N'empleado-luis'),
        (CONVERT(uniqueidentifier, '20000000-0000-0000-0000-000000000011'), N'Wi-Fi lento en sala de reuniones', N'La conexión inalámbrica es muy lenta en la sala de reuniones del ala norte.', N'High', N'Open', CONVERT(datetimeoffset(3), '2026-12-05T12:10:00+00:00'), CONVERT(datetimeoffset(3), '2026-12-05T12:10:00+00:00'), N'demo-user'),
        (CONVERT(uniqueidentifier, '20000000-0000-0000-0000-000000000012'), N'Actualizar navegador corporativo', N'El navegador corporativo quedó desactualizado y algunos portales no cargan.', N'Medium', N'Resolved', CONVERT(datetimeoffset(3), '2026-12-04T09:45:00+00:00'), CONVERT(datetimeoffset(3), '2026-12-06T10:00:00+00:00'), N'empleado-luis')
    ) AS seed(Id, Title, Description, Priority, Status, CreatedAt, UpdatedAt, CreatedBySubject)
    INNER JOIN dbo.Users AS creator ON creator.Subject = seed.CreatedBySubject
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Tickets AS existing WHERE existing.Id = seed.Id
    );

    INSERT dbo.Comments (Id, TicketId, CommentText, CreatedAt, CreatedBy)
    SELECT seed.Id, seed.TicketId, seed.CommentText, seed.CreatedAt, creator.Id
    FROM (VALUES
        (CONVERT(uniqueidentifier, '30000000-0000-0000-0000-000000000001'), CONVERT(uniqueidentifier, '20000000-0000-0000-0000-000000000001'), N'Estamos revisando los registros de conexión.', CONVERT(datetimeoffset(3), '2026-12-15T09:00:00+00:00'), N'soporte-ana'),
        (CONVERT(uniqueidentifier, '30000000-0000-0000-0000-000000000002'), CONVERT(uniqueidentifier, '20000000-0000-0000-0000-000000000002'), N'Renovamos las credenciales; por favor, vuelve a probar.', CONVERT(datetimeoffset(3), '2026-12-15T09:10:00+00:00'), N'soporte-ana'),
        (CONVERT(uniqueidentifier, '30000000-0000-0000-0000-000000000003'), CONVERT(uniqueidentifier, '20000000-0000-0000-0000-000000000004'), N'La actualización quedó instalada correctamente.', CONVERT(datetimeoffset(3), '2026-12-13T16:45:00+00:00'), N'demo-user'),
        (CONVERT(uniqueidentifier, '30000000-0000-0000-0000-000000000004'), CONVERT(uniqueidentifier, '20000000-0000-0000-0000-000000000006'), N'Estamos ejecutando un diagnóstico de hardware.', CONVERT(datetimeoffset(3), '2026-12-14T12:05:00+00:00'), N'soporte-ana'),
        (CONVERT(uniqueidentifier, '30000000-0000-0000-0000-000000000005'), CONVERT(uniqueidentifier, '20000000-0000-0000-0000-000000000008'), N'Se corrigió el formato y el informe ya se guarda.', CONVERT(datetimeoffset(3), '2026-12-10T11:15:00+00:00'), N'demo-user'),
        (CONVERT(uniqueidentifier, '30000000-0000-0000-0000-000000000006'), CONVERT(uniqueidentifier, '20000000-0000-0000-0000-000000000010'), N'El acceso está pendiente de aprobación del responsable.', CONVERT(datetimeoffset(3), '2026-12-08T09:35:00+00:00'), N'soporte-ana')
    ) AS seed(Id, TicketId, CommentText, CreatedAt, CreatedBySubject)
    INNER JOIN dbo.Users AS creator ON creator.Subject = seed.CreatedBySubject
    WHERE NOT EXISTS (
        SELECT 1 FROM dbo.Comments AS existing WHERE existing.Id = seed.Id
    );

    COMMIT TRANSACTION;
    PRINT N'Seed de prueba procesado correctamente.';
END TRY
BEGIN CATCH
    IF @@TRANCOUNT > 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
