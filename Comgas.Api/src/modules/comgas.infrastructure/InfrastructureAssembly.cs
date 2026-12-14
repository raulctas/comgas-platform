using System.Reflection;

namespace Comgas.Infrastructure;

/// <summary>Referencia al ensamblado, para registrar sus piezas y para los tests de arquitectura.</summary>
public static class InfrastructureAssembly
{
    public static Assembly Reference => typeof(InfrastructureAssembly).Assembly;
}
