using iTextSharp.text;
using iTextSharp.text.pdf;
using JayMatajiGroups.Models;
using JayMatajiGroups.Repositories;
using JayMatajiGroups.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace JayMatajiGroups.Controllers
{
    [Authorize]
    public class PropertyController : Controller
    {
        private readonly PropertyRepository _propertyRepo;
        private readonly BrokerRepository _brokerRepo;
        private readonly ImageKitService _imageKit;
        private readonly ImageKitSettings _ikSettings;
        private readonly ILogger<PropertyController> _logger;

        public PropertyController(
            PropertyRepository propertyRepo,
            BrokerRepository brokerRepo,
            ImageKitService imageKit,
            IOptions<ImageKitSettings> ikSettings,
            ILogger<PropertyController> logger)
        {
            _propertyRepo = propertyRepo;
            _brokerRepo = brokerRepo;
            _imageKit = imageKit;
            _ikSettings = ikSettings.Value;
            _logger = logger;
        }

        // ----------------------------------------------------------------
        // List
        // ----------------------------------------------------------------
        public async Task<IActionResult> Index(
            string? search, string? type, string? location,
            string? availability, string? bhk,
            decimal? priceMin, decimal? priceMax,
            string? propertyPurpose)
        {
            var properties = await _propertyRepo.GetAllAsync(
                search, type, location, availability, bhk, priceMin, priceMax, propertyPurpose);
            ViewBag.Search = search; ViewBag.Type = type; ViewBag.Location = location;
            ViewBag.Availability = availability; ViewBag.BHK = bhk;
            ViewBag.PropertyPurpose = propertyPurpose;
            return View(properties);
        }

        // ----------------------------------------------------------------
        // Details
        // ----------------------------------------------------------------
        public async Task<IActionResult> Details(int id)
        {
            var property = await _propertyRepo.GetByIdAsync(id);
            if (property == null) return NotFound();
            var chain = await _propertyRepo.GetBrokerChainAsync(id);
            ViewBag.BrokerChain = chain.ToList();
            ViewBag.IkUrlEndpoint = _ikSettings.UrlEndpoint;
            return View(property);
        }

        // ----------------------------------------------------------------
        // Create
        // ----------------------------------------------------------------
        public async Task<IActionResult> Create()
        {
            ViewBag.Brokers = await _brokerRepo.GetActiveAsync();
            ViewBag.IkPublicKey = _ikSettings.PublicKey;
            ViewBag.IkUrlEndpoint = _ikSettings.UrlEndpoint;
            return View(new Property());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Property model, List<IFormFile>? photos)
        {
            var warnings = ParsePriceFields(model);
            TempData["Warning"] = PriceParser.WarningMessage(warnings);
            if (!ModelState.IsValid)
            {
                ViewBag.Brokers = await _brokerRepo.GetActiveAsync();
                ViewBag.IkPublicKey = _ikSettings.PublicKey;
                ViewBag.IkUrlEndpoint = _ikSettings.UrlEndpoint;
                return View(model);
            }

            var id = await _propertyRepo.InsertAsync(model);
            var uploadErrors = photos != null && photos.Count > 0
                ? await UploadPhotosAsync(id, photos)
                : new List<string>();

            TempData["Warning"] = PriceParser.WarningMessage(warnings);
            SetUploadResultMessages(uploadErrors, "Property added successfully!");
            return RedirectToAction("Details", new { id });
        }

        // ----------------------------------------------------------------
        // Edit
        // ----------------------------------------------------------------
        public async Task<IActionResult> Edit(int id)
        {
            var property = await _propertyRepo.GetByIdAsync(id);
            if (property == null) return NotFound();
            ViewBag.Brokers = await _brokerRepo.GetActiveAsync();
            ViewBag.IkPublicKey = _ikSettings.PublicKey;
            ViewBag.IkUrlEndpoint = _ikSettings.UrlEndpoint;
            return View(property);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Property model, List<IFormFile>? photos)
        {
            var warnings = ParsePriceFields(model);
            TempData["Warning"] = PriceParser.WarningMessage(warnings);
            if (!ModelState.IsValid)
            {
                ViewBag.Brokers = await _brokerRepo.GetActiveAsync();
                ViewBag.IkPublicKey = _ikSettings.PublicKey;
                ViewBag.IkUrlEndpoint = _ikSettings.UrlEndpoint;
                return View(model);
            }

            await _propertyRepo.UpdateAsync(model);
            var uploadErrors = photos != null && photos.Count > 0
                ? await UploadPhotosAsync(model.PropertyId, photos)
                : new List<string>();

            TempData["Warning"] = PriceParser.WarningMessage(warnings);
            SetUploadResultMessages(uploadErrors, "Property updated!");
            return RedirectToAction("Details", new { id = model.PropertyId });
        }

        // ----------------------------------------------------------------
        // Delete property (also deletes all photos from ImageKit)
        // ----------------------------------------------------------------
        [HttpPost]
        public async Task<IActionResult> Delete(int id)
        {
            var property = await _propertyRepo.GetByIdAsync(id);
            if (property != null)
            {
                foreach (var photo in property.Photos)
                {
                    if (!string.IsNullOrEmpty(photo.IkFileId))
                        await _imageKit.DeleteAsync(photo.IkFileId);
                }
            }
            await _propertyRepo.DeleteAsync(id);
            TempData["Success"] = "Property deleted.";
            return RedirectToAction("Index");
        }

        // ----------------------------------------------------------------
        // Delete single photo (AJAX)
        // ----------------------------------------------------------------
        [HttpPost]
        public async Task<IActionResult> DeletePhoto(int photoId, int propertyId)
        {
            var photo = await _propertyRepo.GetPhotoByIdAsync(photoId);
            if (photo != null && !string.IsNullOrEmpty(photo.IkFileId))
                await _imageKit.DeleteAsync(photo.IkFileId);

            await _propertyRepo.DeletePhotoAsync(photoId);
            return Json(new { success = true });
        }

        // ----------------------------------------------------------------
        // Set primary photo (AJAX)
        // ----------------------------------------------------------------
        [HttpPost]
        public async Task<IActionResult> SetPrimaryPhoto(int photoId, int propertyId)
        {
            await _propertyRepo.SetPrimaryPhotoAsync(photoId, propertyId);
            return Json(new { success = true });
        }

        // ----------------------------------------------------------------
        // Server-side upload endpoint called via AJAX from the edit page
        // Returns JSON with the uploaded photo record so the UI can render it
        // ----------------------------------------------------------------
        [HttpPost]
        public async Task<IActionResult> UploadPhoto(int propertyId, IFormFile file)
        {
            if (file == null || file.Length == 0)
                return Json(new { success = false, error = "No file received." });

            var property = await _propertyRepo.GetByIdAsync(propertyId);
            if (property == null) return NotFound();

            var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
            bool isVideo = _ikSettings.AllowedVideoExtensions.Contains(ext);
            var (valid, error) = _imageKit.ValidateFile(file, isVideo);
            if (!valid)
                return Json(new { success = false, error });
            var folder = isVideo
                ? $"properties/{propertyId}/videos"
                : $"properties/{propertyId}/images";

            var result = await _imageKit.UploadFormFileAsync(file, folder, isVideo);
            if (!result.Success)
                return Json(new { success = false, error = result.ErrorMessage });

            // Determine if this will be the first (primary) photo
            var existingPhotos = property.Photos;
            bool isPrimary = !existingPhotos.Any(p => p.FileType == "image");

            var photo = new PropertyPhoto
            {
                PropertyId = propertyId,
                FileName = result.FileName,
                FilePath = "",          // no local disk path
                IkFileId = result.FileId,
                IkFileUrl = result.FileUrl,
                FileType = result.FileType,
                IsPrimary = isPrimary && !isVideo,
                SortOrder = existingPhotos.Count
            };
            try
            {
                photo.PhotoId = await _propertyRepo.AddPhotoAsync(photo);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Could not save uploaded media for property {PropertyId}; cleaning up ImageKit file {FileId}",
                    propertyId, result.FileId);
                if (!await _imageKit.DeleteAsync(result.FileId))
                    _logger.LogWarning("Could not clean up ImageKit file {FileId} after database failure", result.FileId);
                return Json(new { success = false, error = "The file could not be saved. Please try again." });
            }

            return Json(new
            {
                success = true,
                photoId = photo.PhotoId,
                fileUrl = result.FileUrl,
                fileId = result.FileId,
                fileType = result.FileType,
                isPrimary = photo.IsPrimary
            });
        }

        // ----------------------------------------------------------------
        // Broker Chain
        // ----------------------------------------------------------------
        [HttpGet]
        public async Task<IActionResult> BrokerChain(int propertyId)
        {
            var property = await _propertyRepo.GetByIdAsync(propertyId);
            if (property == null) return NotFound();
            var chain = await _propertyRepo.GetBrokerChainAsync(propertyId);
            var brokers = await _brokerRepo.GetActiveAsync();
            ViewBag.Property = property;
            ViewBag.Brokers = brokers;
            return View(chain.ToList());
        }

        [HttpPost]
        public async Task<IActionResult> SaveBrokerChain(
            int propertyId, [FromBody] List<PropertyBrokerChain> chain)
        {
            await _propertyRepo.SaveBrokerChainAsync(propertyId, chain);
            return Json(new { success = true });
        }

        // ----------------------------------------------------------------
        // Private helpers
        // ----------------------------------------------------------------
        private async Task<List<string>> UploadPhotosAsync(int propertyId, List<IFormFile> files)
        {
            var existingPhotos = (await _propertyRepo.GetByIdAsync(propertyId))?.Photos ?? new();
            bool hasExistingPrimary = existingPhotos.Any(p => p.IsPrimary && p.FileType == "image");
            int sortOrder = existingPhotos.Count;
            var errors = new List<string>();

            for (var index = 0; index < files.Count; index++)
            {
                var file = files[index];
                if (file.Length == 0) continue;

                var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                bool isVideo = _ikSettings.AllowedVideoExtensions.Contains(ext);
                _logger.LogInformation(
                    "Property {PropertyId} received media file {FileIndex}: {SizeBytes} bytes, extension {Extension}, content type {ContentType}",
                    propertyId, index + 1, file.Length, ext, file.ContentType);

                var (valid, validationError) = _imageKit.ValidateFile(file, isVideo);
                if (!valid)
                {
                    errors.Add($"File {index + 1}: {validationError}");
                    continue;
                }

                var folder = isVideo
                    ? $"properties/{propertyId}/videos"
                    : $"properties/{propertyId}/images";

                var result = await _imageKit.UploadFormFileAsync(file, folder, isVideo);
                if (!result.Success)
                {
                    errors.Add($"File {index + 1}: Upload failed. Please try again.");
                    continue;
                }

                bool setPrimary = !hasExistingPrimary && !isVideo;
                if (setPrimary) hasExistingPrimary = true;

                var photo = new PropertyPhoto
                {
                    PropertyId = propertyId,
                    FileName = result.FileName,
                    FilePath = "",
                    IkFileId = result.FileId,
                    IkFileUrl = result.FileUrl,
                    FileType = result.FileType,
                    IsPrimary = setPrimary,
                    SortOrder = sortOrder++
                };
                try
                {
                    photo.PhotoId = await _propertyRepo.AddPhotoAsync(photo);
                    _logger.LogInformation(
                        "Stored property media {MediaId} for property {PropertyId}; ImageKit file {FileId}, type {FileType}",
                        photo.PhotoId, propertyId, result.FileId, result.FileType);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex,
                        "Could not save uploaded media for property {PropertyId}; cleaning up ImageKit file {FileId}",
                        propertyId, result.FileId);
                    if (!await _imageKit.DeleteAsync(result.FileId))
                        _logger.LogWarning("Could not clean up ImageKit file {FileId} after database failure", result.FileId);
                    errors.Add($"File {index + 1}: The file could not be saved. Please contact an administrator.");
                }
            }

            return errors;
        }

        private static List<string> ParsePriceFields(Property model)
        {
            var warnings = new List<string>();
            model.ExpectedPrice = PriceParser.Parse(model.ExpectedPriceText, "Selling Price", warnings, 9_999_999_999_999.99m);
            model.ExpectedRent = PriceParser.Parse(model.ExpectedRentText, "Monthly Rent", warnings, 99_999_999.99m);
            model.SecurityDeposit = PriceParser.Parse(model.SecurityDepositText, "Security Deposit", warnings, 9_999_999_999_999.99m);
            model.MaintenanceCharges = PriceParser.Parse(model.MaintenanceChargesText, "Maintenance Charges", warnings, 99_999_999.99m);
            return warnings;
        }

        private void SetUploadResultMessages(IReadOnlyCollection<string> errors, string successMessage)
        {
            if (errors.Count == 0)
            {
                TempData["Success"] = successMessage;
                return;
            }

            TempData["Error"] = "The property was saved, but some media files could not be uploaded.";
            TempData["UploadErrors"] = string.Join("|", errors);
        }

        // ----------------------------------------------------------------
        // GET /Property/Share/{id}  — customer-facing brochure (no owner info)
        // ----------------------------------------------------------------
        [AllowAnonymous]
        public async Task<IActionResult> Share(int id)
        {
            var property = await _propertyRepo.GetByIdAsync(id);
            if (property == null) return NotFound();
            var vm = PropertyShareViewModel.From(property);
            return View("Share", vm);
        }

        // ----------------------------------------------------------------
        // GET /Property/ShareData/{id}  — JSON for WhatsApp message builder
        // Returns only non-sensitive fields
        // ----------------------------------------------------------------
        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> ShareData(int id)
        {
            var property = await _propertyRepo.GetByIdAsync(id);
            if (property == null) return NotFound();
            var vm = PropertyShareViewModel.From(property);
            return Json(new
            {
                vm.PropertyCode, vm.PropertyType, vm.BHK, vm.Location,
                vm.PropertyPurpose, vm.PriceDisplay, vm.CarpetArea, vm.BuiltUpArea,
                vm.Furnishing, vm.Facing, vm.Floor, vm.TotalFloors, vm.Availability,
                PrimaryPhoto = vm.Photos.FirstOrDefault(p => p.IsPrimary && p.FileType == "image")?.DisplayUrl
                            ?? vm.Photos.FirstOrDefault(p => p.FileType == "image")?.DisplayUrl,
                VideoUrls = vm.Photos.Where(p => p.FileType == "video").Select(p => p.DisplayUrl).ToList()
            });
        }

        // ----------------------------------------------------------------
        // GET /Property/SharePdf/{id}  — PDF brochure (no owner info)
        // Uses iTextSharp which is already installed
        // ----------------------------------------------------------------
        [AllowAnonymous]
        public async Task<IActionResult> SharePdf(int id)
        {
            var property = await _propertyRepo.GetByIdAsync(id);
            if (property == null) return NotFound();
            var vm = PropertyShareViewModel.From(property);

            using var ms = new MemoryStream();
            var doc = new Document(PageSize.A4, 40f, 40f, 50f, 50f);
            PdfWriter.GetInstance(doc, ms);
            doc.Open();

            // ---- Colour palette ----
            var navy   = new BaseColor(26, 60, 94);
            var gold   = new BaseColor(232, 160, 32);
            var light  = new BaseColor(240, 244, 249);
            var white  = new BaseColor(255, 255, 255);
            // ---- Fonts ----
            var fTitle  = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 20, white);
            var fHead   = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 13, navy);
            var fLabel  = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10, navy);
            var fValue  = FontFactory.GetFont(FontFactory.HELVETICA, 10, new BaseColor(64, 64, 64));
            var fSmall  = FontFactory.GetFont(FontFactory.HELVETICA, 8, new BaseColor(128, 128, 128));

            // ---- Header banner ----
            var header = new PdfPTable(1) { WidthPercentage = 100 };
            var hCell = new PdfPCell(new Phrase($"JAY MATAJI GROUPS — PROPERTY PROFILE", fTitle))
            {
                BackgroundColor = navy, Border = 0,
                Padding = 14, HorizontalAlignment = Element.ALIGN_CENTER
            };
            header.AddCell(hCell);
            doc.Add(header);
            doc.Add(new Paragraph(" "));

            // ---- Title row ----
            var titlePara = new Paragraph($"{vm.PropertyType}  •  {vm.BHK}  •  {vm.Location}",
                FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14, navy));
            titlePara.Alignment = Element.ALIGN_CENTER;
            doc.Add(titlePara);

            var pricePara = new Paragraph(vm.PriceDisplay,
                FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 16, gold));
            pricePara.Alignment = Element.ALIGN_CENTER;
            doc.Add(pricePara);
            doc.Add(new Paragraph(" "));

            // ---- Details table ----
            var tbl = new PdfPTable(4) { WidthPercentage = 100 };
            tbl.SetWidths(new float[] { 1.2f, 1.8f, 1.2f, 1.8f });

            void AddRow(string l1, string? v1, string l2, string? v2)
            {
                void Cell(string txt, bool isLabel)
                {
                    var f = isLabel ? fLabel : fValue;
                    var c = new PdfPCell(new Phrase(txt, f))
                    {
                        Border = Rectangle.BOTTOM_BORDER,
                        BorderColor = light,
                        Padding = 6,
                        BackgroundColor = isLabel ? light : white
                    };
                    tbl.AddCell(c);
                }
                Cell(l1, true); Cell(v1 ?? "–", false);
                Cell(l2, true); Cell(v2 ?? "–", false);
            }

            AddRow("Property ID",  vm.PropertyCode,       "Type",         vm.PropertyType);
            AddRow("Configuration",vm.BHK,                "Location",     vm.Location);
            AddRow("Purpose",      vm.PropertyPurpose,    "Availability", vm.Availability);
            AddRow("Carpet Area",  vm.CarpetArea.HasValue  ? $"{vm.CarpetArea} sqft" : null,
                   "Built-up",     vm.BuiltUpArea.HasValue ? $"{vm.BuiltUpArea} sqft" : null);
            AddRow("Price / sqft", vm.PricePerSqFt.HasValue ? $"₹{vm.PricePerSqFt:N0}" : null,
                   "Furnishing",   vm.Furnishing);
            AddRow("Floor",        vm.Floor,              "Total Floors", vm.TotalFloors?.ToString());
            AddRow("Facing",       vm.Facing,             "Parking",      vm.ParkingType);
            AddRow("Property Age", vm.AgeOfProperty.HasValue ? $"{vm.AgeOfProperty} yrs" : null,
                   "Lease",        vm.LeaseDuration);

            doc.Add(tbl);
            doc.Add(new Paragraph(" "));

            // ---- Description ----
            if (!string.IsNullOrWhiteSpace(vm.Description))
            {
                doc.Add(new Paragraph("Description", fHead));
                doc.Add(new Paragraph(vm.Description, fValue) { SpacingAfter = 10 });
            }

            // ---- Contact footer ----
            doc.Add(new Paragraph(" "));
            var footer = new PdfPTable(1) { WidthPercentage = 100 };
            var fCell = new PdfPCell(new Phrase(
                "📞 Jay Mataji Groups  |  Real Estate Consultants\n" +
                "For more details and site visit, please contact us.",
                FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 10, white)))
            {
                BackgroundColor = gold, Border = 0,
                Padding = 12, HorizontalAlignment = Element.ALIGN_CENTER
            };
            footer.AddCell(fCell);
            doc.Add(footer);

            doc.Close();

            var fileName = $"Property_{vm.PropertyCode}_{DateTime.Today:yyyyMMdd}.pdf";
            return File(ms.ToArray(), "application/pdf", fileName);
        }
    }
}
