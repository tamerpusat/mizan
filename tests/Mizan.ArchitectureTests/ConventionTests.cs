using System.Reflection;
using FluentValidation;
using MediatR;
using Mizan.Ledger.Domain.Wallets;
using Mizan.UseCases;

namespace Mizan.ArchitectureTests;

/// <summary>Things that are easy to forget when adding a feature, and that no compiler would point out.</summary>
public sealed class ConventionTests
{
    private static readonly Type[] ApplicationTypes =
        [.. Assemblies.Applications.SelectMany(application => application).SelectMany(assembly => assembly.GetTypes())];

    private static readonly Type[] Requests =
        [.. ApplicationTypes.Where(type => type.IsAssignableTo(typeof(IBaseRequest)) && !type.IsInterface)];

    [Fact]
    public void Every_request_returns_a_result() =>
        Requests.Where(request => !ResponseOf(request).IsAssignableTo(typeof(Result))).ShouldBeEmpty();

    [Fact]
    public void Every_request_is_either_a_command_or_a_query() =>
        Requests.Where(request =>
                request.IsAssignableTo(typeof(ITransactionalRequest)) == Implements(request, typeof(IQuery<>)))
            .ShouldBeEmpty();

    [Fact]
    public void Handlers_and_validators_are_internal_and_sealed() =>
        ApplicationTypes
            .Where(type => type.Name.EndsWith("Handler", StringComparison.Ordinal)
                || type.Name.EndsWith("Validator", StringComparison.Ordinal))
            .Where(type => type.IsClass && (type.IsPublic || !type.IsSealed))
            .ShouldBeEmpty();

    /// <summary>Without this rule, all requests with an empty key would count as the same payment.</summary>
    [Fact]
    public void Every_idempotent_command_validates_its_key()
    {
        var commands = Requests.Where(request => request.IsAssignableTo(typeof(IIdempotentRequest))).ToList();

        commands.ShouldNotBeEmpty();
        commands.Where(command => !ValidatesKey(command)).ShouldBeEmpty();
    }

    [Fact]
    public void Domain_objects_cannot_be_changed_from_outside() =>
        typeof(Wallet).Assembly.GetTypes()
            .SelectMany(type => type.GetProperties())
            .Where(property => property.SetMethod is { IsPublic: true } setter && !IsInitOnly(setter))
            .ShouldBeEmpty();

    private static bool ValidatesKey(Type command)
    {
        var validator = ApplicationTypes.SingleOrDefault(type => type.IsAssignableTo(typeof(IValidator<>).MakeGenericType(command)));
        return validator is not null
            && ((IValidator)Activator.CreateInstance(validator)!).CreateDescriptor()
                .GetRulesForMember(nameof(IIdempotentRequest.IdempotencyKey)).Any();
    }

    private static Type ResponseOf(Type request) => request.GetInterfaces()
        .Single(type => type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IRequest<>))
        .GetGenericArguments()[0];

    private static bool Implements(Type type, Type openInterface) => type.GetInterfaces()
        .Any(candidate => candidate.IsGenericType && candidate.GetGenericTypeDefinition() == openInterface);

    private static bool IsInitOnly(MethodInfo setter) => setter.ReturnParameter
        .GetRequiredCustomModifiers().Contains(typeof(System.Runtime.CompilerServices.IsExternalInit));
}
