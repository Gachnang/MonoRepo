using Microsoft.AspNetCore.Identity;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Sends the emails a user needs to continue one of its flows.</summary>
public interface IAuthEmailSender
{
    /// <summary>Sends the token with which the recipient resets the password of its account.</summary>
    /// <param name="user">The recipient of the token.</param>
    /// <param name="token">The token to deliver.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The <see cref="Task" /> containing the <see cref="IdentityResult" /> of the delivery.</returns>
    Task<IdentityResult> SendPasswordResetTokenAsync(
        AuthUser user,
        string token,
        CancellationToken cancellationToken = default);

    /// <summary>Sends the token with which the recipient confirms its email address.</summary>
    /// <param name="user">The recipient of the token.</param>
    /// <param name="token">The token to deliver.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The <see cref="Task" /> containing the <see cref="IdentityResult" /> of the delivery.</returns>
    Task<IdentityResult> SendEmailConfirmationTokenAsync(
        AuthUser user,
        string token,
        CancellationToken cancellationToken = default);
}
