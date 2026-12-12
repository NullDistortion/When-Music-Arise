# WhenMusicArise.Application

Capa de casos de uso y orquestación. Depende únicamente de `WhenMusicArise.Domain`.

## Responsabilidad

- Casos de uso (iniciar descarga, cancelar trabajo, resolver fuente, actualizar binarios).
- Configuración de la aplicación (`IAppSettingsService`: carga, guardado, migración de carpeta y
  restablecimiento de fábrica), implementada en la Fase 1.
- Validador WCAG (`WcagContrastService`), presets de tema y normalización de tokens visuales,
  implementados en la Fase 5.
- Puerto de ejecución de procesos redirigidos (`IExternalProcessRunner`), implementado en la Fase 2.
- Máquinas de estado y orquestadores (`DownloadOrchestrator`).
- Reglas de negocio que coordinan entidades y contratos, sin conocer detalles de infraestructura.
- DTOs y eventos tipados que consume la capa de presentación.

## Reglas

- Prohibido referenciar `WhenMusicArise.Infrastructure` o `WhenMusicArise.Presentation`.
- Todo I/O se expresa mediante interfaces del dominio/aplicación con `CancellationToken`.
- Las pruebas viven en `WhenMusicArise.Application.Tests`.

> La configuración está completa en la Fase 1, el puerto de procesos en la Fase 2 y el contraste,
> los presets y la normalización de temas en la Fase 5.
