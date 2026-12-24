using JayMatajiGroups.Models;
using JayMatajiGroups.Repositories;
using JayMatajiGroups.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace JayMatajiGroups.Controllers
{
    // ============================================================
    // Public Customer Enquiry Form - NO LOGIN REQUIRED
    // ============================================================
    public class CustomerEnquiryController : Controller
    {
        private readonly EnquiryRepository _enquiryRepo;
        public CustomerEnquiryController(EnquiryRepository enquiryRepo) => _enquiryRepo = enquiryRepo;

        [HttpGet]
        public IActionResult Index() => View(new CustomerEnquiry());

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(CustomerEnquiry model)
        {
            var warnings = new List<string>();
            model.BudgetFrom = PriceParser.Parse(model.BudgetFromText, "Budget From", warnings, 9_999_999_999_999.99m);
            model.BudgetTo = PriceParser.Parse(model.BudgetToText, "Budget To", warnings, 9_999_999_999_999.99m);
            if (!ModelState.IsValid)
            {
                ViewBag.PriceWarning = PriceParser.WarningMessage(warnings);
                return View(model);
            }
            model.IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
            var id = await _enquiryRepo.InsertCustomerEnquiryAsync(model);
            var enquiry = await _enquiryRepo.GetCustomerEnquiryByIdAsync(id);
            ViewBag.PriceWarning = PriceParser.WarningMessage(warnings);
            return View("Confirmation", enquiry);
        }

        public IActionResult Confirmation() => View();
    }

    // ============================================================
    // Public Property Enquiry Form - NO LOGIN REQUIRED
    // Uses ImageKit for photo/video uploads via server-side proxy
    // ============================================================
    public class PropertyEnquiryController : Controller
    {
        private readonly EnquiryRepository _enquiryRepo;
        private readonly ImageKitService _imageKit;
        private readonly ImageKitSettings _ikSettings;
        private readonly ILogger<PropertyEnquiryController> _logger;

        public PropertyEnquiryController(
            EnquiryRepository enquiryRepo,
            ImageKitService imageKit,
            IOptions<ImageKitSettings> ikSettings,
            ILogger<PropertyEnquiryController> logger)
        {
            _enquiryRepo = enquiryRepo;
            _imageKit = imageKit;
            _ikSettings = ikSettings.Value;
            _logger = logger;
        }

        [HttpGet]
        public IActionResult Index()
        {
            ViewBag.IkPublicKey = _ikSettings.PublicKey;
            ViewBag.IkUrlEndpoint = _ikSettings.UrlEndpoint;
            return View(new PropertyEnquiry());
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Index(PropertyEnquiry model, List<IFormFile>? photos)
        {
            var warnings = new List<string>();
            var isSale = model.PropertyPurpose == "For Sale" || model.PropertyPurpose == "For Sale & Rent";
            var isRent = model.PropertyPurpose == "For Rent" || model.PropertyPurpose == "For Sale & Rent";
            if (model.PropertyPurpose is not ("For Sale" or "For Rent" or "For Sale & Rent"))
                ModelState.AddModelError(nameof(model.PropertyPurpose), "Select a valid property purpose.");
            model.IsRental = isRent;
            model.ExpectedPrice = isSale ? PriceParser.Parse(model.ExpectedPriceText, "Expected Price", warnings, 9_999_999_999_999.99m) : null;
            model.ExpectedRent = isRent ? PriceParser.Parse(model.ExpectedRentText, "Expected Rent", warnings, 99_999_999.99m) : null;
            model.MaintenanceCharges = isRent ? PriceParser.Parse(model.MaintenanceChargesText, "Maintenance Charges", warnings, 99_999_999.99m) : null;
            if (!isSale)
            {
                model.ExpectedPriceText = null;
                ModelState.Remove(nameof(model.ExpectedPriceText));
            }
            if (!isRent)
            {
                model.ExpectedRentText = null;
                model.MaintenanceChargesText = null;
                ModelState.Remove(nameof(model.ExpectedRentText));
                ModelState.Remove(nameof(model.MaintenanceChargesText));
            }
            if (!ModelState.IsValid)
            {
                ViewBag.IkPublicKey = _ikSettings.PublicKey;
                ViewBag.IkUrlEndpoint = _ikSettings.UrlEndpoint;
                ViewBag.PriceWarning = PriceParser.WarningMessage(warnings);
                return View(model);
            }

            var receivedFiles = photos?.Count ?? 0;
            _logger.LogInformation("Property enquiry received {FileCount} upload files", receivedFiles);
            model.IPAddress = HttpContext.Connection.RemoteIpAddress?.ToString();
            var id = await _enquiryRepo.InsertPropertyEnquiryAsync(model);

            var uploadErrors = new List<string>();

            if (photos != null)
            {
                for (var index = 0; index < photos.Count; index++)
                {
                    var file = photos[index];
                    if (file.Length == 0) continue;

                    var ext = Path.GetExtension(file.FileName).ToLowerInvariant();
                    bool isVideo = _ikSettings.AllowedVideoExtensions.Contains(ext);
                    _logger.LogInformation(
                        "Property enquiry {EnquiryId} received file {FileIndex}: {SizeBytes} bytes, extension {Extension}, content type {ContentType}",
                        id, index + 1, file.Length, ext, file.ContentType);

                    var (valid, validationError) = _imageKit.ValidateFile(file, isVideo);
                    if (!valid)
                    {
                        uploadErrors.Add($"File {index + 1}: {validationError}");
                        continue;
                    }

                    var folder = isVideo
                        ? $"enquiries/{id}/videos"
                        : $"enquiries/{id}/images";

                    var result = await _imageKit.UploadFormFileAsync(file, folder, isVideo);
                    if (!result.Success)
                    {
                        uploadErrors.Add($"File {index + 1}: Upload failed. Please try again or contact us.");
                        continue;
                    }

                    try
                    {
                        var mediaId = await _enquiryRepo.AddEnquiryPhotoAsync(new PropertyEnquiryPhoto
                        {
                            EnquiryId = id,
                            FileName = result.FileName,
                            FilePath = "",
                            IkFileId = result.FileId,
                            IkFileUrl = result.FileUrl,
                            FileType = result.FileType
                        });
                        _logger.LogInformation(
                            "Stored enquiry media {MediaId} for enquiry {EnquiryId}; ImageKit file {FileId}, type {FileType}",
                            mediaId, id, result.FileId, result.FileType);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex,
                            "Failed to store enquiry media for enquiry {EnquiryId}; removing ImageKit file {FileId}",
                            id, result.FileId);
                        if (!await _imageKit.DeleteAsync(result.FileId))
                            _logger.LogWarning("Could not clean up ImageKit file {FileId} after database failure", result.FileId);
                        uploadErrors.Add($"File {index + 1}: The file could not be saved. Please contact us.");
                    }
                }
            }

            if (uploadErrors.Any())
                TempData["UploadErrors"] = string.Join("|", uploadErrors);

            var enquiry = await _enquiryRepo.GetPropertyEnquiryByIdAsync(id);
            ViewBag.PriceWarning = PriceParser.WarningMessage(warnings);
            return View("Confirmation", enquiry);
        }

        public IActionResult Confirmation() => View();
    }

    // ============================================================
    // Admin: Manage Enquiries
    // ============================================================
    [Authorize]
    public class EnquiryAdminController : Controller
    {
        private readonly EnquiryRepository _enquiryRepo;
        private readonly CustomerRepository _customerRepo;
        private readonly PropertyRepository _propertyRepo;
        private readonly ImageKitService _imageKit;

        public EnquiryAdminController(
            EnquiryRepository enquiryRepo,
            CustomerRepository customerRepo,
            PropertyRepository propertyRepo,
            ImageKitService imageKit)
        {
            _enquiryRepo = enquiryRepo;
            _customerRepo = customerRepo;
            _propertyRepo = propertyRepo;
            _imageKit = imageKit;
        }

        // Customer Enquiries List
        public async Task<IActionResult> CustomerEnquiries(string? status)
        {
            var enquiries = await _enquiryRepo.GetAllCustomerEnquiriesAsync(status);
            ViewBag.Status = status;
            return View(enquiries.ToList());
        }

        public async Task<IActionResult> CustomerEnquiryDetails(int id)
        {
            var enquiry = await _enquiryRepo.GetCustomerEnquiryByIdAsync(id);
            if (enquiry == null) return NotFound();
            return View(enquiry);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateCustomerEnquiryStatus(int id, string status, string? notes)
        {
            await _enquiryRepo.UpdateCustomerEnquiryStatusAsync(id, status, notes);
            TempData["Success"] = $"Enquiry status updated to {status}.";
            return RedirectToAction("CustomerEnquiries");
        }

        [HttpPost]
        public async Task<IActionResult> ConvertToCustomer(int enquiryId)
        {
            var enquiry = await _enquiryRepo.GetCustomerEnquiryByIdAsync(enquiryId);
            if (enquiry == null) return NotFound();

            var customer = new Customer
            {
                FullName = enquiry.FullName,
                Mobile = enquiry.Mobile,
                WhatsApp = enquiry.WhatsApp,
                Email = enquiry.Email,
                CustomerType = "Buyer",
                PreferredLocation = enquiry.PreferredLocation,
                BudgetMin = enquiry.BudgetFrom,
                BudgetMinText = enquiry.BudgetFromText,
                BudgetMax = enquiry.BudgetTo,
                BudgetMaxText = enquiry.BudgetToText,
                PropertyType = enquiry.PropertyType,
                BHK = enquiry.BHK,
                Furnishing = enquiry.Furnishing,
                LeadSource = "Website",
                Status = "Active",
                IsDirectCustomer = true,
                Notes = $"Converted from enquiry {enquiry.EnquiryCode}"
            };
            var customerId = await _customerRepo.InsertAsync(customer);
            await _enquiryRepo.MarkCustomerEnquiryConvertedAsync(enquiryId, customerId);
            TempData["Success"] = "Enquiry converted to customer!";
            return RedirectToAction("Details", "Customer", new { id = customerId });
        }

        // Property Enquiries List
        public async Task<IActionResult> PropertyEnquiries(string? status)
        {
            var enquiries = await _enquiryRepo.GetAllPropertyEnquiriesAsync(status);
            ViewBag.Status = status;
            return View(enquiries.ToList());
        }

        public async Task<IActionResult> PropertyEnquiryDetails(int id)
        {
            var enquiry = await _enquiryRepo.GetPropertyEnquiryByIdAsync(id);
            if (enquiry == null) return NotFound();
            return View(enquiry);
        }

        [HttpPost]
        public async Task<IActionResult> UpdatePropertyEnquiryStatus(int id, string status, string? notes)
        {
            await _enquiryRepo.UpdatePropertyEnquiryStatusAsync(id, status, notes);
            TempData["Success"] = $"Enquiry status updated to {status}.";
            return RedirectToAction("PropertyEnquiries");
        }

        // Convert property enquiry → property record (preserving ImageKit media references)
        [HttpPost]
        public async Task<IActionResult> ConvertToProperty(int enquiryId)
        {
            var enquiry = await _enquiryRepo.GetPropertyEnquiryByIdAsync(enquiryId);
            if (enquiry == null) return NotFound();
            if (enquiry.ConvertedPropertyId.HasValue)
                return RedirectToAction("Details", "Property", new { id = enquiry.ConvertedPropertyId.Value });
            if (enquiry.Status == "Converted")
            {
                TempData["Error"] = "This enquiry has already been converted.";
                return RedirectToAction(nameof(PropertyEnquiryDetails), new { id = enquiryId });
            }

            var property = new Property
            {
                OwnerName = enquiry.SubmitterName,
                OwnerMobile = enquiry.Mobile,
                OwnerWhatsApp = enquiry.WhatsApp,
                OwnerEmail = enquiry.Email,
                IsDirectOwner = enquiry.SubmitterType == "Owner",
                PropertyTitle = enquiry.PropertyTitle,
                PropertyType = enquiry.PropertyType ?? "Flat",
                PropertyPurpose = !string.IsNullOrWhiteSpace(enquiry.PropertyPurpose)
                    ? enquiry.PropertyPurpose
                    : (enquiry.ExpectedPrice.HasValue || !string.IsNullOrWhiteSpace(enquiry.ExpectedPriceText))
                        && (enquiry.ExpectedRent.HasValue || !string.IsNullOrWhiteSpace(enquiry.ExpectedRentText))
                            ? "For Sale & Rent"
                            : enquiry.IsRental ? "For Rent" : "For Sale",
                Location = enquiry.Location,
                Address = enquiry.Address,
                BHK = enquiry.BHK,
                CarpetArea = enquiry.CarpetArea,
                BuiltUpArea = enquiry.BuiltUpArea,
                PlotArea = enquiry.PlotArea,
                AreaUnit = enquiry.AreaUnit ?? "Sqft",
                ExpectedPrice = enquiry.ExpectedPrice,
                ExpectedPriceText = enquiry.ExpectedPriceText,
                PriceUnit = enquiry.PriceUnit ?? "Direct",
                PriceType = enquiry.PriceType ?? "Total",
                PriceNegotiable = enquiry.PriceNegotiable,
                MaintenanceCharges = enquiry.MaintenanceCharges,
                MaintenanceChargesText = enquiry.MaintenanceChargesText,
                IsRental = enquiry.IsRental,
                ExpectedRent = enquiry.ExpectedRent,
                ExpectedRentText = enquiry.ExpectedRentText,
                Facing = enquiry.Facing,
                Floor = enquiry.Floor,
                TotalFloors = enquiry.TotalFloors,
                Furnishing = enquiry.Furnishing,
                ParkingType = enquiry.ParkingType,
                AgeOfProperty = enquiry.AgeOfProperty,
                VideoLink = enquiry.VideoLink,
                Description = enquiry.Description,
                Availability = "Available",
                IsApproved = true
            };
            int propertyId;
            try
            {
                propertyId = await _propertyRepo.ConvertEnquiryToPropertyAsync(
                    enquiryId, property, enquiry.Photos);
            }
            catch (InvalidOperationException)
            {
                TempData["Error"] = "This enquiry has already been converted.";
                return RedirectToAction(nameof(PropertyEnquiryDetails), new { id = enquiryId });
            }

            TempData["Success"] = "Enquiry approved and added to inventory! Media references preserved.";
            return RedirectToAction("Details", "Property", new { id = propertyId });
        }
    }
}
