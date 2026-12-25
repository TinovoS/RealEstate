namespace Brokerage.Core.Exceptions;

/// <summary>No such contract, or the user is not a party to it (404).</summary>
public sealed class ContractNotFoundException(Guid contractId)
    : Exception($"Contract {contractId} was not found.")
{
    /// <summary>The id that was asked for.</summary>
    public Guid ContractId { get; } = contractId;
}
