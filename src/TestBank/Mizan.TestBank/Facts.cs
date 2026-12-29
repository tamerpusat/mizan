using System.Text.Json.Serialization;

namespace Mizan.TestBank;

/// <summary>Something that has happened, and that the bank still has to know after it was stopped and started again.</summary>
[JsonDerivedType(typeof(OrderAccepted), "order-accepted")]
[JsonDerivedType(typeof(OrderFinished), "order-finished")]
[JsonDerivedType(typeof(PaymentSettled), "payment-settled")]
[JsonDerivedType(typeof(Movement), "movement")]
public abstract record Fact;

public sealed record OrderAccepted(TransferOrder Order) : Fact;

public sealed record OrderFinished(Transfer Transfer) : Fact;

/// <param name="IsSecret">The bank does not say so, whoever asks. It only stands in its books.</param>
public sealed record PaymentSettled(Payment Payment, bool IsSecret) : Fact;

/// <summary>Money that has really moved. This is what stands on a statement.</summary>
/// <param name="Id">The number that the bank gives to it.</param>
/// <param name="Reference">What the customer of the bank calls it.</param>
/// <param name="Amount">More than zero if the customer of the bank has got it, and less if they have paid it.</param>
public sealed record Movement(Guid Id, Guid Reference, decimal Amount, string Currency, DateTimeOffset BookedAt) : Fact;
