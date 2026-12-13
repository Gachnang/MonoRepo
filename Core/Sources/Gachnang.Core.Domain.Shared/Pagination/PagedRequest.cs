namespace Gachnang.Core.Pagination;

/// <summary>Defines a pagination request.
///     <para>Subclasses must not have complex properties to allow using it for URL query parameters.</para>
/// </summary>
public class PagedRequest
{
    /// <summary>The default value for <see cref="Skip" /> when it is <see langword="null" />.</summary>
    public const int SkipDefault = 0;

    /// <summary>The default value for <see cref="Take" /> when it is <see langword="null" />.</summary>
    public const int TakeDefault = 50;

    /// <summary>The count of items to skip.
    ///     <para>Equals to page number multiplied by page size. Page number is zero-based, so the first page is 0.</para>
    /// </summary>
    public int? Skip { get; set; } = SkipDefault;

    /// <summary>The count of items to get.
    ///     <para>Equals to page size.</para>
    /// </summary>
    public int? Take { get; set; } = TakeDefault;

    /// <summary>
    ///     A string representing the orderings to apply.
    ///     <para>
    ///         The format is a comma-separated list of property names. Optionally followed by " desc", other values are
    ///         ignored.
    ///     </para>
    ///     <para>
    ///         If the property or field is not found, the ordering will be ignored and not added. Is not ordering is given,
    ///         the default one for the requested entity will be used.
    ///     </para>
    /// </summary>
    public string? SortOrder { get; set; }
}
