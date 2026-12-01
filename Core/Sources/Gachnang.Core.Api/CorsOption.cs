namespace Gachnang.Core;

/// <summary>Defines options for configuring cross-origin requests.</summary>
public sealed class CorsOption
{
    /// <summary>
    ///     The origins a browser may call this api from, e.g. <c>https://localhost:8080</c>.
    ///     <para>
    ///         Empty: the wildcard policy applies in Development and startup fails in every other environment. A
    ///         <c>*</c> entry requests the wildcard policy explicitly, anywhere.
    ///     </para>
    /// </summary>
    public string[] Origins { get; set; } = [];
}
