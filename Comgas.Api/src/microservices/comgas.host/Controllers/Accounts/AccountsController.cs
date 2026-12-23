using Comgas.Application.Business.Accounts;
using Comgas.Application.Business.Contracts;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.BuildingBlocks.Host.RateLimiting;
using Comgas.BuildingBlocks.Host.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Comgas.Host.Controllers.Accounts;

/// <summary>Sesión, contraseña y doble factor (HU-13).</summary>
public sealed class AccountsController(ICommandSender commandSender, IQuerySender querySender) : ComgasController(commandSender, querySender)
{
    private const string AnySessionRoles = "Customer,Manager,Administrator," + SecurityServiceCollectionExtensions.TwoFactorSetupPendingRole;

    /// <summary>Inicia sesión (cookie). Gestores sin doble factor: sesión limitada para configurarlo.</summary>
    [HttpPost("~/sessions")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.PublicForms)]
    public Task<CurrentUserDto> Login(LoginCommand command, CancellationToken cancellationToken) =>
        CommandSender.Send(command, cancellationToken);

    [HttpDelete("~/sessions/current")]
    [Authorize(Roles = AnySessionRoles)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Logout(CancellationToken cancellationToken)
    {
        await CommandSender.Send(new LogoutCommand(), cancellationToken);
        return NoContent();
    }

    [HttpGet("~/accounts/me")]
    [Authorize(Roles = AnySessionRoles)]
    public Task<CurrentUserDto> Me(CancellationToken cancellationToken) =>
        QuerySender.Send(new GetCurrentUserQuery(), cancellationToken);

    /// <summary>Sin código, una clave nueva; con código, activa el doble factor.</summary>
    [HttpPost("~/accounts/me/two-factor")]
    [Authorize(Roles = "Manager,Administrator," + SecurityServiceCollectionExtensions.TwoFactorSetupPendingRole)]
    public Task<ConfigureTwoFactorResult> ConfigureTwoFactor(ConfigureTwoFactorCommand command, CancellationToken cancellationToken) =>
        CommandSender.Send(command, cancellationToken);

    [HttpPut("~/accounts/me/password")]
    [Authorize(Roles = "Customer,Manager,Administrator")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ChangePassword(ChangePasswordCommand command, CancellationToken cancellationToken)
    {
        await CommandSender.Send(command, cancellationToken);
        return NoContent();
    }

    /// <summary>El cliente corrige sus datos; el correo no se cambia.</summary>
    [HttpPut("~/accounts/me/profile")]
    [Authorize(Roles = "Customer")]
    public Task<CurrentUserDto> UpdateProfile(UpdateCustomerProfileCommand command, CancellationToken cancellationToken) =>
        CommandSender.Send(command, cancellationToken);

    /// <summary>Los contratos de la cuenta del cliente.</summary>
    [HttpGet("~/accounts/me/contracts")]
    [Authorize(Roles = "Customer")]
    public Task<IReadOnlyList<AccountContractDto>> Contracts(CancellationToken cancellationToken) =>
        QuerySender.Send(new GetAccountContractsQuery(), cancellationToken);

    /// <summary>Añade a la cuenta un contrato existente, con su número y el carné del titular.</summary>
    [HttpPost("~/accounts/me/contracts")]
    [Authorize(Roles = "Customer")]
    [EnableRateLimiting(RateLimitPolicies.PublicForms)]
    public Task<AccountContractDto> LinkContract(LinkAccountContractCommand command, CancellationToken cancellationToken) =>
        CommandSender.Send(command, cancellationToken);

    /// <summary>Alta de un cliente: queda con la sesión iniciada y el correo sin confirmar.</summary>
    [HttpPost("~/accounts")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.PublicForms)]
    [ProducesResponseType(StatusCodes.Status201Created)]
    public async Task<IActionResult> RegisterCustomer(RegisterCustomerCommand command, CancellationToken cancellationToken)
    {
        var account = await CommandSender.Send(command, cancellationToken);
        return Created("/accounts/me", account);
    }

    /// <summary>Confirma el correo con el token del enlace.</summary>
    [HttpPost("~/accounts/email-confirmations")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.PublicForms)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ConfirmEmail(ConfirmEmailCommand command, CancellationToken cancellationToken)
    {
        await CommandSender.Send(command, cancellationToken);
        return NoContent();
    }

    /// <summary>Vuelve a enviar el enlace de confirmación del correo de la sesión actual.</summary>
    [HttpPost("~/accounts/email-confirmations/resend")]
    [Authorize(Roles = "Customer")]
    [EnableRateLimiting(RateLimitPolicies.PublicForms)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResendEmailConfirmation(CancellationToken cancellationToken)
    {
        await CommandSender.Send(new ResendEmailConfirmationCommand(), cancellationToken);
        return NoContent();
    }

    /// <summary>Enlace para restablecer la contraseña; 204 exista o no el correo.</summary>
    [HttpPost("~/password-resets")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.PublicForms)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> RequestPasswordReset(RequestPasswordResetCommand command, CancellationToken cancellationToken)
    {
        await CommandSender.Send(command, cancellationToken);
        return NoContent();
    }

    /// <summary>Crea o cambia la contraseña con el token del enlace (también la invitación de gestores).</summary>
    [HttpPut("~/password-resets")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.PublicForms)]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> ResetPassword(ResetPasswordCommand command, CancellationToken cancellationToken)
    {
        await CommandSender.Send(command, cancellationToken);
        return NoContent();
    }
}
