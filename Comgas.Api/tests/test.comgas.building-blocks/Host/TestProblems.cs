using System.Globalization;
using Comgas.BuildingBlocks.Application.Users;
using Comgas.BuildingBlocks.Domain.Exceptions;
using Comgas.BuildingBlocks.Host.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Localization;
using Microsoft.AspNetCore.Mvc;

namespace Comgas.BuildingBlocks.Tests.Host;

[TestClass]
public sealed class TestProblems
{
    [TestMethod]
    [DataRow(400, "BadRequest")]
    [DataRow(401, "Unauthenticated")]
    [DataRow(403, "Forbidden")]
    [DataRow(404, "NotFound")]
    [DataRow(405, "MethodNotAllowed")]
    [DataRow(409, "Conflict")]
    [DataRow(429, "TooManyRequests")]
    [DataRow(500, "InternalError")]
    [DataRow(418, "Error")]
    public void ForStatusGivesTheGenericCode(int status, string code)
    {
        Assert.AreEqual(code, ProblemCodes.ForStatus(status));
    }

    [TestMethod]
    [DataRow(400, "La solicitud no es válida.", "The request is not valid.")]
    [DataRow(401, "Tienes que iniciar sesión.", "You need to sign in.")]
    [DataRow(403, "No tienes permiso para hacer esto.", "You are not allowed to do this.")]
    [DataRow(404, "No se ha encontrado.", "It was not found.")]
    [DataRow(405, "Este método no está permitido aquí.", "This method is not allowed here.")]
    [DataRow(409, "Choca con los datos actuales.", "It conflicts with the current data.")]
    [DataRow(429, "Demasiadas peticiones: inténtalo más tarde.", "Too many requests: try again later.")]
    [DataRow(500, "Algo ha fallado.", "Something went wrong.")]
    public void TitlesAreInSpanishOrEnglish(int status, string spanish, string english)
    {
        Assert.AreEqual(spanish, ProblemTitles.For(status, new CultureInfo("es")));
        Assert.AreEqual(english, ProblemTitles.For(status, new CultureInfo("en-GB")));
    }

    [TestMethod]
    public void TitlesNeedACulture()
    {
        Assert.ThrowsException<ArgumentNullException>(() => ProblemTitles.For(400, null!));
    }

    [TestMethod]
    public void BusinessErrorsKeepTheirCodeMessageAndDetails()
    {
        var details = new Dictionary<string, object?> { ["max"] = 2 };

        var withDetails = ExceptionProblemMapping.For(new ComgasException(new ComgasErrorType("CylinderLimitExceeded"), "Too many.", details))!;
        var withoutDetails = ExceptionProblemMapping.For(new ComgasException(ComgasErrorType.EntityCannotBeDeleted, "Cannot delete."))!;

        Assert.AreEqual(new ProblemMapping(400, "CylinderLimitExceeded", "Too many.", details), withDetails);
        Assert.IsNull(withoutDetails.Details);
        var conflict = ExceptionProblemMapping.For(new ConflictException(new ComgasErrorType("ContractNotActive"), "Suspended.", details))!;
        Assert.AreEqual(new ProblemMapping(409, "ContractNotActive", "Suspended.", details), conflict);
        var plainConflict = ExceptionProblemMapping.For(new ConflictException(new ComgasErrorType("ContractNotActive"), "Suspended."))!;
        Assert.AreEqual(new ProblemMapping(409, "ContractNotActive", "Suspended."), plainConflict);
    }

    public static IEnumerable<object[]> KnownErrors =>
    [
        [new NotFoundException("Order", 1), 404, "NotFound"],
        [new NotFoundException("Contract", "CG-2027-000101-7", new ComgasErrorType("ContractNotFound")), 404, "ContractNotFound"],
        [new ForbiddenException(), 403, "Forbidden"],
        [new UnauthenticatedException(), 401, "Unauthenticated"],
        [new ConcurrentUpdateException("Order", 1), 409, "ConcurrentUpdate"],
        [new DuplicateEntryException("Contract"), 409, "Duplicated"],
    ];

    [TestMethod]
    [DynamicData(nameof(KnownErrors))]
    public void KnownErrorsHaveTheirStatusAndCode(Exception exception, int status, string code)
    {
        var mapping = ExceptionProblemMapping.For(exception)!;

        Assert.AreEqual(status, mapping.StatusCode);
        Assert.AreEqual(code, mapping.Code);
        Assert.IsNull(mapping.Detail);
    }

    [TestMethod]
    public void UnknownErrorsHaveNoMapping()
    {
        Assert.IsNull(ExceptionProblemMapping.For(new InvalidOperationException("Database is down.")));
    }

    [TestMethod]
    public void CustomizeAddsTitleTraceIdAndGenericCode()
    {
        var context = ProblemContext(new ProblemDetails { Status = 404, Type = "https://tools.ietf.org/html/rfc9110#section-15.5.5" });

        WithCulture("en", () => ProblemDetailsExtensions.Customize(context));

        Assert.AreEqual("It was not found.", context.ProblemDetails.Title);
        Assert.AreEqual("trace-1", context.ProblemDetails.Extensions["traceId"]);
        Assert.AreEqual("NotFound", context.ProblemDetails.Extensions["code"]);
        Assert.IsNull(context.ProblemDetails.Type);
    }

    [TestMethod]
    public void CustomizeKeepsAnExistingCodeAndMarksValidationErrors()
    {
        var business = ProblemContext(new ProblemDetails { Status = 400, Extensions = { ["code"] = "CylinderLimitExceeded" } });
        var validation = ProblemContext(new HttpValidationProblemDetails { Status = 400 });

        ProblemDetailsExtensions.Customize(business);
        ProblemDetailsExtensions.Customize(validation);

        Assert.AreEqual("CylinderLimitExceeded", business.ProblemDetails.Extensions["code"]);
        Assert.AreEqual("Validation", validation.ProblemDetails.Extensions["code"]);
    }

    [TestMethod]
    public void CustomizeTakesTheStatusFromTheResponseWhenMissing()
    {
        var context = ProblemContext(new ProblemDetails());
        context.HttpContext.Response.StatusCode = 401;

        WithCulture("es", () => ProblemDetailsExtensions.Customize(context));

        Assert.AreEqual(401, context.ProblemDetails.Status);
        Assert.AreEqual("Tienes que iniciar sesión.", context.ProblemDetails.Title);
    }

    [TestMethod]
    public void CustomizeUsesTheRequestCultureWhenThereIsOne()
    {
        var context = ProblemContext(new ProblemDetails { Status = 404 });
        context.HttpContext.Features.Set<IRequestCultureFeature>(
            new RequestCultureFeature(new RequestCulture("en"), provider: null));

        WithCulture("es", () => ProblemDetailsExtensions.Customize(context));

        Assert.AreEqual("It was not found.", context.ProblemDetails.Title);
    }

    [TestMethod]
    public void AddComgasProblemDetailsNeedsServices()
    {
        Assert.ThrowsException<ArgumentNullException>(() => ProblemDetailsExtensions.AddComgasProblemDetails(null!));
    }

    private static ProblemDetailsContext ProblemContext(ProblemDetails problem) =>
        new() { HttpContext = new DefaultHttpContext { TraceIdentifier = "trace-1" }, ProblemDetails = problem };

    private static void WithCulture(string culture, Action action)
    {
        var previous = CultureInfo.CurrentUICulture;
        CultureInfo.CurrentUICulture = new CultureInfo(culture);
        try
        {
            action();
        }
        finally
        {
            CultureInfo.CurrentUICulture = previous;
        }
    }
}
