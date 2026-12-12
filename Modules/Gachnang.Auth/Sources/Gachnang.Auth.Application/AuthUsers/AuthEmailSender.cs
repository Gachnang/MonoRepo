using Microsoft.AspNetCore.Identity;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Placeholder until the module has something that delivers emails.</summary>
internal sealed class AuthEmailSender : IAuthEmailSender
{
    // TODO: Don't return IdentityResult, better a nullable Problem?

    /// <inheritdoc />
    public Task<IdentityResult> SendPasswordResetTokenAsync(
        AuthUser user,
        string token,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(IdentityResult.Failed(MailDeliveryNotImplemented()));
    }

    /// <inheritdoc />
    public Task<IdentityResult> SendEmailConfirmationTokenAsync(
        AuthUser user,
        string token,
        CancellationToken cancellationToken = default)
    {
        return Task.FromResult(IdentityResult.Failed(MailDeliveryNotImplemented()));
    }

    private static IdentityError MailDeliveryNotImplemented()
    {
        return new()
        {
            Code = nameof(MailDeliveryNotImplemented),
            // TODO: Localize this message
            Description = "The mail delivery is not implemented yet.",
        };
    }
}
