using System.Reflection;

namespace Comgas.Domain;

/// <summary>Referencia al ensamblado, para registrar sus piezas y para los tests de arquitectura.</summary>
public static class DomainAssembly
{
    public static Assembly Reference => typeof(DomainAssembly).Assembly;
}
