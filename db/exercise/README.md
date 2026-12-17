# Ejercicio SQL relacional

Ejecuta `01-schema.sql`, `02-queries.sql` y `03-indexes.sql` en SQL Server Management Studio (SSMS) o SQL Server Object Explorer. El esquema crea una base separada llamada `HelpdeskDbExercise`; no la uses como base de la API.

El `@Pattern` de muestra es `network%`. Para otro término, escapa primero cada carácter especial `~`, `%`, `_` y `[` como `~~`, `~%`, `~_` y `~[` respectivamente; luego agrega `%` al final y envíalo como parámetro. La búsqueda es por prefijo, no por coincidencia intermedia.

El script de índices es deliberadamente de una sola aplicación. Para repetir la medición en una base ya indexada, omite ese script o elimina explícitamente los índices de prueba después de revisar el impacto.
