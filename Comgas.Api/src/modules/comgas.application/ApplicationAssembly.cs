using System.Reflection;

namespace Comgas.Application;

/// <summary>Referencia al ensamblado, para registrar sus piezas y para los tests de arquitectura.</summary>
public static class ApplicationAssembly
{
    public static Assembly Reference => typeof(ApplicationAssembly).Assembly;
}
