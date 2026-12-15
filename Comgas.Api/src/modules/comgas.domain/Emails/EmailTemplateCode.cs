namespace Comgas.Domain.Emails;

/// <summary>Claves de los correos (pestaña Correos de la definición). Cada una tiene su plantilla en español e inglés.</summary>
public static class EmailTemplateCode
{
    public const string ContractCreated = "contract.created";
    public const string AccountVerify = "account.verify";
    public const string AccountReset = "account.reset";
    public const string OrderPaid = "order.paid";
    public const string OrderInvoiceIssued = "order.invoice_issued";
    public const string OrderPaymentFailed = "order.payment_failed";
    public const string OrderInWarehouse = "order.in_warehouse";
    public const string OrderReadyForPickup = "order.ready_for_pickup";
    public const string OrderDelivered = "order.delivered";
    public const string OrderIncident = "order.incident";
    public const string OrderNotCollected = "order.not_collected";
    public const string OrderPickupPointChanged = "order.pickup_point_changed";
    public const string OrderCancelled = "order.cancelled";
    public const string OrderRefunded = "order.refunded";
    public const string OrderAccessLink = "order.access_link";
    public const string ComplaintReceived = "complaint.received";
    public const string ComplaintReplied = "complaint.replied";
    public const string StaffInvite = "staff.invite";
    public const string StaffDailySummary = "staff.daily_summary";
    public const string StaffNewComplaint = "staff.new_complaint";
    public const string StaffInvoiceRejected = "staff.invoice_rejected";
    public const string CommercialContractCreated = "commercial.contract_created";
    public const string CommercialOrderPaid = "commercial.order_paid";
    public const string CommercialDailyConciliation = "commercial.daily_conciliation";

    public static IReadOnlyList<string> All { get; } =
    [
        ContractCreated, AccountVerify, AccountReset, OrderPaid, OrderInvoiceIssued, OrderPaymentFailed, OrderInWarehouse,
        OrderReadyForPickup, OrderDelivered, OrderIncident, OrderNotCollected, OrderPickupPointChanged, OrderCancelled,
        OrderRefunded, OrderAccessLink, ComplaintReceived, ComplaintReplied, StaffInvite, StaffDailySummary,
        StaffNewComplaint, StaffInvoiceRejected, CommercialContractCreated, CommercialOrderPaid, CommercialDailyConciliation,
    ];
}
