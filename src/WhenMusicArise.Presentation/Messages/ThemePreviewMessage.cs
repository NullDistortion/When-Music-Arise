using WhenMusicArise.Domain.Entities;

namespace WhenMusicArise.Presentation.Messages;

/// <summary>
/// Se publica cuando la vista de Apariencia aplica un tema en vista previa.
/// La ventana principal lo usa para propagar el layout a Descargas sin
/// acoplar la vista de Apariencia a esa sección.
/// </summary>
public sealed record ThemePreviewMessage(ThemeDefinition Theme);
