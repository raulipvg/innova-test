# Helpdesk — Examen Técnico Innova

Aplicación de tickets de soporte con API REST en ASP.NET Core 8, cliente React y SQL Server. El [PRD](docs/PRD.md) resume alcance, reglas, criterios y entregables.

## Requisitos locales

- Windows con SQL Server Express LocalDB (`MSSQLLocalDB`), SSMS o Visual Studio SQL Server Object Explorer.
- SDK .NET compatible con `net8.0` y runtime ASP.NET Core 8.
- Node.js `24.24.0` y npm; se fija la versión en `frontend/.nvmrc`.

## Preparar y ejecutar

### 1. Base de datos

Desde SSMS u Object Explorer, ejecuta estos scripts en orden:

1. `db/api/00-create-database.sql`
2. `db/api/01-schema.sql`
3. Opcional: `db/api/02-seed.sql` para cargar datos de prueba: 3 usuarios, 12 tickets con todos los estados y prioridades, y 6 comentarios. Incluye `demo-user`, correspondiente al token local. Se puede repetir sin borrar ni modificar registros existentes.

`00-create-database.sql` **elimina y vuelve a crear** `HelpdeskDb`, incluyendo todos sus datos. Haz un backup antes si necesitas conservarlos. La aplicación no crea ni cambia el esquema al iniciar. Para usar otra conexión, configura `ConnectionStrings__Helpdesk`; el valor predeterminado está en `backend/src/Helpdesk.Api/appsettings.json`.

### 2. API

Desde PowerShell:

```powershell
cd backend
dotnet restore
dotnet run --project src/Helpdesk.Api --launch-profile http
```

La API escucha en `http://localhost:5080`; Swagger está en `http://localhost:5080/swagger`.

En desarrollo, React adjunta automáticamente el JWT fijo de `frontend/src/auth/accessToken.ts`. Para probar desde Swagger o PowerShell, copia de ese archivo el valor `developmentToken`. El token y su clave son públicos, solo de prueba y solo se validan cuando la API corre en `Development`; el JWT tiene una vigencia de un mes desde su emisión y el token actual vence el 16 de enero de 2027. Debe regenerarse manualmente al expirar.

### 3. Frontend

Con Node `24.24.0`, desde otra terminal:

```powershell
cd frontend
npm ci
npm run dev
```

Vite estará en `http://localhost:5173` y reenviará `/api` a `http://localhost:5080`. Para verificar:

```powershell
npm run lint
npm run build
```

No hay entrada manual ni persistencia del token. En producción, el JWT de prueba no se envía ni se incluye en el bundle; la API usa la autoridad externa configurada.

## Verificación backend

Las pruebas de integración crean una base temporal `HelpdeskTests_<guid>` en LocalDB, separada de `HelpdeskDb`, y la eliminan al terminar. Desde `backend/`:

```powershell
dotnet test Helpdesk.sln
```

Si se ejecuta en otra plataforma, configura una instancia de SQL Server LocalDB compatible o adapta la factoría de pruebas para una base de pruebas dedicada.

## Endpoints principales

Todas las rutas requieren `Authorization: Bearer <access-token>`.

| Método | Ruta | Uso |
| --- | --- | --- |
| `GET` | `/api/tickets?status=&priority=&q=&page=1&pageSize=10` | Listado filtrado y paginado. `q` busca por prefijo en título o descripción. |
| `GET` | `/api/tickets/{id}` | Detalle. |
| `POST` | `/api/tickets` | Crear `{ "title": "...", "description": "...", "priority": "High" }`. |
| `PUT` | `/api/tickets/{id}` | Actualizar título, descripción y prioridad. |
| `PATCH` | `/api/tickets/{id}/status` | Avanzar `{ "status": "InProgress" }` al siguiente estado válido. |
| `GET` | `/api/tickets/{id}/comments` | Listar comentarios. |
| `POST` | `/api/tickets/{id}/comments` | Crear `{ "text": "..." }`. |


Los errores de validación usan `400` y `ValidationProblemDetails` con claves `camelCase`; un GUID inválido devuelve `400`, mientras que un GUID válido sin ticket devuelve `404`. Las transiciones inválidas o concurrentes devuelven `409`.

## Base de datos y análisis

- `db/api/`: esquema de persistencia usado por la API.
- `db/exercise/`: base separada `HelpdeskDbExercise`, DDL, consultas de entrega e índices propuestos. Ejecuta el esquema y las consultas en SSMS según su README.
- [Caso de logística — Sprint de dos semanas](docs/Caso%20de%20An%C3%A1lisis.md#d-sprint-de-dos-semanas): demostrar en pruebas el registro, consulta, asignación y cambio de estado de incidencias con autorización por rol y auditoría. La revisión del portal Java se limita a lectura; la integración con terceros depende de la capacidad del equipo y de disponer de credenciales y permisos.
- `docs/backend-decisions.md` y `docs/frontend-notes.md`: notas de decisiones y entrega.

## Estructura

```text
backend/  API, capas Domain/Application/Infrastructure y pruebas
frontend/ React, rutas y consumo de la API
db/       Scripts SQL separados para la API y el ejercicio relacional
docs/     PRD, estándares de arquitectura y entregables de análisis
```
