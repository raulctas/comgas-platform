using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Domain.Events;

namespace Comgas.Integration.Tests.Samples;

internal sealed record SampleOrderPlaced(DateTime OccurredAt, Guid OrderId) : DomainEvent(OccurredAt);

internal sealed record SampleOrderPlacing(DateTime OccurredAt, Guid OrderId) : DomainEvent(OccurredAt)
{
    public override bool IsEager => true;
}

internal sealed record SamplePrice(decimal Amount, string Currency);

internal enum SampleColor : byte
{
    Red = 1,
    LightBlue = 2,
}

internal enum SampleIntColor
{
    Red = 1,
}

/// <summary>Raíz con todo lo que cubren las convenciones: entidades internas, tipo complejo, varias FK y Row_Version.</summary>
internal sealed class SampleOrder : AggregateRoot, IHasRowVersion
{
    private readonly List<SampleLine> _lines = [];

    public SampleOrder(string code, string title, decimal amount)
    {
        Code = code;
        Title = title;
        Price = new SamplePrice(amount, "USD");
        Country = "CU";
        DepositCurrency = "USD";
    }

    public SampleOrder(Guid id, string code, string title, decimal amount)
        : base(id)
    {
        Code = code;
        Title = title;
        Price = new SamplePrice(amount, "USD");
        Country = "CU";
        DepositCurrency = "USD";
    }

    /// <summary>Para EF Core.</summary>
    private SampleOrder()
    {
        Code = string.Empty;
        Title = string.Empty;
        Price = new SamplePrice(0, "USD");
        Country = string.Empty;
        DepositCurrency = string.Empty;
    }

    public string Code { get; private set; }

    public string Title { get; private set; }

    public SamplePrice Price { get; private set; }

    public string Country { get; private set; }

    public decimal DepositAmount { get; private set; }

    public string DepositCurrency { get; private set; }

    public decimal WeightKilograms { get; private set; }

    public decimal? TareWeightKilograms { get; private set; }

    public DateTime? ShippedAt { get; private set; }

    public Guid? CustomerId { get; private set; }

    public Guid? ReferrerId { get; private set; }

    public string? SettingKey { get; private set; }

    public int RowVersion { get; private set; }

    public IReadOnlyList<SampleLine> Lines => _lines;

    public static SampleOrder Place(string code, string title, decimal amount, DateTime now)
    {
        var order = new SampleOrder(code, title, amount);
        order.AddDomainEvent(new SampleOrderPlacing(now, order.Id));
        order.AddDomainEvent(new SampleOrderPlaced(now, order.Id));
        return order;
    }

    public SampleLine AddLine(string product)
    {
        var line = new SampleLine(Id, product);
        _lines.Add(line);
        return line;
    }

    public void Rename(string title) => Title = title;

    public void Ship(DateTime at) => ShippedAt = at;

    public void Reprice(decimal amount) => Price = new SamplePrice(amount, Price.Currency);

    public void AssignTo(Guid customerId, Guid? referrerId, string? settingKey)
    {
        CustomerId = customerId;
        ReferrerId = referrerId;
        SettingKey = settingKey;
    }

    protected override IEnumerable<IEntity> GetChildEntities() => _lines;
}

internal sealed class SampleLine : Entity
{
    public SampleLine(Guid sampleOrderId, string product)
    {
        SampleOrderId = sampleOrderId;
        Product = product;
    }

    /// <summary>Para EF Core.</summary>
    private SampleLine()
    {
        Product = string.Empty;
    }

    public Guid SampleOrderId { get; private set; }

    public string Product { get; private set; }
}

internal sealed class SampleCustomer(string name) : AggregateRoot
{
    public string Name { get; private set; } = name;
}

/// <summary>Sin auditoría y con clave de texto: no es una entidad de Comgas, pero las convenciones deben respetarla.</summary>
internal sealed class SampleSetting(string key, string value)
{
    public string Key { get; private set; } = key;

    public string Value { get; private set; } = value;
}

internal class SampleNote(string text) : AggregateRoot
{
    public string Text { get; private set; } = text;
}

internal sealed class SampleUrgentNote(string text) : SampleNote(text);
