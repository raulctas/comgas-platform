using System.Reflection;
using ArchUnitNET.Domain;
using ArchUnitNET.Fluent;
using ArchUnitNET.MSTestV2;
using Comgas.Application;
using Comgas.BuildingBlocks.Application.Messaging;
using Comgas.BuildingBlocks.Domain.Entities;
using Comgas.BuildingBlocks.Host.Controllers;
using Comgas.Common;
using Comgas.Domain;
using Comgas.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using static ArchUnitNET.Fluent.ArchRuleDefinition;
using Assembly = System.Reflection.Assembly;

namespace Comgas.Architecture.Tests;

/// <summary>
/// Reglas de arquitectura (MS-13 a MS-18). Las dependencias entre capas se comprueban con ArchUnitNET; las referencias
/// a frameworks externos y la forma de las entidades, por reflexión sobre los ensamblados compilados.
/// </summary>
[TestClass]
public sealed class TestArchitecture
{
    private static readonly Assembly BuildingBlocksDomain = typeof(Entity).Assembly;
    private static readonly Assembly BuildingBlocksApplication = typeof(Mediator).Assembly;
    private static readonly Assembly BuildingBlocksHost = typeof(ComgasController).Assembly;
    private static readonly Assembly Host = Assembly.Load(new AssemblyName("Comgas.Host"));

    private static readonly Assembly[] Modules =
    [
        CommonAssembly.Reference,
        DomainAssembly.Reference,
        ApplicationAssembly.Reference,
        InfrastructureAssembly.Reference,
    ];

    private static readonly ArchUnitNET.Domain.Architecture Architecture = new ArchUnitNET.Loader.ArchLoader()
        .LoadAssemblies([.. Modules, BuildingBlocksDomain, BuildingBlocksApplication, BuildingBlocksHost, Host])
        .Build();

    private static readonly IObjectProvider<IType> DomainLayer = Types().That().ResideInAssembly(DomainAssembly.Reference, BuildingBlocksDomain);

    private static readonly IObjectProvider<IType> ApplicationLayer =
        Types().That().ResideInAssembly(ApplicationAssembly.Reference, BuildingBlocksApplication);

    private static readonly IObjectProvider<IType> InfrastructureLayer = Types().That().ResideInAssembly(InfrastructureAssembly.Reference);

    [TestMethod]
    public void DomainDoesNotReferenceApplication() =>
        Types().That().Are(DomainLayer).Should().NotDependOnAny(ApplicationLayer).Check(Architecture);

    [TestMethod]
    public void DomainDoesNotReferenceInfrastructure() =>
        Types().That().Are(DomainLayer).Should().NotDependOnAny(InfrastructureLayer).Check(Architecture);

    [TestMethod]
    public void ApplicationDoesNotReferenceInfrastructure() =>
        Types().That().Are(ApplicationLayer).Should().NotDependOnAny(InfrastructureLayer).Check(Architecture);

    [TestMethod]
    public void DomainDoesNotUseEntityFrameworkCore()
    {
        AssertNoReferenceTo(DomainAssembly.Reference, "Microsoft.EntityFrameworkCore");
        AssertNoReferenceTo(BuildingBlocksDomain, "Microsoft.EntityFrameworkCore");
    }

    [TestMethod]
    public void DomainDoesNotUseAspNetCore()
    {
        AssertNoReferenceTo(DomainAssembly.Reference, "Microsoft.AspNetCore");
        AssertNoReferenceTo(BuildingBlocksDomain, "Microsoft.AspNetCore");
    }

    [TestMethod]
    public void ApplicationDoesNotUseAspNetCore()
    {
        AssertNoReferenceTo(ApplicationAssembly.Reference, "Microsoft.AspNetCore");
        AssertNoReferenceTo(BuildingBlocksApplication, "Microsoft.AspNetCore");
    }

    [TestMethod]
    public void ApplicationDoesNotUseEntityFrameworkCore()
    {
        AssertNoReferenceTo(ApplicationAssembly.Reference, "Microsoft.EntityFrameworkCore");
        AssertNoReferenceTo(BuildingBlocksApplication, "Microsoft.EntityFrameworkCore");
    }

    [TestMethod]
    public void ControllersOnlyUseMediator()
    {
        var controllers = Classes().That().AreAssignableTo(typeof(ComgasController)).And().AreNotAbstract();
        CheckWhenAny(
            controllers,
            Classes().That().Are(controllers).Should().NotDependOnAny(Types().That().HaveNameEndingWith("Repository"))
                .AndShould().NotDependOnAny(Types().That().HaveNameEndingWith("UnitOfWork")));
    }

    [TestMethod]
    public void HandlersAreSealed()
    {
        var handlers = Classes().That().ResideInAssembly(ApplicationAssembly.Reference, InfrastructureAssembly.Reference)
            .And().HaveNameEndingWith("Handler").And().AreNotAbstract();
        CheckWhenAny(handlers, Classes().That().Are(handlers).Should().BeSealed());
    }

    /// <summary>El registro de servicios (namespaces DependencyInjection) es código de composición y puede usar el contenedor.</summary>
    [TestMethod]
    public void NoServiceLocatorOutsideHost() =>
        Types().That().ResideInAssembly(DomainAssembly.Reference, ApplicationAssembly.Reference, InfrastructureAssembly.Reference)
            .And().DoNotResideInNamespace(@"^Comgas\.\w+\.DependencyInjection$", useRegularExpressions: true)
            .Should().NotDependOnAny("System.IServiceProvider")
            .Check(Architecture);

    /// <summary>Cada acción de la API declara su política o que es anónima; lo que no declara nada exigiría sesión sin decirlo.</summary>
    [TestMethod]
    public void EndpointsDeclareTheirPolicy()
    {
        var undeclared = Host.GetTypes()
            .Where(type => typeof(ControllerBase).IsAssignableFrom(type) && !type.IsAbstract)
            .SelectMany(type => type.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
                .Where(action => !DeclaresAccess(type) && !DeclaresAccess(action))
                .Select(action => $"{type.Name}.{action.Name}"))
            .ToArray();

        Assert.AreEqual(0, undeclared.Length, $"Actions without [Authorize(Policy)] or [AllowAnonymous]: {string.Join(", ", undeclared)}");
    }

    [TestMethod]
    public void EntitiesHaveNoPublicSetters()
    {
        var publicSetters = EntityTypes()
            .SelectMany(type => type.GetProperties(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly))
            .Where(property => property.SetMethod?.IsPublic == true)
            .Select(property => $"{property.DeclaringType!.Name}.{property.Name}")
            .ToArray();

        Assert.AreEqual(0, publicSetters.Length, $"Properties with public setters: {string.Join(", ", publicSetters)}");
    }

    [TestMethod]
    public void EntitiesInheritFromAuditableEntity()
    {
        var notAuditable = DomainAssembly.Reference.GetTypes()
            .Where(type => type.IsClass && type.Namespace?.Split('.').Contains("Entities") == true)
            .Where(type => !typeof(IAuditableEntity).IsAssignableFrom(type))
            .Select(type => type.FullName)
            .ToArray();

        Assert.AreEqual(0, notAuditable.Length, $"Entities without auditing: {string.Join(", ", notAuditable)}");
    }

    private static bool DeclaresAccess(MemberInfo member) =>
        member.IsDefined(typeof(AllowAnonymousAttribute), inherit: true) || member.IsDefined(typeof(AuthorizeAttribute), inherit: true);

    private static IEnumerable<Type> EntityTypes() =>
        DomainAssembly.Reference.GetTypes().Where(type => typeof(IAuditableEntity).IsAssignableFrom(type));

    private static void AssertNoReferenceTo(Assembly assembly, string forbiddenPrefix)
    {
        var references = assembly.GetReferencedAssemblies()
            .Select(reference => reference.Name!)
            .Where(name => name.StartsWith(forbiddenPrefix, StringComparison.Ordinal))
            .ToArray();

        Assert.AreEqual(0, references.Length, $"{assembly.GetName().Name} references {string.Join(", ", references)}");
    }

    /// <summary>Las reglas sobre conjuntos que aún están vacíos (no hay controllers ni handlers) se comprueban cuando existan.</summary>
    private static void CheckWhenAny(IObjectProvider<IType> subjects, IArchRule rule)
    {
        if (subjects.GetObjects(Architecture).Any())
        {
            rule.Check(Architecture);
        }
    }
}
