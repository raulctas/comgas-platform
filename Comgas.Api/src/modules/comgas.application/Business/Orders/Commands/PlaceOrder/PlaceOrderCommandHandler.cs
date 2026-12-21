using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Contracts;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Domain.Persistence;
using Comgas.Domain;
using Comgas.Domain.Contracts;
using Comgas.Domain.Cylinders;
using Comgas.Domain.Orders;
using Comgas.Domain.PickupPoints;
using Comgas.Domain.Products;
using Comgas.Domain.Users;
using Microsoft.Extensions.Options;

namespace Comgas.Application.Business.Orders.Commands.PlaceOrder;

/// <summary>
/// Comprueba el contrato, el punto y las reglas de compra, calcula el importe, crea el pedido en Placed y devuelve su
/// código y el token de acceso (solo esta vez). La misma clave de idempotencia devuelve el mismo pedido, sin token.
/// </summary>
public sealed class PlaceOrderCommandHandler(
    IUnitOfWork unitOfWork,
    IOrderRepository orders,
    IContractRepository contracts,
    IPickupPointRepository pickupPoints,
    IProductRepository products,
    ICylinderRepository cylinders,
    IUserRepository accounts,
    IUserContextProvider users,
    OrderDetailMapper mapper,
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

        // Un contrato de otra cuenta, o de ninguna, se trata como desconocido: no se revela que existe.
        var contract = ContractNumber.TryParse(command.ContractNumber, out var number)
            ? await contracts.FindByNumber(number, cancellationToken)
            : null;
        if (contract is null || contract.OwnerUserId != userId)
        {
            throw new NotFoundException("Contract", command.ContractNumber, ComgasErrors.ContractNotFound);
        }

        var existing = await orders.FindByIdempotencyKey(command.IdempotencyKey, cancellationToken);
        if (existing is not null)
        {
            return await Placed(existing, contract, string.Empty, cancellationToken);
        }

        var pickupPoint = await pickupPoints.FindById(command.PickupPointId, cancellationToken)
            ?? throw new NotFoundException("PickupPoint", command.PickupPointId, ComgasErrors.PickupPointNotFound);
        var lines = new List<(Product Product, int Quantity)>();
        foreach (var line in command.Lines)
        {
            var product = await products.FindById(line.ProductId, cancellationToken) ?? throw new NotFoundException("Product", line.ProductId);
            lines.Add((product, line.ItemsQuantity));
        }

        var held = await cylinders.CountHeldBy(contract.Id, cancellationToken);
        var payer = new PayerDetails(command.Payer.FullName, command.Payer.Email, command.Payer.Phone, command.Payer.CountryId);
        var reservationCode = await NewReservationCode(cancellationToken);
        var (order, accessToken) = Order.Place(
            reservationCode,
            contract,
            pickupPoint,
            lines,
            held,
            payer,
            command.LanguageCode,
            options.Value.TermsVersion,
            command.IdempotencyKey,
            userId,
            command.Pickup is { } pickup ? (pickup.FullName, pickup.NationalId) : null);
        orders.Insert(order);
        await UnitOfWork.CommitAsync(cancellationToken);
        return await Placed(order, contract, accessToken.Value, cancellationToken);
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
