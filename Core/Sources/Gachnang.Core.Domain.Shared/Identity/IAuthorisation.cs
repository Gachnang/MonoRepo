using Gachnang.Core.Problems;
using Gachnang.Core.Types;

namespace Gachnang.Core.Identity;

/// <summary>Represents the authorisation of the current user.</summary>
public interface IAuthorisation
{
    /// <summary>Checks if the current user has the specified right.</summary>
    /// <param name="rightName">The name of the right to check.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    ValueTask<Result<bool, Problem>> HasRightAsync(string rightName, CancellationToken cancellationToken = default);

    /// <summary>Gets the rights of the current user.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    ValueTask<Result<IReadOnlySet<string>, Problem>> GetRightsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    ///     Checks if the current user has the specified right. Returns <see langword="null" /> if the authorisation is
    ///     successful.
    ///     <para>
    ///         Depending of the authentication state and set of rights on the user, this method will return
    ///         <see cref="UnauthorizedProblem" />, <see cref="ForbiddenProblem" /> or <see langword="null" /> when successful.
    ///     </para>
    /// </summary>
    /// <param name="rightName">The name of the right to check.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    ValueTask<Problem?> ValidateRightAsync(string rightName, CancellationToken cancellationToken = default);
}
