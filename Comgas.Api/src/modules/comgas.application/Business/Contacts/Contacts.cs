using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Comgas.Application.Business.Contracts;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain.Contacts;

namespace Comgas.Application.Business.Contacts;

/// <summary>Un contacto del cliente, con todos sus datos: son los que él escribió.</summary>
public sealed record ContactDto(Guid ContactId, string FullName, string NationalId, string Phone);

/// <summary>GET ~/accounts/me/contacts: quién puede recoger los pedidos del cliente, por nombre.</summary>
public sealed record GetContactsQuery : Query<IReadOnlyList<ContactDto>>;

/// <summary>Los datos de un contacto. Un carné que ya está en la lista responde 409.</summary>
public abstract record ContactCommand : Command<ContactDto>
{
    [Required]
    [StringLength(Contact.FullNameMaxLength, MinimumLength = Contact.FullNameMinLength)]
    public string? FullName { get; init; }

    [Required]
    [RegularExpression("^[0-9]{11}$")]
    public string? NationalId { get; init; }

    [Required]
    [StringLength(30)]
    public string? Phone { get; init; }
}

/// <summary>POST ~/accounts/me/contacts.</summary>
public sealed record CreateContactCommand : ContactCommand;

/// <summary>PUT ~/accounts/me/contacts/{contactId}: los pedidos ya hechos conservan los datos que tenían.</summary>
public sealed record UpdateContactCommand : ContactCommand
{
    /// <summary>El de la ruta.</summary>
    [JsonIgnore]
    public Guid ContactId { get; init; }
}

/// <summary>DELETE ~/accounts/me/contacts/{contactId}: borrado lógico; no cambia los pedidos ya hechos.</summary>
public sealed record DeleteContactCommand(Guid ContactId) : Command;

public sealed class GetContactsQueryHandler(IContactRepository contacts, IUserContextProvider currentUser)
    : QueryHandler<GetContactsQuery, IReadOnlyList<ContactDto>>
{
    public override async Task<IReadOnlyList<ContactDto>> Handle(GetContactsQuery query, CancellationToken cancellationToken) =>
        [.. (await contacts.GetByOwner(currentUser.GetRequiredUserId(), cancellationToken)).Select(contact => contact.ToDto())];
}

public sealed class CreateContactCommandHandler(IUnitOfWork unitOfWork, IContactRepository contacts, IUserContextProvider currentUser)
    : CommandHandler<CreateContactCommand, ContactDto>(unitOfWork)
{
    public override async Task<ContactDto> Handle(CreateContactCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var contact = new Contact(
            currentUser.GetRequiredUserId(),
            command.FullName!,
            ContractInput.NationalIdFrom(command.NationalId!),
            ContractInput.PhoneFrom(command.Phone!));
        contacts.Insert(contact);
        await UnitOfWork.CommitAsync(cancellationToken);
        return contact.ToDto();
    }
}

public sealed class UpdateContactCommandHandler(IUnitOfWork unitOfWork, IContactRepository contacts, IUserContextProvider currentUser)
    : CommandHandler<UpdateContactCommand, ContactDto>(unitOfWork)
{
    public override async Task<ContactDto> Handle(UpdateContactCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var contact = await contacts.GetOwned(command.ContactId, currentUser.GetRequiredUserId(), cancellationToken);
        contact.Update(command.FullName!, ContractInput.NationalIdFrom(command.NationalId!), ContractInput.PhoneFrom(command.Phone!));
        await UnitOfWork.CommitAsync(cancellationToken);
        return contact.ToDto();
    }
}

public sealed class DeleteContactCommandHandler(IUnitOfWork unitOfWork, IContactRepository contacts, IUserContextProvider currentUser)
    : CommandHandler<DeleteContactCommand>(unitOfWork)
{
    public override async Task Handle(DeleteContactCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        (await contacts.GetOwned(command.ContactId, currentUser.GetRequiredUserId(), cancellationToken)).Delete();
        await UnitOfWork.CommitAsync(cancellationToken);
    }
}

internal static class ContactExtensions
{
    public static ContactDto ToDto(this Contact contact) => new(contact.Id, contact.FullName, contact.NationalId.Value, contact.Phone.Value);

    /// <summary>El de otra cuenta responde 404, igual que uno que no existe.</summary>
    public static async Task<Contact> GetOwned(this IContactRepository contacts, Guid contactId, Guid userId, CancellationToken cancellationToken) =>
        await contacts.FindById(contactId, cancellationToken) is { } contact && contact.OwnerUserId == userId
            ? contact
            : throw new NotFoundException(nameof(Contact), contactId);
}
