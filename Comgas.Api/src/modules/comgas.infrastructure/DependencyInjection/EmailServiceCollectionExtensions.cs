using Comgas.Application.Business.Emails;
using Comgas.Infrastructure.Emails;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace Comgas.Infrastructure.DependencyInjection;

public static class EmailServiceCollectionExtensions
{
    /// <summary>
    /// Plantillas y envío de correos por SMTP (secciones Emails y Smtp). Sin servidor SMTP o sin remitente, la
    /// aplicación no arranca.
    /// </summary>
    public static IServiceCollection AddComgasEmails(this IServiceCollection services, IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddOptions<EmailOptions>().Bind(configuration.GetSection(EmailOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddOptions<SmtpOptions>().Bind(configuration.GetSection(SmtpOptions.SectionName)).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<IEmailRenderer, EmailTemplateRenderer>();
        services.AddScoped<IEmailSender, SmtpEmailSender>();
        return services;
    }
}
