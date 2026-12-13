using System.Collections.Immutable;
using System.ComponentModel.DataAnnotations;
using System.Globalization;
using System.Text.Json;

namespace Gachnang.Auth.AuthScopes;

/// <summary>Represents a manager for authentication scopes, providing methods to manage and query AuthScope entities.</summary>
public interface IAuthScopeManager
{
    /// <summary>Determines the number of scopes that exist in the database.</summary>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation, whose result returns the
    ///     number of scopes in the database.
    /// </returns>
    ValueTask<long> CountAsync(CancellationToken cancellationToken = default);

    /// <summary>Determines the number of scopes that match the specified query.</summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="query">The query to execute.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation, whose result returns the
    ///     number of scopes that match the specified query.
    /// </returns>
    ValueTask<long> CountAsync<TResult>(
        Func<IQueryable<AuthScope>, IQueryable<TResult>> query,
        CancellationToken cancellationToken = default);

    /// <summary>Creates a new scope.</summary>
    /// <param name="scope">The scope to create.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation.</returns>
    ValueTask CreateAsync(AuthScope scope, CancellationToken cancellationToken = default);

    /// <summary>Removes an existing scope.</summary>
    /// <param name="scope">The scope to delete.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation.</returns>
    ValueTask DeleteAsync(AuthScope scope, CancellationToken cancellationToken = default);

    /// <summary>Retrieves a scope using its unique identifier.</summary>
    /// <param name="identifier">The unique identifier associated with the scope.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation, whose result returns the
    ///     scope corresponding to the identifier.
    /// </returns>
    ValueTask<AuthScope?> FindByIdAsync(string identifier, CancellationToken cancellationToken = default);

    /// <summary>Retrieves a scope using its name.</summary>
    /// <param name="name">The name associated with the scope.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation, whose result returns the
    ///     scope corresponding to the specified name.
    /// </returns>
    ValueTask<AuthScope?> FindByNameAsync(string name, CancellationToken cancellationToken = default);

    /// <summary>Retrieves a list of scopes using their name.</summary>
    /// <param name="names">The names associated with the scopes.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The scopes corresponding to the specified names.</returns>
    IAsyncEnumerable<AuthScope> FindByNamesAsync(
        ImmutableArray<string> names,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves all the scopes that contain the specified resource.</summary>
    /// <param name="resource">The resource associated with the scopes.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The scopes associated with the specified resource.</returns>
    IAsyncEnumerable<AuthScope> FindByResourceAsync(string resource, CancellationToken cancellationToken = default);

    /// <summary>Executes the specified query and returns the first element.</summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="query">The query to execute.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation, whose result returns the
    ///     first element returned when executing the query.
    /// </returns>
    ValueTask<TResult?> GetAsync<TResult>(
        Func<IQueryable<AuthScope>, IQueryable<TResult>> query,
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
        Func<IQueryable<AuthScope>, TState, IQueryable<TResult>> query,
        TState state,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves the description associated with a scope.</summary>
    /// <param name="scope">The scope.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns the description associated with the specified scope.
    /// </returns>
    ValueTask<string?> GetDescriptionAsync(AuthScope scope, CancellationToken cancellationToken = default);

    /// <summary>Retrieves the localized descriptions associated with a scope.</summary>
    /// <param name="scope">The scope.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns all the localized descriptions associated with the scope.
    /// </returns>
    ValueTask<ImmutableDictionary<CultureInfo, string>> GetDescriptionsAsync(
        AuthScope scope,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves the display name associated with a scope.</summary>
    /// <param name="scope">The scope.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns the display name associated with the scope.
    /// </returns>
    ValueTask<string?> GetDisplayNameAsync(AuthScope scope, CancellationToken cancellationToken = default);

    /// <summary>Retrieves the localized display names associated with a scope.</summary>
    /// <param name="scope">The scope.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns all the localized display names associated with the scope.
    /// </returns>
    ValueTask<ImmutableDictionary<CultureInfo, string>> GetDisplayNamesAsync(
        AuthScope scope,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves the unique identifier associated with a scope.</summary>
    /// <param name="scope">The scope.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns the unique identifier associated with the scope.
    /// </returns>
    ValueTask<string?> GetIdAsync(AuthScope scope, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves the localized display name associated with a scope and corresponding to the current UI culture or
    ///     one of its parents. If no matching value can be found, the non-localized value is returned.
    /// </summary>
    /// <param name="scope">The scope.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns the matching display name associated with the scope.
    /// </returns>
    ValueTask<string?> GetLocalizedDisplayNameAsync(AuthScope scope, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves the localized display name associated with a scope and corresponding to the specified culture or one
    ///     of its parents. If no matching value can be found, the non-localized value is returned.
    /// </summary>
    /// <param name="scope">The scope.</param>
    /// <param name="culture">The culture (typically <see cref="CultureInfo.CurrentUICulture" />).</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns the matching display name associated with the scope.
    /// </returns>
    ValueTask<string?> GetLocalizedDisplayNameAsync(
        AuthScope scope,
        CultureInfo culture,
        CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves the localized description associated with a scope and corresponding to the current UI culture or one
    ///     of its parents. If no matching value can be found, the non-localized value is returned.
    /// </summary>
    /// <param name="scope">The scope.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns the matching localized description associated with the scope.
    /// </returns>
    ValueTask<string?> GetLocalizedDescriptionAsync(AuthScope scope, CancellationToken cancellationToken = default);

    /// <summary>
    ///     Retrieves the localized description associated with a scope and corresponding to the specified culture or one
    ///     of its parents. If no matching value can be found, the non-localized value is returned.
    /// </summary>
    /// <param name="scope">The scope.</param>
    /// <param name="culture">The culture (typically <see cref="CultureInfo.CurrentUICulture" />).</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns the matching localized description associated with the scope.
    /// </returns>
    ValueTask<string?> GetLocalizedDescriptionAsync(
        AuthScope scope,
        CultureInfo culture,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves the name associated with a scope.</summary>
    /// <param name="scope">The scope.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns the name associated with the specified scope.
    /// </returns>
    ValueTask<string?> GetNameAsync(AuthScope scope, CancellationToken cancellationToken = default);

    /// <summary>Retrieves the additional properties associated with a scope.</summary>
    /// <param name="scope">The scope.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns all the additional properties associated with the scope.
    /// </returns>
    ValueTask<ImmutableDictionary<string, JsonElement>> GetPropertiesAsync(
        AuthScope scope,
        CancellationToken cancellationToken = default);

    /// <summary>Retrieves the resources associated with a scope.</summary>
    /// <param name="scope">The scope.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>
    ///     A <see cref="ValueTask{TResult}" /> that can be used to monitor the asynchronous operation, whose result
    ///     returns all the resources associated with the scope.
    /// </returns>
    ValueTask<ImmutableArray<string>> GetResourcesAsync(AuthScope scope, CancellationToken cancellationToken = default);

    /// <summary>Executes the specified query and returns all the corresponding elements.</summary>
    /// <param name="count">The number of results to return.</param>
    /// <param name="offset">The number of results to skip.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>All the elements returned when executing the specified query.</returns>
    IAsyncEnumerable<AuthScope> ListAsync(
        int? count = null,
        int? offset = null,
        CancellationToken cancellationToken = default);

    /// <summary>Executes the specified query and returns all the corresponding elements.</summary>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="query">The query to execute.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>All the elements returned when executing the specified query.</returns>
    IAsyncEnumerable<TResult> ListAsync<TResult>(
        Func<IQueryable<AuthScope>, IQueryable<TResult>> query,
        CancellationToken cancellationToken = default);

    /// <summary>Executes the specified query and returns all the corresponding elements.</summary>
    /// <typeparam name="TState">The state type.</typeparam>
    /// <typeparam name="TResult">The result type.</typeparam>
    /// <param name="query">The query to execute.</param>
    /// <param name="state">The optional state.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>All the elements returned when executing the specified query.</returns>
    IAsyncEnumerable<TResult> ListAsync<TState, TResult>(
        Func<IQueryable<AuthScope>, TState, IQueryable<TResult>> query,
        TState state,
        CancellationToken cancellationToken = default);

    /// <summary>Lists all the resources associated with the specified scopes.</summary>
    /// <param name="scopes">The scopes.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>All the resources associated with the specified scopes.</returns>
    IAsyncEnumerable<string> ListResourcesAsync(
        ImmutableArray<string> scopes,
        CancellationToken cancellationToken = default);

    /// <summary>Updates an existing scope.</summary>
    /// <param name="scope">The scope to update.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>A <see cref="ValueTask" /> that can be used to monitor the asynchronous operation.</returns>
    ValueTask UpdateAsync(AuthScope scope, CancellationToken cancellationToken = default);

    /// <summary>Validates the scope to ensure it's in a consistent state.</summary>
    /// <param name="scope">The scope.</param>
    /// <param name="cancellationToken">The token to monitor for cancellation requests.</param>
    /// <returns>The validation error encountered when validating the scope.</returns>
    IAsyncEnumerable<ValidationResult> ValidateAsync(AuthScope scope, CancellationToken cancellationToken = default);
}
