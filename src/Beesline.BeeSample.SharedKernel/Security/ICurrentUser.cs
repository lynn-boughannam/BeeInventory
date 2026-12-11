namespace Beesline.BeeSample.SharedKernel.Security;

/// <summary>
/// The signed-in user. Implemented by the Web host from the Entra ID claims.
/// </summary>
public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    /// <summary>Entra ID object ID (<c>oid</c> claim). Stored in audit fields.</summary>
    string? UserId { get; }

    /// <summary>For display only; never use it to identify or authorize a user.</summary>
    string? DisplayName { get; }
}
