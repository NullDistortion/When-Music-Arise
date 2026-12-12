# Fase 5: Temas Personalizables WCAG, Layouts y Strategy para Etiquetadores (Deuda 2 + Taggers)

## 1. Objetivo de la Fase
Implementar el motor de personalización visual con validación automática de legibilidad (WCAG), permitir alternar entre estilos de presentación sin duplicar lógica y desacoplar MusicBrainz Picard mediante el patrón **Strategy**.

---

## 2. Solución Arquitectónica — Temas y Apariencia (Deuda 2)

### 2.1 Modelo de Tokens Semánticos (`ThemeDefinition`)
Persistido en `theme.json` dentro de la carpeta de configuración:
- `PresetName` (string): `"Claro"`, `"Oscuro (Dracula)"`, `"Punk"`, `"Tecno"`, `"Kawaii"`, `"Personalizado"`.
- `WindowBackgroundHex` (string)
- `SurfaceBackgroundHex` (string)
- `PrimaryButtonHex` (string)
- `AccentHex` (string)
- `PrimaryTextHex` (string)
- `SecondaryTextHex` (string)
- `FontFamily` (string)
- `CornerRadius` (double)
- `LayoutMode` (enum `AppLayoutMode`: `Standard`, `BentoGrid`, `CompactPlayer`)
- `EnableGlassEffect` (bool)

### 2.2 Validador de Contraste WCAG (`WcagContrastService`)
- Calcular la luminancia relativa de los colores elegidos por el usuario y su ratio de contraste ($1:1$ a $21:1$).
- Si el contraste entre `WindowBackgroundHex` y `PrimaryTextHex` es menor a `4.5:1` (nivel AA):
  - Mostrar una advertencia en tiempo real en la vista de Apariencia (*"Contraste bajo: el texto puede ser difícil de leer"*) y ofrecer un botón **"Corregir contraste automáticamente"**.
- Calcular automáticamente el color de texto óptimo (blanco o negro) sobre `PrimaryButtonHex` para evitar botones ilegibles.

### 2.3 Aplicación Dinámica y Layouts Intercambiables
- Enlazar todos los controles de Avalonia a `DynamicResource` actualizados en caliente por `ThemeApplicatorService`.
- Implementar `TransparencyLevelHint` (`AcrylicBlur` / `Mica` con respaldo sólido `None`) cuando `EnableGlassEffect` esté activo.
- Separar la estructura visual (`Standard`, `BentoGrid`, `CompactPlayer`) mediante `DataTemplate` o vistas ligeras enlazadas exactamente al mismo `DownloadViewModel`, garantizando cero duplicación de lógica de negocio.

---

## 3. Solución Arquitectónica — Patrón Strategy para Etiquetadores Externos

### 3.1 Contrato `IAudioTaggerStrategy`
Permite integrar múltiples herramientas externas sin modificar `DownloadOrchestrator`:
- `string Id { get; }`
- `string DisplayName { get; }`
- `bool IsAvailable(string configuredPath)`
- `Task LaunchAsync(string executablePath, string targetDirectory, IReadOnlyList<string> completedFiles, CancellationToken ct)`

### 3.2 Implementaciones Concretas
1. **`MusicBrainzPicardStrategy`:** Lanza Picard pasando la carpeta o los archivos recién descargados como argumentos (proceso desacoplado del árbol de la app).
2. **`Mp3tagStrategy`:** Lanza Mp3tag con `/fp:"<carpeta>"`.
3. **`Kid3Strategy`:** Lanza Kid3-qt pasando la lista de pistas completadas.
4. **`BuiltInBasicTaggerStrategy` (Sin dependencias externas):** Usa `TagLibSharp` para incrustar metadatos básicos (Artista, Título, Álbum) directamente en los archivos descargados si el usuario no tiene ningún programa externo instalado.

---

## 4. Pruebas Unitarias Requeridas (`xUnit`)
- `WcagContrastServiceTests`: Verificar cálculos de ratio de contraste (blanco/negro $= 21:1$, colores idénticos $= 1:1$) y detección de combinaciones ilegibles.
- `TaggerStrategyResolverTests`: Validar selección de estrategia según configuración y manejo seguro cuando la ruta del ejecutable no existe.

---

## 5. Criterios de Aceptación
- [x] El usuario puede elegir un preset o personalizar fondo, botones, acentos, fuente, layout y saludo de bienvenida con vista previa inmediata.
- [x] El sistema advierte y permite corregir combinaciones de colores con bajo contraste.
- [x] MusicBrainz Picard y etiquetadores alternativos operan bajo `IAudioTaggerStrategy` sin acoplamiento en los controladores de descarga.

---

## 6. Implementación Entregada

**Estado: ✅ Completada.**

### Dominio y aplicación
- `ThemeDefinition`, `AppLayoutMode` y `IThemeRepository` para los tokens semánticos persistidos en
  `theme.json`.
- `WcagContrastService` con luminancia relativa WCAG 2.1, ratio de contraste, umbral AA `4.5:1`,
  detección de combinaciones ilegibles y elección automática de blanco/negro para texto y botones.
- `HexColor`, `ThemePresetCatalog` (`Claro`, `Oscuro (Dracula)`, `Punk`, `Tecno`, `Kawaii`) y
  `ThemeNormalizer` para validar colores, radio, fuente y layout al cargar o editar.
- `IAudioTaggerStrategy`, `ITaggerStrategyResolver` y `TaggerStrategyIds` como contratos estables.

### Infraestructura
- `JsonThemeRepository`: lectura tolerante y escritura atómica de `theme.json` en la carpeta de
  configuración activa; un archivo ausente o corrupto devuelve el preset `Oscuro (Dracula)`.
- `MusicBrainzPicardStrategy`, `Mp3tagStrategy` y `Kid3Strategy` lanzan procesos desacoplados con
  argumentos construidos sin concatenar cadenas y validación previa del ejecutable.
- `BuiltInBasicTaggerStrategy` usa TagLibSharp para completar Artista, Título y Álbum desde los
  metadatos existentes y el nombre del archivo, sin dependencias externas.
- `TaggerStrategyResolver` selecciona la estrategia configurada, infiere la herramienta por el nombre
  del ejecutable y recurre al etiquetador integrado cuando la ruta no existe.

### Interfaz
- **Apariencia** incluye selector de preset, edición hexadecimal de los seis tokens, familia
  tipográfica, radio, efecto cristal, selector de layout y edición del saludo con vista previa
  inmediata.
- Aviso de contraste bajo en tiempo real con la acción **Corregir contraste automáticamente**.
- `ThemeApplicatorService` actualiza `Application.Resources` y las ventanas con `DynamicResource`,
  ajusta la variante Fluent clara/oscura y usa `TransparencyLevelHint` `AcrylicBlur`/`Mica` con
  respaldo sólido `None`.
- Descargas ofrece tres estructuras intercambiables (`Standard`, `BentoGrid`, `CompactPlayer`)
  enlazadas al mismo `DownloadsViewModel`, por lo que la lógica de descarga no se duplica.
- **Configuración > Etiquetador** permite elegir la estrategia, la ruta del ejecutable y la apertura
  automática al completar una descarga. La barra superior abre el etiquetador resuelto por Strategy.

### Verificación
- `WcagContrastServiceTests`: blanco/negro `21:1`, colores idénticos `1:1`, simetría, detección de
  combinaciones ilegibles, elección blanco/negro y valores hexadecimales inválidos.
- `TaggerStrategyResolverTests`: selección por configuración, inferencia por nombre de ejecutable,
  respaldo seguro al etiquetador integrado y configuración vacía o desconocida.
- `JsonThemeRepositoryTests`: round-trip de tokens, valores predeterminados, JSON corrupto y
  normalización de colores/radio inválidos.
- `dotnet build WhenMusicArise.sln --configuration Release`: 0 advertencias, 0 errores.
- `dotnet test WhenMusicArise.sln --configuration Release --no-build`: **180 pruebas en verde**
  (Domain 1, Application 27, Infrastructure 152).
