using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;
using Microsoft.IdentityModel.Tokens;

namespace Gachnang.Auth.AuthApplications;

/// <summary>
///     Represents a manager for authentication applications, providing methods to manage and query AuthApplication
///     entities.
/// </summary>
public interface IAuthApplicationManager
{
    /// <summary>Determines the number of applications that exist in the database.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation, whose result returns the
    ///     number of applications in the database.
    /// </returns>
    ValueTask<long> CountAsync(CancellationToken cancellationToken = default);

    /// <summary>Determines the number of applications that match the specified query.</summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="query">The query to execute.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation, whose result returns the
    ///     number of applications that match the specified query.
    /// </returns>
    ValueTask<long> CountAsync<TResult>(
        Func<IQueryable<AuthApplication>, IQueryable<TResult>> query,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a new application.</summary>
    /// <param name="application">The application to create.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation.</returns>
    ValueTask CreateAsync(AuthApplication application, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Creates a new application. Note: the default implementation automatically hashes the client secret before
    ///     storing it in the database, for security reasons.
    /// </summary>
    /// <param name="application">The application to create.</param>
    /// <param name="secret">The client secret associated with the application, if applicable.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation.</returns>
    ValueTask CreateAsync(AuthApplication application, string? secret, CancellationToken cancellationToken = default);

    /// <summary>Removes an existing application.</summary>
    /// <param name="application">The application to delete.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation.</returns>
    ValueTask DeleteAsync(AuthApplication application, CancellationToken cancellationToken = default);

    /// <summary>Retrieves an application using its client identifier.</summary>
    /// <param name="identifier">The client identifier associated with the application.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation, whose result returns the
    ///     client application corresponding to the identifier.
    /// </returns>
    ValueTask<AuthApplication?> FindByClientIdAsync(string identifier, CancellationToken cancellationToken = default);

    /// <summary>Retrieves an application using its unique identifier.</summary>
    /// <param name="identifier">The unique identifier associated with the application.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation, whose result returns the
    ///     client application corresponding to the identifier.
    /// </returns>
    ValueTask<AuthApplication?> FindByIdAsync(string identifier, CancellationToken cancellationToken = default);

    /// <summary>Retrieves all the applications associated with the specified post_logout_redirect_uri.</summary>
    /// <param name="uri">The post_logout_redirect_uri associated with the applications.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The client applications corresponding to the specified post_logout_redirect_uri.</returns>
    IAsyncEnumerable<AuthApplication> FindByPostLogoutRedirectUriAsync(
        string uri,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves all the applications associated with the specified redirect_uri.</summary>
    /// <param name="uri">The redirect_uri associated with the applications.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The client applications corresponding to the specified redirect_uri.</returns>
    IAsyncEnumerable<AuthApplication> FindByRedirectUriAsync(string uri, CancellationToken cancellationToken = default);

    /// <summary>Retrieves the application type associated with an application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns the application type of the application (by default, "web").
    /// </returns>
    ValueTask<string?> GetApplicationTypeAsync(
        AuthApplication application,
        CancellationToken cancellationToken = default);

    /// <summary>Executes the specified query and returns the first element.</summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="query">The query to execute.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation, whose result returns the
    ///     first element returned when executing the query.
    /// </returns>
    ValueTask<TResult?> GetAsync<TResult>(
        Func<IQueryable<AuthApplication>, IQueryable<TResult>> query,
        CancellationToken cancellationToken = default);

    /// <summary>Executes the specified query and returns the first element.</summary>
    /// <typeparam name="TState">The state type.</typeparam>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="query">The query to execute.</param>
    /// <param name="state">The optional state.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation, whose result returns the
    ///     first element returned when executing the query.
    /// </returns>
    ValueTask<TResult?> GetAsync<TState, TResult>(
        Func<IQueryable<AuthApplication>, TState, IQueryable<TResult>> query,
        TState state,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves the client identifier associated with an application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns the client identifier associated with the application.
    /// </returns>
    ValueTask<string?> GetClientIdAsync(AuthApplication application, CancellationToken cancellationToken = default);

    /// <summary>Retrieves the client type associated with an application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns the client type of the application (by default, "public").
    /// </returns>
    ValueTask<string?> GetClientTypeAsync(AuthApplication application, CancellationToken cancellationToken = default);

    /// <summary>Retrieves the consent type associated with an application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns the consent type of the application (by default, "explicit").
    /// </returns>
    ValueTask<string?> GetConsentTypeAsync(AuthApplication application, CancellationToken cancellationToken = default);

    /// <summary>Retrieves the display name associated with an application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns the display name associated with the application.
    /// </returns>
    ValueTask<string?> GetDisplayNameAsync(AuthApplication application, CancellationToken cancellationToken = default);

    /// <summary>Retrieves the localized display names associated with an application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns all the localized display names associated with the application.
    /// </returns>
    ValueTask<ImmutableDictionary<CultureInfo, string>> GetDisplayNamesAsync(
        AuthApplication application,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves the unique identifier associated with an application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns the unique identifier associated with the application.
    /// </returns>
    ValueTask<string?> GetIdAsync(AuthApplication application, CancellationToken cancellationToken = default);

    /// <summary>Retrieves the JSON Web Key Set associated with an application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="cancellationToken">The <see cref="CancellationToken" /> that can be used to abort the operation.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns the JSON Web Key Set associated with the application.
    /// </returns>
    ValueTask<JsonWebKeySet?> GetJsonWebKeySetAsync(
        AuthApplication application,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves the localized display name associated with an application and corresponding to the current UI
    ///     culture or one of its parents. If no matching value can be found, the non-localized value is returned.
    /// </summary>
    /// <param name="application">The application.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns the matching localized display name associated with the application.
    /// </returns>
    ValueTask<string?> GetLocalizedDisplayNameAsync(
        AuthApplication application,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves the localized display name associated with an application and corresponding to the specified culture
    ///     or one of its parents. If no matching value can be found, the non-localized value is returned.
    /// </summary>
    /// <param name="application">The application.</param>
    /// <param name="culture">The culture (typically <see cref="CultureInfo.CurrentUICulture" />).</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns the matching localized display name associated with the application.
    /// </returns>
    ValueTask<string?> GetLocalizedDisplayNameAsync(
        AuthApplication application,
        CultureInfo culture,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves the permissions associated with an application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns all the permissions associated with the application.
    /// </returns>
    ValueTask<ImmutableArray<string>> GetPermissionsAsync(
        AuthApplication application,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves the post-logout redirect URIs associated with an application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns all the post_logout_redirect_uri associated with the application.
    /// </returns>
    ValueTask<ImmutableArray<string>> GetPostLogoutRedirectUrisAsync(
        AuthApplication application,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves the additional properties associated with an application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns all the additional properties associated with the application.
    /// </returns>
    ValueTask<ImmutableDictionary<string, JsonElement>> GetPropertiesAsync(
        AuthApplication application,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves the redirect URIs associated with an application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns all the redirect_uri associated with the application.
    /// </returns>
    ValueTask<ImmutableArray<string>> GetRedirectUrisAsync(
        AuthApplication application,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves the requirements associated with an application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns all the requirements associated with the application.
    /// </returns>
    ValueTask<ImmutableArray<string>> GetRequirementsAsync(
        AuthApplication application,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves the settings associated with an application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns all the settings associated with the application.
    /// </returns>
    ValueTask<ImmutableDictionary<string, string>> GetSettingsAsync(
        AuthApplication application,
        CancellationToken cancellationToken = default);

    /// <summary>Determines whether a given application has the specified application type.</summary>
    /// <param name="application">The application.</param>
    /// <param name="type">The expected application type.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     <see langword="true" /> if the application has the specified application type, <see langword="false" />
    ///     otherwise.
    /// </returns>
    ValueTask<bool> HasApplicationTypeAsync(
        AuthApplication application,
        string type,
        CancellationToken cancellationToken = default);

    /// <summary>Determines whether a given application has the specified client type.</summary>
    /// <param name="application">The application.</param>
    /// <param name="type">The expected client type.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns><see langword="true" /> if the application has the specified client type, <see langword="false" /> otherwise.</returns>
    ValueTask<bool> HasClientTypeAsync(
        AuthApplication application,
        string type,
        CancellationToken cancellationToken = default);

    /// <summary>Determines whether a given application has the specified consent type.</summary>
    /// <param name="application">The application.</param>
    /// <param name="type">The expected consent type.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns><see langword="true" /> if the application has the specified consent type, <see langword="false" /> otherwise.</returns>
    ValueTask<bool> HasConsentTypeAsync(
        AuthApplication application,
        string type,
        CancellationToken cancellationToken = default);

    /// <summary>Determines whether the specified permission has been granted to the application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="permission">The permission.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     <see langword="true" /> if the application has been granted the specified permission, <see langword="false" />
    ///     otherwise.
    /// </returns>
    ValueTask<bool> HasPermissionAsync(
        AuthApplication application,
        string permission,
        CancellationToken cancellationToken = default);

    /// <summary>Determines whether the specified requirement has been enforced for the specified application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="requirement">The requirement.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     <see langword="true" /> if the requirement has been enforced for the specified application,
    ///     <see langword="false" /> otherwise.
    /// </returns>
    ValueTask<bool> HasRequirementAsync(
        AuthApplication application,
        string requirement,
        CancellationToken cancellationToken = default);

    /// <summary>Executes the specified query and returns all the corresponding elements.</summary>
    /// <param name="count">The number of results to return.</param>
    /// <param name="offset">The number of results to skip.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>All the elements returned when executing the specified query.</returns>
    IAsyncEnumerable<AuthApplication> ListAsync(
        int? count = null,
        int? offset = null,
        CancellationToken cancellationToken = default);

    /// <summary>Executes the specified query and returns all the corresponding elements.</summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="query">The query to execute.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>All the elements returned when executing the specified query.</returns>
    IAsyncEnumerable<TResult> ListAsync<TResult>(
        Func<IQueryable<AuthApplication>, IQueryable<TResult>> query,
        CancellationToken cancellationToken = default);

    /// <summary>Executes the specified query and returns all the corresponding elements.</summary>
    /// <typeparam name="TState">The state type.</typeparam>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="query">The query to execute.</param>
    /// <param name="state">The optional state.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>All the elements returned when executing the specified query.</returns>
    IAsyncEnumerable<TResult> ListAsync<TState, TResult>(
        Func<IQueryable<AuthApplication>, TState, IQueryable<TResult>> query,
        TState state,
        CancellationToken cancellationToken = default);

    /// <summary>Updates an existing application.</summary>
    /// <param name="application">The application to update.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation.</returns>
    ValueTask UpdateAsync(AuthApplication application, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Updates an existing application and replaces the existing secret. Note: the default implementation
    ///     automatically hashes the client secret before storing it in the database, for security reasons.
    /// </summary>
    /// <param name="application">The application to update.</param>
    /// <param name="secret">The client secret associated with the application.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation.</returns>
    ValueTask UpdateAsync(AuthApplication application, string? secret, CancellationToken cancellationToken = default);

    /// <summary>Validates the application to ensure it's in a consistent state.</summary>
    /// <param name="application">The application.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The validation error encountered when validating the application.</returns>
    IAsyncEnumerable<ValidationResult> ValidateAsync(
        AuthApplication application,
        CancellationToken cancellationToken = default);

    /// <summary>Validates the client_secret associated with an application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="secret">The secret that should be compared to the client_secret stored in the database.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation.</returns>
    /// <returns>
    ///     A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation, whose result returns a
    ///     boolean indicating whether the client secret was valid.
    /// </returns>
    ValueTask<bool> ValidateClientSecretAsync(
        AuthApplication application,
        string secret,
        CancellationToken cancellationToken = default);

    /// <summary>Sets the client_secret associated with an application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="secret">The secret that should be compared to the client_secret stored in the database.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    ValueTask SetClientSecretAsync(
        AuthApplication application,
        string secret,
        CancellationToken cancellationToken = default);

    /// <summary>Validates the post_logout_redirect_uri to ensure it's associated with an application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="uri">The URI that should be compared to one of the post_logout_redirect_uri stored in the database.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation, whose result returns a
    ///     boolean indicating whether the post_logout_redirect_uri was valid.
    /// </returns>
    ValueTask<bool> ValidatePostLogoutRedirectUriAsync(
        AuthApplication application,
        string uri,
        CancellationToken cancellationToken = default);

    /// <summary>Validates the redirect_uri to ensure it's associated with an application.</summary>
    /// <param name="application">The application.</param>
    /// <param name="uri">The URI that should be compared to one of the redirect_uri stored in the database.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation, whose result returns a
    ///     boolean indicating whether the redirect_uri was valid.
    /// </returns>
    ValueTask<bool> ValidateRedirectUriAsync(
        AuthApplication application,
        string uri,
        CancellationToken cancellationToken = default);
}
