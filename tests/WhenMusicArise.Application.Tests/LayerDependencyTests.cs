using System.Reflection;
using WhenMusicArise.Application;

namespace WhenMusicArise.Application.Tests;

/// <summary>
/// Guardas de arquitectura de la Fase 00: la capa de aplicación no puede conocer
/// infraestructura ni presentación.
/// </summary>
public sealed class LayerDependencyTests
{
    private static readonly string[] ForbiddenAssemblies =
    [
        "WhenMusicArise.Infrastructure",
        "WhenMusicArise.Presentation"
    ];

    [Fact]
    public void Application_does_not_reference_outer_layers()
    {
        var references = typeof(ApplicationAssemblyMarker).Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .ToArray();

        foreach (var forbiddenAssembly in ForbiddenAssemblies)
        {
            Assert.DoesNotContain(forbiddenAssembly, references);
        }
    }
}
