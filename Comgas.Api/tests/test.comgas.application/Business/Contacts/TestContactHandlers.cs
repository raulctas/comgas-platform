using Comgas.Application.Business.Contacts;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Testing;
using Comgas.Domain;
using Comgas.Domain.Contacts;
using Comgas.Domain.Contracts;
using Moq;

namespace Comgas.Application.Tests.Business.Contacts;

internal static class ContactSamples
{
    public static Contact Pedro(Guid owner) => new(owner, "Pedro Gómez", new NationalId("90010154321"), new PhoneNumber("+5359999999"));
}

[TestClass]
public sealed class TestGetContactsQueryHandler : QueryHandlerTesterBase<GetContactsQueryHandler>
{
    [TestMethod]
    public async Task HandleReturnsTheContactsOfTheAccount()
    {
        var owner = Guid.CreateVersion7();
        var contact = ContactSamples.Pedro(owner);
        GetMock<IUserContextProvider>().Setup(users => users.GetRequiredUserId()).Returns(owner);
        GetMock<IContactRepository>().Setup(contacts => contacts.GetByOwner(owner, CancellationToken)).ReturnsAsync([contact]);

        var found = await Sut.Handle(new GetContactsQuery(), CancellationToken);

        Assert.AreEqual(new ContactDto(contact.Id, "Pedro Gómez", "90010154321", "+5359999999"), found.Single());
    }
}

[TestClass]
public sealed class TestCreateContactCommandHandler : CommandHandlerTesterBase<CreateContactCommandHandler>
{
    [TestMethod]
    public async Task HandleAddsTheContactToTheAccount()
    {
        var owner = Guid.CreateVersion7();
        Contact? inserted = null;
        GetMock<IUserContextProvider>().Setup(users => users.GetRequiredUserId()).Returns(owner);
        GetMock<IContactRepository>().Setup(contacts => contacts.Insert(It.IsAny<Contact>())).Callback<Contact>(contact => inserted = contact);

        var created = await Sut.Handle(new CreateContactCommand { FullName = " Pedro Gómez ", NationalId = "90010154321", Phone = "+53 5 999 9999" }, CancellationToken);

        Assert.AreEqual(owner, inserted!.OwnerUserId);
        Assert.AreEqual(new ContactDto(inserted.Id, "Pedro Gómez", "90010154321", "+5359999999"), created);
        VerifyCommitted();
        var wrong = await Assert.ThrowsExceptionAsync<ComgasException>(() => Sut.Handle(new CreateContactCommand { FullName = "Pedro", NationalId = "123", Phone = "+5359999999" }, CancellationToken));
        Assert.AreEqual(ComgasErrors.InvalidNationalId, wrong.ErrorType);
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }
}

[TestClass]
public sealed class TestUpdateContactCommandHandler : CommandHandlerTesterBase<UpdateContactCommandHandler>
{
    [TestMethod]
    public async Task HandleCorrectsOnlyAContactOfTheAccount()
    {
        var owner = Guid.CreateVersion7();
        var contact = ContactSamples.Pedro(owner);
        var stranger = ContactSamples.Pedro(Guid.CreateVersion7());
        GetMock<IUserContextProvider>().Setup(users => users.GetRequiredUserId()).Returns(owner);
        GetMock<IContactRepository>().Setup(contacts => contacts.FindById(contact.Id, CancellationToken)).ReturnsAsync(contact);
        GetMock<IContactRepository>().Setup(contacts => contacts.FindById(stranger.Id, CancellationToken)).ReturnsAsync(stranger);
        var command = new UpdateContactCommand { ContactId = contact.Id, FullName = "Pedro Gómez Díaz", NationalId = "90010154321", Phone = "+5351111111" };

        await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(command with { ContactId = stranger.Id }, CancellationToken));
        await Assert.ThrowsExceptionAsync<NotFoundException>(() => Sut.Handle(command with { ContactId = Guid.CreateVersion7() }, CancellationToken));
        VerifyNotCommitted();
        var updated = await Sut.Handle(command, CancellationToken);

        Assert.AreEqual(new ContactDto(contact.Id, "Pedro Gómez Díaz", "90010154321", "+5351111111"), updated);
        VerifyCommitted();
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }
}

[TestClass]
public sealed class TestDeleteContactCommandHandler : CommandHandlerTesterBase<DeleteContactCommandHandler>
{
    [TestMethod]
    public async Task HandleDeletesTheContact()
    {
        var owner = Guid.CreateVersion7();
        var contact = ContactSamples.Pedro(owner);
        GetMock<IUserContextProvider>().Setup(users => users.GetRequiredUserId()).Returns(owner);
        GetMock<IContactRepository>().Setup(contacts => contacts.FindById(contact.Id, CancellationToken)).ReturnsAsync(contact);

        await Sut.Handle(new DeleteContactCommand(contact.Id), CancellationToken);

        Assert.IsTrue(contact.Deleted);
        VerifyCommitted();
        await Assert.ThrowsExceptionAsync<ArgumentNullException>(() => Sut.Handle(null!, CancellationToken));
    }
}
