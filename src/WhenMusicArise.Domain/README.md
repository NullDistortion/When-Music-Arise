# WhenMusicArise.Domain

Capa más interna de la solución. No depende de ningún otro proyecto.

## Responsabilidad

- Entidades y agregados del negocio (`AppSettings`, `TrackItem`, `DownloadJob`, `DownloadRequest`,
  `DownloadProgress`, `DownloadResult`, ...).
- Enumeraciones de dominio (`TrackStatus`, `AudioQualityTier`, `AudioOutputFormat`,
  `FileNamingFormat`, `DownloadStage`, ...).
- Value objects e invariantes.
- Contratos (interfaces) que implementan las capas externas (`IConfigPathResolver`,
  `ISettingsRepository`, `IDownloadEngine`, ...).

## Reglas

- Sin referencias a Avalonia, WPF, Windows Forms ni APIs de infraestructura.
- Sin `System.IO` en reglas puras cuando pueda resolverse mediante abstracciones.
- La lógica de este proyecto se valida con `WhenMusicArise.Domain.Tests`.

> Las entidades y contratos de las Fases 1 y 2 están implementados; se amplían en las Fases 3 a 5
> (ver `Fases/fase_1_core_persistencia_y_primer_inicio.md` y
> `Fases/fase_2_motor_de_descarga_staging_y_cancelaci_n_at_mica.md`).
