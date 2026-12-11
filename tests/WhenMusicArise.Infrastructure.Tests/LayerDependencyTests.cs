using System.Reflection;
using WhenMusicArise.Infrastructure;

namespace WhenMusicArise.Infrastructure.Tests;

/// <summary>
/// Guardas de arquitectura de la Fase 00: infraestructura nunca depende de la
/// capa de presentación.
/// </summary>
public sealed class LayerDependencyTests
{
    [Fact]
    public void Infrastructure_does_not_reference_presentation()
    {
        var references = typeof(InfrastructureAssemblyMarker).Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .ToArray();

        Assert.DoesNotContain("WhenMusicArise.Presentation", references);
    }
}
