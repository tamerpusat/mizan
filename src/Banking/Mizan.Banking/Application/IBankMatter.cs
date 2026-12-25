namespace Mizan.Banking.Application;

/// <summary>Something that the bank has to be asked about.</summary>
internal interface IBankMatter
{
    /// <summary>The trace in which a customer has asked for it.</summary>
    string? TraceParent { get; }
}
