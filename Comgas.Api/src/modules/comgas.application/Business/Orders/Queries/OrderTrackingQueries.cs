using Comgas.Application.Business.Catalog;
using Comgas.Application.Business.Payments;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain;
using Comgas.Domain.Contracts;
using Comgas.Domain.Orders;

namespace Comgas.Application.Business.Orders.Queries;

/// <summary>GET ~/orders/{reservationCode} (HU-10): con el token del enlace (X-Order-Access-Token) o la cuenta que compró.</summary>
public sealed record GetOrderByReservationCodeQuery(string ReservationCode, string? AccessToken) : Query<OrderDetailDto>;

public sealed class GetOrderByReservationCodeQueryHandler(IOrderRepository orders, IContractRepository contracts, IUserContextProvider users, OrderDetailMapper mapper)
    : QueryHandler<GetOrderByReservationCodeQuery, OrderDetailDto>
{
    public override async Task<OrderDetailDto> Handle(GetOrderByReservationCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var order = await OrderAccess.Find(orders, users, query.ReservationCode, query.AccessToken, cancellationToken);
        var contract = await contracts.GetById(order.ContractId, cancellationToken);
        return await mapper.Map(order, contract, cancellationToken);
    }
}

/// <summary>QR de recogida en SVG y código de verificación.</summary>
public sealed record PickupCodeDto(string QrSvg, string VerificationCode, DateTime PickupAvailableFrom, PickupPointDto? PickupPoint);

/// <summary>Dibuja un QR en SVG (QRCoder en infraestructura).</summary>
public interface IQrCodeRenderer
{
    string Svg(string content);
}

/// <summary>GET ~/orders/{reservationCode}/pickup-code: 404 hasta el pago y en pedidos entregados o cancelados.</summary>
public sealed record GetOrderPickupCodeQuery(string ReservationCode, string? AccessToken) : Query<PickupCodeDto>;

public sealed class GetOrderPickupCodeQueryHandler(
    IOrderRepository orders,
    IUserContextProvider users,
    ISecretProtector protector,
    IQrCodeRenderer qr,
    ICatalogReadRepository catalog) : QueryHandler<GetOrderPickupCodeQuery, PickupCodeDto>
{
    public override async Task<PickupCodeDto> Handle(GetOrderPickupCodeQuery query, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(query);
        var order = await OrderAccess.Find(orders, users, query.ReservationCode, query.AccessToken, cancellationToken);
        if (order.PickupCodeProtected is null || order.Status is OrderStatus.Delivered or OrderStatus.Cancelled or OrderStatus.Refunded)
        {
            throw new NotFoundException("PickupCode", query.ReservationCode);
        }

        var point = await catalog.FindPickupPoint(order.PickupPointId, cancellationToken);
        return new PickupCodeDto(qr.Svg(protector.Unprotect(order.PickupCodeProtected)), order.PickupVerificationCode!, order.PickupAvailableFrom!.Value, point);
    }
}
