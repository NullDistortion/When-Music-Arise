using System.Reflection;
using WhenMusicArise.Domain;

namespace WhenMusicArise.Domain.Tests;

/// <summary>
/// Guardas de arquitectura de la Fase 00: el dominio es la capa más interna y no
/// puede depender de ninguna capa exterior.
/// </summary>
public sealed class LayerDependencyTests
{
    private static readonly string[] ForbiddenAssemblies =
    [
        "WhenMusicArise.Application",
        "WhenMusicArise.Infrastructure",
        "WhenMusicArise.Presentation"
    ];

    [Fact]
    public void Domain_does_not_reference_outer_layers()
    {
        var references = typeof(DomainAssemblyMarker).Assembly
            .GetReferencedAssemblies()
            .Select(reference => reference.Name ?? string.Empty)
            .ToArray();

        foreach (var forbiddenAssembly in ForbiddenAssemblies)
        {
            Assert.DoesNotContain(forbiddenAssembly, references);
        }
    }
}
