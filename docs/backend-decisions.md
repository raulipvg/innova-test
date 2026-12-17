# Decisiones backend

- **.NET 8 / controllers:** se respeta la versión de la sección específica del enunciado; controllers exponen un contrato HTTP explícito.
- **Capas en una solución:** Domain, Application e Infrastructure quedan separados para mantener reglas y casos de uso fuera del transporte y la persistencia.
- **EF Core 8 con SQL Server:** los filtros y páginas se ejecutan en la base; el esquema se cambia con scripts versionados, no con migraciones ni al arrancar.
- **Autoría relacional:** `Users.Subject` mapea el `sub` validado a `Users.Id`; las columnas existentes `CreatedBy` guardan ese GUID y la API sigue devolviendo el `sub`. El usuario se aprovisiona en su primera escritura.
- **JWT de prueba y emisor externo:** React contiene un JWT público de demostración y la API lo valida solo en `Development`; fuera de ese entorno se usa el emisor configurado. No se implementan login ni emisión de tokens. La clave de demo se excluye del publish de producción.
- **Búsqueda por prefijo:** se usa `q%` escapado y parametrizado para conservar una ruta indexable. No se usa `%q%` porque puede requerir un scan; esto difiere de la redacción del ejercicio SQL.
- **Cambio de estado compare-and-set:** la actualización condiciona el `UPDATE` al estado leído para que solicitudes concurrentes no confirmen la misma transición.
- **Errores explícitos:** `ValidationProblemDetails` normaliza las claves a `camelCase`; `400`, `404` y `409` distinguen entrada inválida, recurso inexistente y conflicto de negocio.
