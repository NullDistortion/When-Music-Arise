# WhenMusicArise.Presentation

Aplicación de escritorio Avalonia UI (v11) con patrón MVVM.

## Responsabilidad

- Vistas `.axaml` declarativas y ViewModels con `CommunityToolkit.Mvvm`.
- Composition root (DI) en `App.axaml.cs` / `DependencyInjection/`.
- Navegación principal **Descargas / Configuración / Apariencia / Abrir Etiquetador** y
  `SettingsView` con selección nativa de rutas mediante `TopLevel.StorageProvider` (Fase 1).
- `DownloadsView` con URL, formato de nombrado persistente, progreso y comandos de descarga y
  cancelación (Fase 2).
- Temas, estilos, converters y recursos visuales (Fase 5).

## Reglas

- **MVVM exclusivo**: `ObservableObject`, `[ObservableProperty]` y `[RelayCommand]`.
- **Compiled Bindings**: `x:DataType` obligatorio en cada vista. Sin bindings clásicos.
- **Sin lógica de negocio** en code-behind; solo inicialización y servicios de UI.
- Actualizaciones de estado desde hilos secundarios mediante `Dispatcher.UIThread`.
- Prohibidas APIs de WPF o Windows Forms.

## Ejecutar

```powershell
dotnet run --project src/WhenMusicArise.Presentation/WhenMusicArise.Presentation.csproj
```

> La ventana base se implementó en la Fase 00, la navegación con configuración persistente en la
> Fase 1 y el flujo de descargas en la Fase 2.
