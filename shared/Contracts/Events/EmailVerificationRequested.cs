namespace RealEstate.Contracts.Events;

/// <summary>Identity: a user must confirm the email address with this code. Notification sends it.</summary>
public sealed record EmailVerificationRequested
{
    public required Guid UserId { get; init; }
    public required string Email { get; init; }
    public required string Code { get; init; }
}
