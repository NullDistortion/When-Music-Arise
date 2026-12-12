namespace WhenMusicArise.Domain.Entities;

/// <summary>
/// Progreso de una actualización de binario verificada con SHA-256.
/// </summary>
public sealed record BinaryUpdateProgress(
    double Percentage,
    string StatusMessage);
