namespace JayMatajiGroups.Services
{
    /// <summary>
    /// Bound from the "ImageKit" section of configuration / user secrets.
    /// PrivateKey is supplied from user secrets (never from appsettings.json).
    /// </summary>
    public class ImageKitSettings
    {
        public string PublicKey { get; set; } = "";
        /// <summary>
        /// Loaded from User Secrets (dev) or env var / Azure Key Vault (prod).
        /// Never commit this to source control.
        /// </summary>
        public string PrivateKey { get; set; } = "";
        public string UrlEndpoint { get; set; } = "";
        public int MaxFileSizeMB { get; set; } = 10;
        public string AllowedImageTypes { get; set; } = "jpg,jpeg,png,webp";
        public string AllowedVideoTypes { get; set; } = "mp4,mov,webm,avi";

        public long MaxFileSizeBytes => (long)MaxFileSizeMB * 1024 * 1024;

        public IReadOnlyList<string> AllowedImageExtensions =>
            AllowedImageTypes.Split(',').Select(x => "." + x.Trim().ToLower()).ToList();

        public IReadOnlyList<string> AllowedVideoExtensions =>
            AllowedVideoTypes.Split(',').Select(x => "." + x.Trim().ToLower()).ToList();
    }
}
