using FluentValidation;
using Gachnang.Core.StronglyTypedIds;

namespace Gachnang.Auth.AuthUsers;

/// <summary>Reads the values both auth user dto validators pass through the validation context.</summary>
internal static class AuthUserValidationContext
{
    /// <summary>Extracts the service and the optional excluded user id out of the validation context.</summary>
    internal static (IAuthUserServicePrivate AuthUserService, UserId? ExcludedUserId) Extract<T>(
        ValidationContext<T> context)
    {
        if (!context.RootContextData.TryGetValue(nameof(IAuthUserServicePrivate), out object? authUserServiceObj) ||
            authUserServiceObj is not IAuthUserServicePrivate authUserService)
        {
            throw new InvalidOperationException($"{nameof(IAuthUserServicePrivate)} not found in validationContext.");
        }

        UserId? excludedUserId = null;
        if (context.RootContextData.TryGetValue(nameof(UserId), out object? userIdObj) &&
            userIdObj is UserId userIdFound)
        {
            excludedUserId = userIdFound;
        }

        return (authUserService, excludedUserId);
    }
}
