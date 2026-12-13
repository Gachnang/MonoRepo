namespace Gachnang.Core.Analyzers;

internal static class RuleIdentifiers
{
    public static class Common
    {
        /// <summary>
        ///     <see cref="Rules.PrimaryConstructorAnalyzer" />
        /// </summary>
        public const string PrimaryConstructor = "GA001001";

        /// <summary>
        ///     <see cref="Rules.ResultPatternCheckAnalyzer" />
        /// </summary>
        public const string ResultPatternCheck = "GA001002";
    }

    public static class Persistence
    {
        /// <summary>
        ///     <see cref="Rules.GetMaxConcurrencyTokenAnalyzer" />
        /// </summary>
        public const string GetMaxConcurrencyToken = "GA003001";
    }

    public static class Application
    {
        /// <summary>
        ///     <see cref="Rules.ConcurrencyTokenValidationAnalyzer" />
        /// </summary>
        public const string ConcurrencyTokenValidation = "GA004001";
    }
}
