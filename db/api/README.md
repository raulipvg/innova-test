# Base de datos de la API

Requiere SQL Server Express LocalDB (`MSSQLLocalDB`) en Windows, o una instancia SQL Server configurada manualmente.

Desde SQL Server Management Studio (SSMS) o SQL Server Object Explorer, ejecuta en este orden:

1. `00-create-database.sql`
2. `01-schema.sql`
3. Opcional: `02-seed.sql` para insertar 3 usuarios, 12 tickets (todos los estados y prioridades) y 6 comentarios. Incluye el usuario `demo-user` del token local. Se puede ejecutar varias veces; no elimina ni modifica registros existentes.

`00-create-database.sql` **es destructivo**: elimina `HelpdeskDb` y todos sus datos antes de crearla de nuevo. Haz un backup antes si necesitas conservar algo. `01-schema.sql` crea `Users`, `Tickets` y `Comments`, con `CreatedBy` como GUID y FK a `Users.Id`.

Luego configura `ConnectionStrings__Helpdesk` si no usas LocalDB e inicia la API; la aplicación **no crea ni modifica** el esquema al arrancar. Para cambios posteriores que deban conservar datos, agrega scripts versionados y respalda la base antes de aplicarlos.

La búsqueda usa un prefijo literal escapado y parametrizado (`LIKE @pattern ESCAPE '~'`, con el `%` al final), que puede aprovechar índices. La columna calculada `DescriptionPrefix` acota el índice sobre el inicio de la descripción.
