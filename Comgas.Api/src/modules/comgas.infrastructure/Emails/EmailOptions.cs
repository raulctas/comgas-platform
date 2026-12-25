using System.ComponentModel.DataAnnotations;

namespace Comgas.Infrastructure.Emails;

/// <summary>Sección Emails: remitente, direcciones de la web y datos del pie de los correos.</summary>
public sealed class EmailOptions
{
    public const string SectionName = "Emails";

    [Required]
    [EmailAddress]
    public string FromAddress { get; set; } = string.Empty;

    [Required]
    public string FromName { get; set; } = "Energy Comgas";

    /// <summary>Buzón de atención al cliente: las respuestas a los correos van aquí.</summary>
    [EmailAddress]
    public string? ReplyToAddress { get; set; }

    /// <summary>Dirección de la web, sin barra final (https://comgas.example). Los enlaces de los correos parten de aquí.</summary>
    [Required]
    [Url]
    public string WebUrl { get; set; } = string.Empty;

    /// <summary>Teléfono de contacto que va en el pie.</summary>
    public string? ContactPhone { get; set; }

    /// <summary>Razón social del vendedor, en el pie.</summary>
    [Required]
    public string SellerLegalName { get; set; } = "ENERGY & COMGAS SRL";

    /// <summary>RNC del vendedor, en el pie (pendiente del cliente: sin él no sale).</summary>
    public string? SellerTaxId { get; set; }
}

/// <summary>Sección Smtp: servidor de correo saliente. En local, Mailpit (localhost:1025, sin TLS ni usuario).</summary>
public sealed class SmtpOptions
{
    public const string SectionName = "Smtp";

    [Required]
    public string Host { get; set; } = string.Empty;

    [Range(1, 65535)]
    public int Port { get; set; } = 587;

    /// <summary>STARTTLS. Siempre en el servidor; en local, no.</summary>
    public bool EnableSsl { get; set; } = true;

    public string? UserName { get; set; }

    public string? Password { get; set; }

    [Range(1000, 300000)]
    public int TimeoutMilliseconds { get; set; } = 30000;
}
