using Comgas.BuildingBlocks.Domain.Exceptions;

namespace Comgas.Domain;

/// <summary>Códigos de error de negocio de Comgas (DOM-14). La API los devuelve como code en Problem Details.</summary>
public static class ComgasErrors
{
    public static readonly ComgasErrorType EmailNotFailed = new(nameof(EmailNotFailed));
    public static readonly ComgasErrorType ProductInvalidPrice = new(nameof(ProductInvalidPrice));
    public static readonly ComgasErrorType MunicipalityNotActive = new(nameof(MunicipalityNotActive));
    public static readonly ComgasErrorType InvalidOpeningHours = new(nameof(InvalidOpeningHours));
    public static readonly ComgasErrorType ContractNotActive = new(nameof(ContractNotActive));
    public static readonly ComgasErrorType ContractInvalidStatusTransition = new(nameof(ContractInvalidStatusTransition));
    public static readonly ComgasErrorType TermsNotAccepted = new(nameof(TermsNotAccepted));
    public static readonly ComgasErrorType InvalidNationalId = new(nameof(InvalidNationalId));
    public static readonly ComgasErrorType InvalidPhoneNumber = new(nameof(InvalidPhoneNumber));
    public static readonly ComgasErrorType OrderWithoutLines = new(nameof(OrderWithoutLines));
    public static readonly ComgasErrorType OrderCurrencyMismatch = new(nameof(OrderCurrencyMismatch));
    public static readonly ComgasErrorType OrderInvalidStatusTransition = new(nameof(OrderInvalidStatusTransition));
    public static readonly ComgasErrorType NoteRequired = new(nameof(NoteRequired));
    public static readonly ComgasErrorType PickupPointNotActive = new(nameof(PickupPointNotActive));
    public static readonly ComgasErrorType PickupPointNotFound = new(nameof(PickupPointNotFound));
    public static readonly ComgasErrorType ProductNotAvailableAtPickupPoint = new(nameof(ProductNotAvailableAtPickupPoint));
    public static readonly ComgasErrorType ProductSoldOut = new(nameof(ProductSoldOut));
    public static readonly ComgasErrorType InvalidBackOnSaleDate = new(nameof(InvalidBackOnSaleDate));
    public static readonly ComgasErrorType CylinderLimitExceeded = new(nameof(CylinderLimitExceeded));
    public static readonly ComgasErrorType RefillExceedsHeldCylinders = new(nameof(RefillExceedsHeldCylinders));
    public static readonly ComgasErrorType CylinderHeldByAnotherContract = new(nameof(CylinderHeldByAnotherContract));
    public static readonly ComgasErrorType CylinderNotInOrder = new(nameof(CylinderNotInOrder));
    public static readonly ComgasErrorType CylinderUnderweight = new(nameof(CylinderUnderweight));
    public static readonly ComgasErrorType CollectorNotAuthorized = new(nameof(CollectorNotAuthorized));
    public static readonly ComgasErrorType CylinderTareRequired = new(nameof(CylinderTareRequired));
    public static readonly ComgasErrorType DeliveredCylinderMismatch = new(nameof(DeliveredCylinderMismatch));
    public static readonly ComgasErrorType ReturnedCylinderMismatch = new(nameof(ReturnedCylinderMismatch));
    public static readonly ComgasErrorType OrderAtAnotherPickupPoint = new(nameof(OrderAtAnotherPickupPoint));
    public static readonly ComgasErrorType OrderAlreadyDelivered = new(nameof(OrderAlreadyDelivered));
    public static readonly ComgasErrorType PickupCodeMismatch = new(nameof(PickupCodeMismatch));
    public static readonly ComgasErrorType PickupNotYetAvailable = new(nameof(PickupNotYetAvailable));
    public static readonly ComgasErrorType PaymentNotAvailable = new(nameof(PaymentNotAvailable));
    public static readonly ComgasErrorType PaymentAlreadyCompleted = new(nameof(PaymentAlreadyCompleted));
    public static readonly ComgasErrorType PaymentAmountMismatch = new(nameof(PaymentAmountMismatch));
    public static readonly ComgasErrorType PaymentGatewayError = new(nameof(PaymentGatewayError));
    public static readonly ComgasErrorType RefundExceedsPaidAmount = new(nameof(RefundExceedsPaidAmount));
    public static readonly ComgasErrorType RefundNeedsCancellation = new(nameof(RefundNeedsCancellation));
    public static readonly ComgasErrorType InvalidSignature = new(nameof(InvalidSignature));
    public static readonly ComgasErrorType InvalidCredentials = new(nameof(InvalidCredentials));
    public static readonly ComgasErrorType AccountLocked = new(nameof(AccountLocked));
    public static readonly ComgasErrorType TwoFactorCodeRequired = new(nameof(TwoFactorCodeRequired));
    public static readonly ComgasErrorType InvalidTwoFactorCode = new(nameof(InvalidTwoFactorCode));
    public static readonly ComgasErrorType TwoFactorSetupRequired = new(nameof(TwoFactorSetupRequired));
    public static readonly ComgasErrorType TwoFactorAlreadyEnabled = new(nameof(TwoFactorAlreadyEnabled));
    public static readonly ComgasErrorType InvalidToken = new(nameof(InvalidToken));
    public static readonly ComgasErrorType EmailAlreadyConfirmed = new(nameof(EmailAlreadyConfirmed));
    public static readonly ComgasErrorType EmailNotConfirmed = new(nameof(EmailNotConfirmed));
    public static readonly ComgasErrorType CannotDeactivateYourself = new(nameof(CannotDeactivateYourself));
    public static readonly ComgasErrorType CannotChangeOwnRole = new(nameof(CannotChangeOwnRole));
    public static readonly ComgasErrorType InvitationAlreadyAccepted = new(nameof(InvitationAlreadyAccepted));
    public static readonly ComgasErrorType CustomerHasPendingOrders = new(nameof(CustomerHasPendingOrders));
}
