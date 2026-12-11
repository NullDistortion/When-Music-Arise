# Arquitectura Maestra y Hoja de Ruta de Migración — When Music Arise (C# + Avalonia UI)

## 1. Objetivo del Proyecto
Migrar la aplicación de escritorio **When Music Arise** desde Python/CustomTkinter hacia **C# (.NET 8+) y Avalonia UI (v11+)** en una rama dedicada, conservando toda la funcionalidad existente, eliminando deuda técnica crítica y adoptando arquitectura limpia (**Clean Architecture**), principios **SOLID** y el patrón **MVVM**.

---

## 2. Reglas Globales para Agentes de IA
Todo agente que ejecute tareas sobre este repositorio debe cumplir las siguientes restricciones:
1. **Patrón de UI:** Usar exclusivamente **MVVM** con `CommunityToolkit.Mvvm` (`ObservableObject`, `[ObservableProperty]`, `[RelayCommand]`). No implementar MVC ni manipular controles visuales desde código de negocio.
2. **Compilación y Enlaces:** Utilizar *Compiled Bindings* (`x:DataType`) en todas las vistas `.axaml`. No usar namespaces ni APIs de WPF o Windows Forms.
3. **Asincronía y Hilos:** Todo I/O (red, disco, procesos externos) debe ser asíncrono (`async`/`await`) con propagación de `CancellationToken`. Toda actualización de estado observable ligada a la UI debe ejecutarse en `Dispatcher.UIThread` cuando provenga de hilos secundarios.
4. **Cero acoplamiento de plataforma:** Usar `Environment.SpecialFolder` y `Path.Combine` para rutas. No hardcodear separadores `\` ni rutas de Windows.
5. **Pruebas obligatorias:** Cada fase requiere pruebas unitarias en `xUnit` que pasen con `dotnet test` antes de avanzar a la siguiente fase.

---

## 3. Estructura de la Solución (.NET)

```text
WhenMusicArise.sln
├── src/
│   ├── WhenMusicArise.Domain/           # Entidades, Enums, Value Objects e Interfaces (sin dependencias externas)
│   ├── WhenMusicArise.Application/      # Casos de uso, máquinas de estado, orquestación y reglas de negocio
│   ├── WhenMusicArise.Infrastructure/   # yt-dlp, ffmpeg, GitHub Updater, JSON Storage, Auth, Taggers
│   └── WhenMusicArise.Presentation/     # Avalonia UI (Views .axaml, ViewModels, Themes, Converters)
└── tests/
    ├── WhenMusicArise.Domain.Tests/
    ├── WhenMusicArise.Application.Tests/
    └── WhenMusicArise.Infrastructure.Tests/
```

---

## 4. Mapa de Fases y Trazabilidad

| Archivo | Fase | Entregable Principal | Deudas Técnicas Resueltas |
| :--- | :--- | :--- | :--- |
| `01_FASE_1_CORE_Y_PERSISTENCIA.md` | **Fase 1** | Solución Clean Architecture, modelos de dominio, configuración persistente y primer inicio. | Base limpia, eliminación de jerga interna y configuración desacoplada. |
| `02_FASE_2_MOTOR_DESCARGA_Y_CANCELACION.md` | **Fase 2** | Motor `yt-dlp`, carpeta *staging*, máquina de estados por pista y cancelación atómica. | **Deuda 3:** Descarga segura, cancelación sin bloqueo y decisión de conservar/borrar. |
| `03_FASE_3_FUENTES_Y_AUTENTICACION.md` | **Fase 3** | Estrategias multiplataforma (YouTube, SoundCloud, Bandcamp, Spotify metadata) y Auth +18. | **Deudas 4 y 5:** Manejo de sesión/cookies, diagnóstico de errores y múltiples plataformas. |
| `04_FASE_4_AUTOUPDATER_BINARIOS.md` | **Fase 4** | Verificador de releases en GitHub, descarga segura y validación criptográfica SHA-256. | **Deuda 1:** Auto-actualización de `yt-dlp` y dependencias nativas. |
| `05_FASE_5_TEMAS_UX_Y_TAGGERS.md` | **Fase 5** | Temas personalizables con validación WCAG, layouts intercambiables y Strategy para taggers. | **Deuda 2 + Extra:** Personalización real, UX intuitiva y desacoplamiento de Picard. |

---

## 5. Criterios de Aceptación Globales
- [ ] Compilación limpia (`dotnet build`) sin advertencias críticas en Windows, Linux y macOS.
- [ ] Cobertura de pruebas unitarias sobre reglas de negocio, parseo de salida, estados de cancelación, contraste WCAG y resolución de fuentes.
- [ ] Publicación autocontenida funcional mediante `dotnet publish` para `win-x64`, `linux-x64` y `osx-arm64`/`osx-x64`.