# Caso de análisis — Gestión de incidencias logísticas

## A. Requisitos y preguntas

### Requisitos

1. **RF:** un operador puede registrar una incidencia asociada a una entrega fallida, con motivo, descripción, prioridad y referencias de la entrega.
2. **RF:** un supervisor puede consultar y filtrar incidencias, asignar responsables y avanzar sus estados mediante transiciones autorizadas.
3. **RF:** el sistema conserva quién creó, asignó y modificó una incidencia, qué cambió y cuándo; el historial no se puede alterar desde la API de operación.
4. **RF:** una API versionada sirve al portal web y a consumidores terceros; las credenciales y permisos se delimitan por consumidor.
5. **RNF:** la plataforma soporta picos de 10.000 incidencias al día; el volumen y las latencias objetivo se confirman con métricas y pruebas de carga.
6. **RNF:** autenticación y autorización por rol se aplican en el servidor, con validación de entradas y denegación por defecto.
7. **RNF:** servicios emiten logs estructurados, métricas, trazas correlacionadas y alertas sobre fallos y latencia.

### Supuestos y preguntas abiertas

1. ¿Qué campos y reglas definen una incidencia y cómo se identifica de forma única la entrega?
2. ¿Qué proveedor de identidad emite tokens y qué roles existen? ¿Puede un usuario pertenecer a varios centros o regiones?
3. ¿Quién puede reasignar, cancelar, reabrir o cerrar una incidencia y qué motivos deben quedar auditados?
4. ¿Qué versiones de Java y del portal existen, y qué esquema, endpoints, documentación o acceso de lectura están disponibles?
5. ¿La integración se consume mediante una API, una réplica de lectura, archivos o una base compartida? ¿Qué límites y SLA tiene?
6. ¿Qué significa el pico de 10.000 al día: eventos creados o solicitudes concurrentes? ¿Cuáles son las latencias y disponibilidad objetivo?
7. ¿Cuánto tiempo se conserva el historial y qué requisitos legales aplican a datos personales y evidencias?
8. ¿Qué política de reintentos, idempotencia y respuesta ante mensajes duplicados necesitan los sistemas terceros?

## B. Propuesta técnica

```mermaid
flowchart LR
    Operator[Operador / supervisor] --> Web[Portal web]
    ThirdParty[Consumidores terceros] --> Gateway[API Gateway]
    Web --> Gateway
    Gateway --> API[API .NET modular]
    API --> Identity[Proveedor de identidad]
    API --> DB[(SQL Server)]
    API --> Audit[(Historial append-only)]
    API --> Queue[Cola de integración]
    Queue --> Adapter[Adaptador de solo lectura]
    Adapter --> Legacy[Portal legado Java]
    API --> Telemetry[Logs · métricas · trazas]
    Web --> API
```

- **Aplicación:** empezar con un monolito modular .NET: `Incidents`, `Assignments`, `Audit` e `Integrations`. Controllers delegan casos de uso; Domain aplica reglas; Infrastructure contiene SQL, proveedor de identidad y adaptadores. Frontend web consume una API versionada y no duplica autorización.
- **Persistencia:** SQL Server como fuente de verdad relacional. Índices para las consultas de bandeja acordadas; paginación y consultas proyectadas. Una tabla de auditoría append-only registra actor, instante UTC, entidad, acción y cambios permitidos; evitar guardar secretos o datos innecesarios.
- **Auditoría y concurrencia:** registrar evento e incidencia en la misma transacción; usar versión de fila para evitar actualizaciones silenciosamente perdidas. Restringir lectura de auditoría por rol y retención aprobada.
- **Seguridad:** OAuth2/OIDC o JWT emitido por el proveedor aprobado; policies por rol y ámbito organizativo; credenciales de terceros diferenciadas; validar permisos de objeto en servidor, entradas y límites de tasa.
- **Legado Java:** primero inventariar estructura y contrato con acceso solo lectura. Preferir una API de lectura soportada; si no existe, usar exportación/replicación aprobada o un adaptador aislado con credenciales mínimas. Una cola desacopla y amortigua picos, con reintentos acotados, DLQ e idempotencia. No escribir directamente en sus tablas.
- **Observabilidad y carga:** propagar `traceId`; métricas de throughput, latencia, errores, cola, conexiones y consultas lentas; alertas con umbrales acordados. Probar ráfagas y carga sostenida con datos representativos antes de dimensionar infraestructura.

## C. ADR mini

### ADR-1 — Monolito modular antes que microservicios

- **Contexto:** dominio aún por validar, releases quincenales y varios consumidores.
- **Decisión:** desplegar una API modular .NET con límites internos claros y contratos versionados.
- **Consecuencias:** transacciones y operación más simples; escalar componentes de forma independiente requiere una extracción futura basada en evidencia.

### ADR-2 — Cola y adaptador para integrar el legado

- **Contexto:** el portal Java es de solo lectura y su disponibilidad/SLA aún se desconoce.
- **Decisión:** encapsular lectura en un adaptador; usar cola cuando la fuente ofrezca un mecanismo de extracción aprobada.
- **Consecuencias:** desacopla picos y reintentos; añade consistencia eventual, operación de DLQ y requisitos por confirmar con el equipo legado.

## D. Sprint de dos semanas

| ID | Historia | Estimación |
| --- | --- | --- |
| US-1 | Como operador, quiero crear una incidencia ligada a una entrega para iniciar su seguimiento. | M |
| US-2 | Como operador, quiero consultar y filtrar incidencias para encontrar las que debo atender. | M |
| US-3 | Como supervisor, quiero asignar un responsable para aclarar quién debe actuar. | M |
| US-4 | Como supervisor, quiero cambiar el estado según reglas para reflejar el progreso real. | M |
| US-5 | Como auditor, quiero ver quién cambió cada dato para reconstruir decisiones. | L |
| US-6 | Como consumidor tercero, quiero consultar la API versionada para integrar mis procesos. | M |
| US-7 | Como administrador, quiero inspeccionar la estructura del legado en modo lectura para acordar el adaptador. | S |
| US-8 | Como operador, quiero recibir mensajes claros de validación y error para corregir la incidencia. | S |

**Criterios de aceptación de US-1**

- Una entrada válida crea una incidencia con ID y fechas UTC generados por servidor y registra el actor autenticado.
- Una entrada inválida devuelve errores de campo sin crear filas parciales.

**Criterios de aceptación de US-5**

- Cada cambio confirmado guarda actor, fecha, acción y valores relevantes en el historial dentro de la misma transacción.
- Un rol sin permiso de auditoría no puede leer el historial, y una escritura directa de usuario de API no puede modificar eventos existentes.

**Riesgos**

1. El contrato real del portal Java o el acceso de lectura no está disponible y bloquea validar la integración.
2. Las reglas de roles, asignación y transición pueden cambiar tras entrevistas con supervisores.
3. El volumen diario no especifica concurrencia, retención ni SLA; un dimensionamiento temprano puede ser incorrecto.
4. Dependencias de identidad, cola e infraestructura pueden retrasar una demo end-to-end.

**Objetivo del sprint:** dejar un flujo vertical de creación, asignación, cambio de estado y auditoría en un entorno de prueba; cerrar preguntas de legado y capacidad antes de comprometer una integración productiva.
