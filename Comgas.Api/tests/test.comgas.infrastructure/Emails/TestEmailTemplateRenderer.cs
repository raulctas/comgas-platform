using System.Text.Json;
using System.Text.RegularExpressions;
using Comgas.Domain.Emails;
using Comgas.Infrastructure.Emails;
using Microsoft.Extensions.Options;

namespace Comgas.Infrastructure.Tests.Emails;

[TestClass]
public sealed partial class TestEmailTemplateRenderer
{
    private static readonly EmailOptions Options = new()
    {
        FromAddress = "pedidos@comgas.example",
        WebUrl = "https://comgas.example",
        ContactPhone = "+53 7 000 0000",
        SellerTaxId = "130000000",
    };

    private readonly EmailTemplateRenderer _renderer = new(Microsoft.Extensions.Options.Options.Create(Options));

    [TestMethod]
    public void EveryEmailHasItsTemplateInSpanishAndEnglish()
    {
        var expected = EmailTemplateCode.All.SelectMany(code => EmailLanguage.All.Select(language => $"{code}.{language}")).Order().ToList();

        CollectionAssert.AreEqual(expected, EmailTemplateRenderer.TemplateNames.Order().ToList());
    }

    [TestMethod]
    public void EveryTemplateRendersWithItsData()
    {
        foreach (var code in EmailTemplateCode.All)
        {
            foreach (var language in EmailLanguage.All)
            {
                var source = Source($"{code}.{language}");
                var data = Placeholder().Matches(source).Select(match => match.Groups[1].Value).Distinct().ToDictionary(key => key, key => $"<{key}>");

                var email = _renderer.Render(code, language, JsonSerializer.Serialize(data));

                Assert.IsFalse(email.Subject.Contains('{', StringComparison.Ordinal), $"{code}.{language}: {email.Subject}");
                StringAssert.Contains(email.HtmlBody, $"<html lang=\"{language}\">");
                StringAssert.Contains(email.HtmlBody, "130000000");
                Assert.IsFalse(email.HtmlBody.Contains("<payerName>", StringComparison.Ordinal), "Values are HTML-encoded.");
                StringAssert.Contains(email.TextBody, "+53 7 000 0000");
            }
        }
    }

    [TestMethod]
    public void RenderFillsTheTemplateInTheEmailLanguage()
    {
        var data = """{"holderName":"Ana <Pérez>","contractNumber":"C-0001"}""";

        var spanish = _renderer.Render(EmailTemplateCode.ContractCreated, "es", data);
        var english = _renderer.Render(EmailTemplateCode.ContractCreated, "en", data);
        var unknown = _renderer.Render(EmailTemplateCode.ContractCreated, "fr", data);

        Assert.AreEqual("Ya puedes recibir gas de COMGAS", spanish.Subject);
        Assert.AreEqual("You can now receive gas from COMGAS", english.Subject);
        Assert.AreEqual(spanish.Subject, unknown.Subject);
        StringAssert.Contains(spanish.HtmlBody, "Ana &lt;P&#233;rez&gt;");
        StringAssert.Contains(spanish.HtmlBody, "<strong>C-0001</strong>");
        StringAssert.Contains(spanish.HtmlBody, "href=\"https://comgas.example/how-it-works\"");
        StringAssert.StartsWith(spanish.TextBody, "Hola Ana <Pérez>:");
        StringAssert.Contains(spanish.TextBody, "Tu contrato de servicio es el C-0001.");
        StringAssert.Contains(spanish.TextBody, "Cómo funciona: https://comgas.example/how-it-works");
        StringAssert.Contains(spanish.TextBody, "https://comgas.example/faq");
        StringAssert.Contains(english.TextBody, "ENERGY & COMGAS SRL, RNC 130000000");
    }

    [TestMethod]
    public void ConditionalParagraphsAndSubjectsFollowTheData()
    {
        var invoice = _renderer.Render(EmailTemplateCode.OrderInvoiceIssued, "es", """{"payerName":"Ana","invoiceNumber":"E310000000001","reservationCode":"R1","orderUrl":"u"}""");
        var creditNote = _renderer.Render(
            EmailTemplateCode.OrderInvoiceIssued,
            "es",
            """{"payerName":"Ana","invoiceNumber":"","creditNoteNumber":"E340000000001","refundAmount":12.5,"originalInvoiceNumber":"E310000000001","reservationCode":"R1","orderUrl":"u"}""");

        Assert.AreEqual("Factura E310000000001 de tu pedido R1", invoice.Subject);
        Assert.IsFalse(invoice.TextBody.Contains("nota de crédito", StringComparison.Ordinal));
        Assert.AreEqual("Nota de crédito E340000000001 de tu pedido R1", creditNote.Subject);
        StringAssert.Contains(creditNote.TextBody, "que anula 12.5 USD de la factura E310000000001.");
        Assert.IsFalse(creditNote.TextBody.Contains("Adjuntamos la factura", StringComparison.Ordinal));
    }

    [TestMethod]
    public void ImagesAndListsOnlyChangeTheHtml()
    {
        var data = JsonSerializer.Serialize(new Dictionary<string, string>
        {
            ["reservationCode"] = "R1",
            ["contractNumber"] = "C1",
            ["holderName"] = "Ana",
            ["services"] = "2 x 10 kg",
            ["pickupPointName"] = "Punto 1",
            ["pickupFrom"] = "16/12",
            ["amount"] = "20.00",
            ["gatewayReference"] = "G1",
        });

        var email = _renderer.Render(EmailTemplateCode.CommercialOrderPaid, "es", data);

        StringAssert.Contains(email.HtmlBody, "<img src=\"cid:qr\"");
        StringAssert.Contains(email.HtmlBody, "<li>Código de reserva: R1</li>".Replace("ó", "&#243;", StringComparison.Ordinal));
        Assert.IsFalse(email.TextBody.Contains("[image:qr]", StringComparison.Ordinal));
        StringAssert.Contains(email.TextBody, "- Código de reserva: R1");
    }

    [TestMethod]
    public void MultilineValuesBecomeLineBreaks()
    {
        var email = _renderer.Render(EmailTemplateCode.StaffDailySummary, "es", """{"fullName":"Luis","date":"15/12","panelUrl":"p","summary":"Uno\nDos"}""");

        StringAssert.Contains(email.HtmlBody, "Uno<br>Dos");
        StringAssert.Contains(email.TextBody, "Uno\nDos");
    }

    [TestMethod]
    public void TheOrderButtonIsOnlyForTheAccountThatBoughtIt()
    {
        const string Data = "\"recipientName\":\"Ana\",\"holderName\":\"Luis\",\"reservationCode\":\"R1\",\"pickupPointName\":\"Punto\"";

        var account = _renderer.Render(EmailTemplateCode.OrderInWarehouse, "es", $"{{{Data},\"hasAccount\":\"1\"}}");
        var guest = _renderer.Render(EmailTemplateCode.OrderInWarehouse, "es", $"{{{Data},\"hasAccount\":\"\"}}");

        StringAssert.Contains(account.HtmlBody, "href=\"https://comgas.example/account/my-orders/R1\"");
        StringAssert.Contains(account.TextBody, "Ver mi pedido: https://comgas.example/account/my-orders/R1");
        Assert.IsFalse(guest.HtmlBody.Contains("my-orders", StringComparison.Ordinal));
        Assert.IsFalse(guest.TextBody.Contains("Ver mi pedido", StringComparison.Ordinal));
    }

    [TestMethod]
    public void FooterLeavesOutWhatIsNotConfigured()
    {
        var renderer = new EmailTemplateRenderer(Microsoft.Extensions.Options.Options.Create(new EmailOptions { WebUrl = "https://comgas.example" }));

        var email = renderer.Render(EmailTemplateCode.OrderAccessLink, "es", """{"payerName":"Ana","reservationCode":"R1","orderUrl":"u"}""");

        Assert.IsFalse(email.TextBody.Contains("Teléfono", StringComparison.Ordinal));
        StringAssert.EndsWith(email.TextBody, "ENERGY & COMGAS SRL");
        Assert.IsFalse(email.TextBody.Contains("RNC", StringComparison.Ordinal));
    }

    [TestMethod]
    public void RenderThrowsWhenTheTemplateOrTheDataIsWrong()
    {
        Assert.ThrowsException<InvalidOperationException>(() => _renderer.Render("order.unknown", "es", "{}"));
        Assert.ThrowsException<InvalidOperationException>(() => _renderer.Render(EmailTemplateCode.OrderAccessLink, "es", "[]"));
        var missing = Assert.ThrowsException<InvalidOperationException>(() => _renderer.Render(EmailTemplateCode.OrderAccessLink, "es", """{"payerName":"Ana"}"""));
        Assert.AreEqual("The email data has no 'reservationCode'.", missing.Message);
        Assert.ThrowsException<ArgumentNullException>(() => new EmailTemplateRenderer(null!));
    }

    [TestMethod]
    [DataRow("subject: S\nBody", "has no '---' line")]
    [DataRow("subject: S\nfrom: x\n---\nBody", "unknown header line 'from: x'")]
    [DataRow("subject: S\naction: no pipe\n---\nBody", "unknown header line 'action: no pipe'")]
    [DataRow("subject: S\nfrom\n---\nBody", "unknown header line 'from'")]
    [DataRow("subject?key: S\n---\nBody", "has no subject")]
    public void ParseRejectsMalformedTemplates(string content, string message)
    {
        var exception = Assert.ThrowsException<FormatException>(() => EmailTemplate.Parse("test.es", content));

        StringAssert.Contains(exception.Message, message);
    }

    [TestMethod]
    public void ParseReadsHeaderAndParagraphs()
    {
        var template = EmailTemplate.Parse("test.es", "subject: Default\r\nsubject?a: With a\r\naction: Go | {url}\r\n\r\n---\r\nOne\r\n\r\n\r\nTwo\r\n");

        Assert.AreEqual(("a", "With a"), template.Subjects[0]);
        Assert.AreEqual(((string?)null, "Default"), template.Subjects[1]);
        Assert.AreEqual("Go", template.ActionText);
        Assert.AreEqual("{url}", template.ActionUrl);
        CollectionAssert.AreEqual(new[] { "One", "Two" }, template.Paragraphs.ToArray());
    }

    private static string Source(string name)
    {
        using var stream = typeof(EmailTemplateRenderer).Assembly.GetManifestResourceStream($"EmailTemplates.{name}.txt")!;
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    [GeneratedRegex(@"\{([A-Za-z][A-Za-z0-9]*)\}")]
    private static partial Regex Placeholder();
}
