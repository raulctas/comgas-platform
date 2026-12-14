using System.Reflection;

namespace Comgas.Common;

/// <summary>Referencia al ensamblado, para registrar sus piezas y para los tests de arquitectura.</summary>
public static class CommonAssembly
{
    public static Assembly Reference => typeof(CommonAssembly).Assembly;
}
