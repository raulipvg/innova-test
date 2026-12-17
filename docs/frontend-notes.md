# Notas frontend

## Ejecutar

Requiere Node `24.24.0` (`.nvmrc`) y que la API esté disponible en `http://localhost:5080`.

```powershell
npm ci
npm run dev
npm run lint
npm run build
```

En desarrollo, `src/auth/accessToken.ts` adjunta automáticamente el JWT fijo de prueba. Tiene una vigencia de un mes desde su emisión; el token actual vence el 16 de enero de 2027. El token y la clave de firma son públicos y solo sirven con la API en `Development`; debe regenerarse manualmente al expirar. El build de producción excluye el JWT.

## Estructura

- `src/api/`: contrato TypeScript, Axios y operaciones de tickets.
- `src/auth/`: JWT fijo de prueba, disponible únicamente en desarrollo.
- `src/components/`: layout y feedback compartido.
- `src/features/tickets/`: listado, filtros sincronizados con URL, creación y detalle.
- `src/utils.ts`: etiquetas y formato de fechas.

## Mejoras futuras

1. Cachear lista y detalle e invalidar después de escrituras.
2. Añadir pruebas automatizadas de frontend para filtros y paginación sincronizados con la URL, validaciones, cambios de estado, comentarios y estados de carga, error y vacío.
3. Establecer y documentar criterios OWASP para el frontend, incluyendo gestión de sesión y tokens, validación de entradas y protección de datos sensibles.
