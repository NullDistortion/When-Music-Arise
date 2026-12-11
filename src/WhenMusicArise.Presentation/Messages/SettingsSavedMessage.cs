using WhenMusicArise.Domain.Entities;

namespace WhenMusicArise.Presentation.Messages;

/// <summary>
/// Se publica después de guardar o restablecer la configuración para que la
/// ventana principal actualice el saludo y otros datos de cabecera.
/// </summary>
public sealed record SettingsSavedMessage(AppSettings Settings);
