using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.Domain.Common;
using Comgas.Domain.Payments;

namespace Comgas.Domain.Tests.Payments;

/// <summary>Un intento de cobro: termina una sola vez y por el importe del pedido.</summary>
[TestClass]
public sealed class TestPayment
{
    private static readonly DateTime At = new(2027, 1, 10, 10, 0, 0, DateTimeKind.Utc);

    [TestMethod]
    [DataRow(true, PaymentStatus.Succeeded)]
    [DataRow(false, PaymentStatus.Failed)]
    public void TheResultIsKeptOnceAndARepeatedNotificationChangesNothing(bool succeeded, PaymentStatus expected)
    {
        var order = Guid.CreateVersion7();
        var payment = Payment.Start(order, Money.Dollars(105), PaymentProvider.Fake);
        Assert.AreEqual((order, PaymentKind.Payment, PaymentProvider.Fake, PaymentStatus.Pending), (payment.OrderId, payment.Kind, payment.Provider, payment.Status));

        Assert.IsTrue(payment.Complete(succeeded, "R-1", Money.Dollars(105), "{}", At));
        Assert.IsFalse(payment.Complete(succeeded, "R-1", Money.Dollars(105), "{\"otra\":1}", At.AddHours(1)));

        Assert.AreEqual((expected, "R-1", "{}", At), (payment.Status, payment.ProviderReference, payment.ProviderNotification, payment.CompletedAt));
        Assert.AreEqual(ComgasErrors.PaymentAlreadyCompleted, Error(() => payment.Complete(!succeeded, "R-1", Money.Dollars(105), "{}", At)));
        Assert.AreEqual(ComgasErrors.PaymentAlreadyCompleted, Error(() => payment.Complete(succeeded, "R-2", Money.Dollars(105), "{}", At)));
    }

    [TestMethod]
    public void AnotherAmountIsNotAccepted()
    {
        var payment = Payment.Start(Guid.CreateVersion7(), Money.Dollars(105), PaymentProvider.Fake);

        Assert.AreEqual(ComgasErrors.PaymentAmountMismatch, Error(() => payment.Complete(true, "R-1", Money.Dollars(1), "{}", At)));
        Assert.AreEqual(ComgasErrors.PaymentAmountMismatch, Error(() => payment.Complete(true, "R-1", new Money(105, "EUR"), "{}", At)));
        Assert.AreEqual(PaymentStatus.Pending, payment.Status);
    }

    private static ComgasErrorType? Error(Action action)
    {
        try
        {
            action();
            return null;
        }
        catch (ComgasException exception)
        {
            return exception.ErrorType;
        }
    }
}
