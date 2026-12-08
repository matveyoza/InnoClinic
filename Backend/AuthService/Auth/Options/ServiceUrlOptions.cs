namespace AuthPresentation.Options
{
    public sealed class ServiceUrlsOptions
    {
        public const string SectionName = "ServiceUrls";

        public string UserServiceUrl { get; init; } = string.Empty;
        public string ServicesServiceUrl { get; init; } = string.Empty;
    }
}
