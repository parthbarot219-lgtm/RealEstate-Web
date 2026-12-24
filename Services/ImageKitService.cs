using Imagekit;
using Imagekit.Models.Files;
using Microsoft.Extensions.Options;

namespace JayMatajiGroups.Services
{
    /// <summary>
    /// Server-side wrapper around the ImageKit SDK.
    /// All uploads/deletes happen here — the private key is NEVER sent to the browser.
    /// </summary>
    public class ImageKitService
    {
        private readonly ImageKitSettings _settings;
        private readonly ImageKitClient _client;
        private readonly ILogger<ImageKitService> _logger;

        public ImageKitService(IOptions<ImageKitSettings> settings, ILogger<ImageKitService> logger)
        {
            _settings = settings.Value;
            _logger = logger;

            if (string.IsNullOrWhiteSpace(_settings.PrivateKey))
                throw new InvalidOperationException(
                    "ImageKit PrivateKey is not configured. " +
                    "Set it via User Secrets (dev) or environment variable IMAGEKIT__PrivateKey (prod).");

            _client = new ImageKitClient { PrivateKey = _settings.PrivateKey };
        }

        // ----------------------------------------------------------------
        // Upload a single file (image or video) from a stream
        // folder example: "properties/42/images"
        // ----------------------------------------------------------------
        public async Task<ImageKitUploadResult> UploadAsync(
            Stream fileStream,
            string originalFileName,
            string folder,
            bool isVideo = false)
        {
            var ext = Path.GetExtension(originalFileName).ToLower();

            // Validate extension
            var allowed = isVideo ? _settings.AllowedVideoExtensions : _settings.AllowedImageExtensions;
            if (!allowed.Contains(ext))
                return ImageKitUploadResult.Fail($"File type '{ext}' is not allowed.");

            // Validate size
            if (fileStream.Length > _settings.MaxFileSizeBytes)
                return ImageKitUploadResult.Fail(
                    $"File size exceeds the {_settings.MaxFileSizeMB} MB limit.");

            var safeFileName = $"{Guid.NewGuid():N}{ext}";

            try
            {
                var parameters = new FileUploadParams
                {
                    File = fileStream,
                    FileName = safeFileName,
                    Folder = folder,
                    UseUniqueFileName = false   // we already add a GUID above
                };

                var response = await _client.Files.Upload(parameters);
                if (string.IsNullOrWhiteSpace(response.FileID)
                    || !Uri.TryCreate(response.Url, UriKind.Absolute, out var fileUri)
                    || (fileUri.Scheme != Uri.UriSchemeHttps && fileUri.Scheme != Uri.UriSchemeHttp))
                {
                    _logger.LogError("ImageKit returned an incomplete or invalid upload response for {Folder}, extension {Extension}, size {SizeBytes}",
                        folder, ext, fileStream.Length);
                    if (!string.IsNullOrWhiteSpace(response.FileID) && !await DeleteAsync(response.FileID))
                        _logger.LogWarning("Could not clean up ImageKit file {FileId} after an invalid upload response", response.FileID);
                    return ImageKitUploadResult.Fail("The file service did not confirm a valid file URL.");
                }

                _logger.LogInformation("ImageKit upload completed for {Folder}, extension {Extension}, size {SizeBytes}, file ID {FileId}",
                    folder, ext, fileStream.Length, response.FileID);
                return new ImageKitUploadResult
                {
                    Success = true,
                    FileId = response.FileID,
                    FileUrl = response.Url,
                    FileName = response.Name ?? safeFileName,
                    FileType = isVideo ? "video" : "image"
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ImageKit upload failed for extension {Extension}, size {SizeBytes}, folder {Folder}",
                    ext, fileStream.Length, folder);
                return ImageKitUploadResult.Fail("The file could not be uploaded. Please try again later.");
            }
        }

        // ----------------------------------------------------------------
        // Upload from IFormFile (convenience overload used by controllers)
        // ----------------------------------------------------------------
        public async Task<ImageKitUploadResult> UploadFormFileAsync(
            IFormFile file,
            string folder,
            bool isVideo = false)
        {
            await using var stream = file.OpenReadStream();
            return await UploadAsync(stream, file.FileName, folder, isVideo);
        }

        // ----------------------------------------------------------------
        // Upload multiple IFormFiles, return results in order
        // ----------------------------------------------------------------
        public async Task<List<ImageKitUploadResult>> UploadMultipleAsync(
            IList<IFormFile> files,
            string folder)
        {
            var results = new List<ImageKitUploadResult>();
            foreach (var file in files)
            {
                var ext = Path.GetExtension(file.FileName).ToLower();
                bool isVideo = _settings.AllowedVideoExtensions.Contains(ext);
                results.Add(await UploadFormFileAsync(file, folder, isVideo));
            }
            return results;
        }

        // ----------------------------------------------------------------
        // Delete a file by ImageKit FileId
        // ----------------------------------------------------------------
        public async Task<bool> DeleteAsync(string fileId)
        {
            if (string.IsNullOrWhiteSpace(fileId)) return false;
            try
            {
                await _client.Files.Delete(fileId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ImageKit delete failed for FileId {FileId}", fileId);
                return false;
            }
        }

        // ----------------------------------------------------------------
        // Generate auth parameters for client-side uploads (token/expire/sig)
        // These are safe to send to the browser — no private key included.
        // ----------------------------------------------------------------
        public ImageKitAuthParams GetAuthParams(int expireSeconds = 3600)
        {
            var token = Guid.NewGuid().ToString();
            var auth = _client.Helper.GetAuthenticationParameters(token, expireSeconds);
            return new ImageKitAuthParams
            {
                Token = auth.Token,
                Expire = auth.Expire,
                Signature = auth.Signature,
                PublicKey = _settings.PublicKey,
                UrlEndpoint = _settings.UrlEndpoint
            };
        }

        // ----------------------------------------------------------------
        // Build a transformed URL (resize, quality) without any API call
        // ----------------------------------------------------------------
        public string BuildUrl(string filePath, int? width = null, int? height = null, int quality = 80)
        {
            Imagekit.Models.Transformation[]? transforms = null;
            if (width.HasValue || height.HasValue)
            {
                transforms =
                [
                    new Imagekit.Models.Transformation
                    {
                        Width = width ?? 0,
                        Height = height ?? 0,
                        Quality = quality
                    }
                ];
            }

            var opts = new Imagekit.Models.SrcOptions
            {
                UrlEndpoint = _settings.UrlEndpoint,
                Src = filePath,
                Transformation = transforms
            };

            return _client.Helper.BuildUrl(opts);
        }

        // ----------------------------------------------------------------
        // Validate a file against configured limits (call before upload)
        // ----------------------------------------------------------------
        public (bool Valid, string Error) ValidateFile(IFormFile file, bool isVideo = false)
        {
            if (file == null || file.Length == 0)
                return (false, "No file selected.");

            var ext = Path.GetExtension(file.FileName).ToLower();
            var allowed = isVideo ? _settings.AllowedVideoExtensions : _settings.AllowedImageExtensions;

            if (!allowed.Contains(ext))
                return (false, $"'{ext}' is not allowed. Accepted: {string.Join(", ", allowed)}");

            if (file.Length > _settings.MaxFileSizeBytes)
                return (false, $"File exceeds {_settings.MaxFileSizeMB} MB limit.");

            return (true, "");
        }
    }

    // ----------------------------------------------------------------
    // Result / DTO types
    // ----------------------------------------------------------------

    public class ImageKitUploadResult
    {
        public bool Success { get; set; }
        public string FileId { get; set; } = "";
        public string FileUrl { get; set; } = "";
        public string FileName { get; set; } = "";
        public string FileType { get; set; } = "image";   // "image" | "video"
        public string? ErrorMessage { get; set; }

        public static ImageKitUploadResult Fail(string message) =>
            new() { Success = false, ErrorMessage = message };
    }

    public class ImageKitAuthParams
    {
        public string Token { get; set; } = "";
        public long Expire { get; set; }
        public string Signature { get; set; } = "";
        public string PublicKey { get; set; } = "";
        public string UrlEndpoint { get; set; } = "";
    }
}
