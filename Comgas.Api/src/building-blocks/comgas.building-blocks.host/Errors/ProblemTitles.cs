using System.Globalization;
using Microsoft.AspNetCore.Http;

namespace Comgas.BuildingBlocks.Host.Errors;

/// <summary>Título de Problem Details en el idioma de la petición (es por defecto, en). La web muestra su propio texto según "code".</summary>
public static class ProblemTitles
{
    public static string For(int statusCode, CultureInfo culture)
    {
        ArgumentNullException.ThrowIfNull(culture);
        var english = culture.TwoLetterISOLanguageName == "en";
        return statusCode switch
        {
            StatusCodes.Status400BadRequest => english ? "The request is not valid." : "La solicitud no es válida.",
            StatusCodes.Status401Unauthorized => english ? "You need to sign in." : "Tienes que iniciar sesión.",
            StatusCodes.Status403Forbidden => english ? "You are not allowed to do this." : "No tienes permiso para hacer esto.",
            StatusCodes.Status404NotFound => english ? "It was not found." : "No se ha encontrado.",
            StatusCodes.Status405MethodNotAllowed => english ? "This method is not allowed here." : "Este método no está permitido aquí.",
            StatusCodes.Status409Conflict => english ? "It conflicts with the current data." : "Choca con los datos actuales.",
            StatusCodes.Status429TooManyRequests => english ? "Too many requests: try again later." : "Demasiadas peticiones: inténtalo más tarde.",
            _ => english ? "Something went wrong." : "Algo ha fallado.",
        };
    }
}
