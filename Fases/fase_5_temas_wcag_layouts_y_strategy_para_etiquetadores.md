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
- [ ] El usuario puede elegir un preset o personalizar fondo, botones, acentos, fuente, layout y saludo de bienvenida con vista previa inmediata.
- [ ] El sistema advierte y permite corregir combinaciones de colores con bajo contraste.
- [ ] MusicBrainz Picard y etiquetadores alternativos operan bajo `IAudioTaggerStrategy` sin acoplamiento en los controladores de descarga.