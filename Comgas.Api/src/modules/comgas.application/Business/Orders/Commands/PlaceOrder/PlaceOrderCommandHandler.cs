using Comgas.Application.Business.Contacts;
using Comgas.Application.Business.Contracts;
using Comgas.Application.Business.Payments;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.BuildingBlocks.Domain.Time;
using Comgas.Domain;
using Comgas.Domain.Contacts;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Orders;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;
using Comgas.Domain.Users;
using Microsoft.Extensions.Options;

namespace Comgas.Application.Business.Orders.Commands.PlaceOrder;

/// <summary>
/// Comprueba el contacto, el punto y las reglas de compra, calcula el importe, crea el pedido en Placed (y, la primera
/// vez, el contrato del cliente) y devuelve su código y el token de acceso (solo esta vez). La misma clave de idempotencia devuelve el mismo pedido, sin token.
/// </summary>
public sealed class PlaceOrderCommandHandler(
    IUnitOfWork unitOfWork,
    IOrderRepository orders,
    IContractRepository contracts,
    ContractNumberGenerator numbers,
    IContactRepository contacts,
    IPickupPointRepository pickupPoints,
    IProductRepository products,
    ICylinderRepository cylinders,
    IUserRepository accounts,
    IUserContextProvider users,
    OrderDetailMapper mapper,
    PaymentAvailability payments,
    IDateTimeProvider clock,
    IOptions<ContractOptions> options) : CommandHandler<PlaceOrderCommand, PlacedOrderDto>(unitOfWork)
{
    public override async Task<PlacedOrderDto> Handle(PlaceOrderCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var userId = users.GetRequiredUserId();
        var account = await accounts.GetById(userId, cancellationToken);
        if (!account.IsEmailConfirmed)
        {
            throw new ComgasException(ComgasErrors.EmailNotConfirmed, "Confirm the account email before buying.");
        }

        var existing = await orders.FindByIdempotencyKey(command.IdempotencyKey, cancellationToken);
        if (existing is not null && existing.CustomerUserId == userId)
        {
            return await Placed(existing, await contracts.GetById(existing.ContractId, cancellationToken), string.Empty, cancellationToken);
        }

        var contact = await contacts.GetOwned(command.ContactId, userId, cancellationToken);
        var messenger = command.MessengerContactId is { } messengerId ? await contacts.GetOwned(messengerId, userId, cancellationToken) : null;
        var pickupPoint = await pickupPoints.FindById(command.PickupPointId, cancellationToken)
            ?? throw new NotFoundException("PickupPoint", command.PickupPointId, ComgasErrors.PickupPointNotFound);
        var lines = new List<(Product Product, int Quantity)>();
        foreach (var line in command.Lines)
        {
            var product = await products.FindById(line.ProductId, cancellationToken) ?? throw new NotFoundException("Product", line.ProductId);
            lines.Add((product, line.ItemsQuantity));
        }

        var contract = await contracts.FindByOwner(userId, cancellationToken) ?? await CreateContract(command, account, cancellationToken);
        var held = await cylinders.CountHeldBy(contract.Id, cancellationToken);
        var payer = new PayerDetails(command.Payer.FullName, command.Payer.Email, command.Payer.Phone, command.Payer.CountryId);
        var reservationCode = await NewReservationCode(cancellationToken);
        var (order, accessToken) = Order.Place(
            reservationCode,
            contract,
            pickupPoint,
            PickupPerson.From(contact),
            lines,
            held,
            payer,
            command.LanguageCode,
            options.Value.TermsVersion,
            command.IdempotencyKey,
            userId,
            messenger is null ? null : PickupPerson.From(messenger));
        if (payments.IsTestAccount(account))
        {
            order.MarkAsTest();
        }
        else
        {
            order.TakeQuota(clock.UtcNow);
        }

        orders.Insert(order);
        await UnitOfWork.CommitAsync(cancellationToken);
        return await Placed(order, contract, accessToken.Value, cancellationToken);
    }

    /// <summary>La primera compra: su contrato, con los datos de la cuenta. Un teléfono sin prefijo no se copia.</summary>
    private async Task<Contract> CreateContract(PlaceOrderCommand command, User account, CancellationToken cancellationToken)
    {
        var details = new ContractDetails(
            account.FullName,
            null,
            PhoneNumber.TryCreate(account.Phone),
            account.Email,
            null,
            null,
            account.LanguageCode);
        var number = await numbers.Next(clock.Today.Year, cancellationToken);
        var contract = Contract.Create(number, details, command.AcceptsTerms, options.Value.TermsVersion, clock.UtcNow, command.IdempotencyKey);
        contract.AssignTo(account.Id);
        contracts.Insert(contract);
        return contract;
    }

    private async Task<ReservationCode> NewReservationCode(CancellationToken cancellationToken)
    {
        while (true)
        {
            var code = ReservationCode.Generate();
            if (!await orders.ReservationCodeExists(code, cancellationToken))
            {
                return code;
            }
        }
    }

    private async Task<PlacedOrderDto> Placed(Order order, Contract contract, string accessToken, CancellationToken cancellationToken)
    {
        var detail = await mapper.Map(order, contract, cancellationToken);
        return new PlacedOrderDto(order.ReservationCode.Value, accessToken, detail.Total, detail);
    }
}
