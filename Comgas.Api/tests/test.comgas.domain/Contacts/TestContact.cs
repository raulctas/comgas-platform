using Comgas.Domain.Contacts;
using Comgas.Domain.Contracts;
using Comgas.Domain.Orders;

namespace Comgas.Domain.Tests.Contacts;

[TestClass]
public sealed class TestContact
{
    private static readonly NationalId Carne = new("85010112345");
    private static readonly PhoneNumber Phone = new("+5351234567");

    [TestMethod]
    public void AContactKeepsWhoCollectsAndCanBeCorrected()
    {
        var owner = Guid.CreateVersion7();
        var contact = new Contact(owner, " María Pérez García ", Carne, Phone);

        Assert.AreEqual((owner, "María Pérez García", Carne, Phone), (contact.OwnerUserId, contact.FullName, contact.NationalId, contact.Phone));

        contact.Update("Pedro Gómez", new NationalId("90010154321"), new PhoneNumber("+5359999999"));

        Assert.AreEqual(("Pedro Gómez", "90010154321", "+5359999999"), (contact.FullName, contact.NationalId.Value, contact.Phone.Value));
    }

    [TestMethod]
    public void WrongDataIsRejected()
    {
        Assert.ThrowsException<ArgumentException>(() => new Contact(Guid.CreateVersion7(), " P ", Carne, Phone));
        Assert.ThrowsException<ArgumentException>(() => new Contact(Guid.CreateVersion7(), null!, Carne, Phone));
        Assert.ThrowsException<ArgumentException>(() => new Contact(Guid.CreateVersion7(), new string('a', 121), Carne, Phone));
        Assert.ThrowsException<ArgumentNullException>(() => new Contact(Guid.CreateVersion7(), "Pedro", null!, Phone));
        Assert.ThrowsException<ArgumentNullException>(() => new Contact(Guid.CreateVersion7(), "Pedro", Carne, null!));
    }

    [TestMethod]
    public void TheOrderCopiesTheContact()
    {
        var contact = new Contact(Guid.CreateVersion7(), "María Pérez García", Carne, Phone);

        var person = PickupPerson.From(contact);
        contact.Update("Otra persona", Carne, Phone);

        Assert.AreEqual(new PickupPerson(contact.Id, "María Pérez García", "85010112345", "+5351234567"), person);
        Assert.ThrowsException<ArgumentNullException>(() => PickupPerson.From(null!));
    }
}
