using System.ComponentModel.DataAnnotations;

namespace JayMatajiGroups.Models
{
    // ============================================================
    // Admin
    // ============================================================
    public class Admin
    {
        public int AdminId { get; set; }
        public string Username { get; set; } = "";
        public string PasswordHash { get; set; } = "";
        public string FullName { get; set; } = "";
        public string? Email { get; set; }
        public string? Mobile { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // ============================================================
    // Customer
    // ============================================================
    public class Customer
    {
        public int CustomerId { get; set; }
        public string? CustomerCode { get; set; }
        [Required] public string FullName { get; set; } = "";
        [Required] public string Mobile { get; set; } = "";
        public string? WhatsApp { get; set; }
        public string? Email { get; set; }
        [Required] public string CustomerType { get; set; } = "Buyer";
        public string? PreferredLocation { get; set; }
        public decimal? BudgetMin { get; set; }
        [StringLength(50)] public string? BudgetMinText { get; set; }
        public decimal? BudgetMax { get; set; }
        [StringLength(50)] public string? BudgetMaxText { get; set; }
        public string BudgetMinDisplay => !string.IsNullOrWhiteSpace(BudgetMinText) ? BudgetMinText : BudgetMin.HasValue ? $"₹{BudgetMin:N0}" : "";
        public string BudgetMaxDisplay => !string.IsNullOrWhiteSpace(BudgetMaxText) ? BudgetMaxText : BudgetMax.HasValue ? $"₹{BudgetMax:N0}" : "";
        public string? PropertyType { get; set; }
        public string? BHK { get; set; }
        public string? AreaRequirement { get; set; }
        public string? Furnishing { get; set; }
        public string? Purpose { get; set; }
        public string? SpecialRequirements { get; set; }
        public string? LeadSource { get; set; }
        public DateTime? FollowUpDate { get; set; }
        public string Status { get; set; } = "Active";
        public int? AssignedBrokerId { get; set; }
        public bool IsDirectCustomer { get; set; } = true;
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        // Joined
        public string? BrokerName { get; set; }
    }

    // ============================================================
    // CustomerRequirement
    // ============================================================
    public class CustomerRequirement
    {
        public int RequirementId { get; set; }
        public int CustomerId { get; set; }
        [Required] public string Location { get; set; } = "";
        public string? PropertyType { get; set; }
        public decimal? BudgetMin { get; set; }
        [StringLength(50)] public string? BudgetMinText { get; set; }
        public decimal? BudgetMax { get; set; }
        [StringLength(50)] public string? BudgetMaxText { get; set; }
        public string BudgetMinDisplay => !string.IsNullOrWhiteSpace(BudgetMinText) ? BudgetMinText : BudgetMin.HasValue ? $"₹{BudgetMin:N0}" : "";
        public string BudgetMaxDisplay => !string.IsNullOrWhiteSpace(BudgetMaxText) ? BudgetMaxText : BudgetMax.HasValue ? $"₹{BudgetMax:N0}" : "";
        public decimal? AreaMin { get; set; }
        public decimal? AreaMax { get; set; }
        public string? BHK { get; set; }
        public string? Facing { get; set; }
        public string? FloorPreference { get; set; }
        public string? Furnishing { get; set; }
        public string? OtherRequirements { get; set; }
        public string Status { get; set; } = "Active";
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
        // Joined
        public string? CustomerName { get; set; }
        public string? Mobile { get; set; }
        public string? WhatsApp { get; set; }
    }

    // ============================================================
    // Property
    // ============================================================
    public class Property
    {
        public int PropertyId { get; set; }
        public string? PropertyCode { get; set; }
        [Required] public string OwnerName { get; set; } = "";
        [Required] public string OwnerMobile { get; set; } = "";
        public string? OwnerWhatsApp { get; set; }
        public string? OwnerEmail { get; set; }
        public string? PropertyTitle { get; set; }   // e.g. "Luxury 3 BHK near Metro"
        [Required] public string Location { get; set; } = "";
        public string? Address { get; set; }
        [Required] public string PropertyType { get; set; } = "Flat";
        public string? BHK { get; set; }
        public decimal? CarpetArea { get; set; }
        public decimal? BuiltUpArea { get; set; }
        public decimal? PlotArea { get; set; }
        public string? AreaUnit { get; set; } = "Sqft";   // Sqft | SqYard | SqMeter

        // ---- Property Availability / Purpose ----
        [Required] public string PropertyPurpose { get; set; } = "For Sale";

        // Sale fields
        public decimal? ExpectedPrice { get; set; }
        [StringLength(50)] public string? ExpectedPriceText { get; set; }
        public string SalePriceDisplay => !string.IsNullOrWhiteSpace(ExpectedPriceText) ? ExpectedPriceText : PriceHelper.Format(ExpectedPrice);
        public string? PriceUnit { get; set; } = "Direct";     // Direct | Lakh | Crore | Thousand
        public string? PriceType { get; set; } = "Total";      // Total | PerSqft | PerSqYard | PerSqMeter
        public bool PriceNegotiable { get; set; }
        public decimal? MaintenanceCharges { get; set; }
        [StringLength(50)] public string? MaintenanceChargesText { get; set; }
        public string MaintenanceDisplay => !string.IsNullOrWhiteSpace(MaintenanceChargesText) ? MaintenanceChargesText : MaintenanceCharges.HasValue ? $"₹{MaintenanceCharges:N0}" : "";

        // Rental fields
        public bool IsRental { get; set; }
        public decimal? ExpectedRent { get; set; }
        [StringLength(50)] public string? ExpectedRentText { get; set; }
        public string RentDisplay => !string.IsNullOrWhiteSpace(ExpectedRentText) ? ExpectedRentText : ExpectedRent.HasValue ? $"₹{ExpectedRent:N0}" : "";
        public decimal? SecurityDeposit { get; set; }
        [StringLength(50)] public string? SecurityDepositText { get; set; }
        public string DepositDisplay => !string.IsNullOrWhiteSpace(SecurityDepositText) ? SecurityDepositText : SecurityDeposit.HasValue ? $"₹{SecurityDeposit:N0}" : "";
        public string? LeaseDuration { get; set; }

        public string? Facing { get; set; }
        public string? Floor { get; set; }
        public int? TotalFloors { get; set; }
        public string? Furnishing { get; set; }
        public string? ParkingType { get; set; }
        public int? AgeOfProperty { get; set; }
        public string? VideoLink { get; set; }
        public string? Description { get; set; }
        public string Availability { get; set; } = "Available";
        public bool IsDirectOwner { get; set; } = true;
        public int? AssignedBrokerId { get; set; }
        public bool IsApproved { get; set; } = true;
        public DateTime DateAdded { get; set; }
        public DateTime UpdatedAt { get; set; }
        // Joined
        public string? BrokerName { get; set; }
        public string? PrimaryPhoto { get; set; }
        public List<PropertyPhoto> Photos { get; set; } = new();

        // Helper: display price label based on purpose
        public string PriceDisplay
        {
            get
            {
                if (PropertyPurpose == "For Rent")
                    return !string.IsNullOrWhiteSpace(RentDisplay) ? $"{RentDisplay}/mo" : "Price on Request";
                if (PropertyPurpose != "For Sale & Rent") return SalePriceDisplay;

                var hasSalePrice = ExpectedPrice.HasValue || !string.IsNullOrWhiteSpace(ExpectedPriceText);
                var hasRentPrice = ExpectedRent.HasValue || !string.IsNullOrWhiteSpace(ExpectedRentText);
                if (hasSalePrice && hasRentPrice) return $"{SalePriceDisplay} | {RentDisplay}/mo";
                if (hasSalePrice) return SalePriceDisplay;
                return hasRentPrice ? $"{RentDisplay}/mo" : "Price on Request";
            }
        }
    }

    // ============================================================
    // PropertyPhoto
    // ============================================================
    public class PropertyPhoto
    {
        public int PhotoId { get; set; }
        public int PropertyId { get; set; }
        public string FileName { get; set; } = "";
        public string FilePath { get; set; } = "";      // legacy local path (kept for backward compat)
        public string? IkFileId { get; set; }           // ImageKit FileId (for deletion)
        public string? IkFileUrl { get; set; }          // ImageKit CDN URL
        public string FileType { get; set; } = "image"; // "image" | "video"
        public bool IsPrimary { get; set; }
        public int SortOrder { get; set; }
        public DateTime UploadedAt { get; set; }

        /// <summary>Returns IkFileUrl if available, falls back to local FilePath.</summary>
        public string DisplayUrl => !string.IsNullOrEmpty(IkFileUrl) ? IkFileUrl : FilePath;
    }

    // ============================================================
    // Broker
    // ============================================================
    public class Broker
    {
        public int BrokerId { get; set; }
        public string? BrokerCode { get; set; }
        [Required] public string Name { get; set; } = "";
        public string? AgencyName { get; set; }
        [Required] public string Mobile { get; set; } = "";
        public string? WhatsApp { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public string? AreaCovered { get; set; }
        public string? BrokerType { get; set; }
        public string CommissionType { get; set; } = "Percentage";
        public decimal CommissionValue { get; set; }
        public string? BankName { get; set; }
        public string? AccountNumber { get; set; }
        public string? IFSC { get; set; }
        public string? UPIId { get; set; }
        public string Status { get; set; } = "Active";
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        public DateTime UpdatedAt { get; set; }
    }

    // ============================================================
    // BrokerChain
    // ============================================================
    public class CustomerBrokerChain
    {
        public int ChainId { get; set; }
        public int CustomerId { get; set; }
        public int BrokerId { get; set; }
        public int ChainOrder { get; set; }
        public string CommissionType { get; set; } = "Percentage";
        public decimal CommissionValue { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        // Joined
        public string? BrokerName { get; set; }
        public string? BrokerMobile { get; set; }
    }

    public class PropertyBrokerChain
    {
        public int ChainId { get; set; }
        public int PropertyId { get; set; }
        public int BrokerId { get; set; }
        public int ChainOrder { get; set; }
        public string CommissionType { get; set; } = "Percentage";
        public decimal CommissionValue { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        // Joined
        public string? BrokerName { get; set; }
        public string? BrokerMobile { get; set; }
    }

    // ============================================================
    // Deal
    // ============================================================
    public class Deal
    {
        public int DealId { get; set; }
        public string? DealCode { get; set; }
        public int CustomerId { get; set; }
        public int PropertyId { get; set; }
        public int? RequirementId { get; set; }
        [Required] public decimal DealAmount { get; set; }
        public decimal BrokeragePercent { get; set; } = 2;
        public decimal TotalBrokerage { get; set; }
        public string WhoPaysBrokerage { get; set; } = "Buyer";
        public decimal BuyerBrokerageAmt { get; set; }
        public decimal SellerBrokerageAmt { get; set; }
        public decimal CompanyCommission { get; set; }
        public DateTime DealDate { get; set; }
        public string DealStatus { get; set; } = "Closed";
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
        // Joined
        public string? CustomerName { get; set; }
        public string? PropertyCode { get; set; }
        public string? PropertyLocation { get; set; }
        public string? BHK { get; set; }
        public string? PropertyType { get; set; }
        public decimal? ExpectedPrice { get; set; }
        public string? CustomerMobile { get; set; }
    }

    // ============================================================
    // DealBrokerage
    // ============================================================
    public class DealBrokerage
    {
        public int BrokerageId { get; set; }
        public int DealId { get; set; }
        public int BrokerId { get; set; }
        public string ChainSide { get; set; } = "Customer";
        public string CommissionType { get; set; } = "Fixed";
        public decimal? CommissionValue { get; set; }
        public decimal CommissionAmount { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal PendingAmount { get; set; }
        public string Status { get; set; } = "Pending";
        public DateTime CreatedAt { get; set; }
        // Joined
        public string? BrokerName { get; set; }
        public string? BrokerMobile { get; set; }
    }

    // ============================================================
    // BrokerPayment
    // ============================================================
    public class BrokerPayment
    {
        public int PaymentId { get; set; }
        public int BrokerageId { get; set; }
        public int DealId { get; set; }
        public int BrokerId { get; set; }
        public decimal PaymentAmount { get; set; }
        public DateTime PaymentDate { get; set; }
        public string? PaymentMode { get; set; }
        public string? TransactionRef { get; set; }
        public string? Notes { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // ============================================================
    // FollowUp
    // ============================================================
    public class FollowUp
    {
        public int FollowUpId { get; set; }
        public int CustomerId { get; set; }
        [Required] public DateTime FollowUpDate { get; set; }
        public TimeSpan? FollowUpTime { get; set; }
        public string? CallNotes { get; set; }
        public string Status { get; set; } = "Pending";
        public DateTime? NextFollowUpDate { get; set; }
        public DateTime CreatedAt { get; set; }
        // Joined
        public string? CustomerName { get; set; }
        public string? CustomerMobile { get; set; }
        public string? CustomerWhatsApp { get; set; }
        public string? CustomerType { get; set; }
    }

    // ============================================================
    // MatchingHistory
    // ============================================================
    public class MatchingHistory
    {
        public int MatchId { get; set; }
        public int RequirementId { get; set; }
        public int PropertyId { get; set; }
        public int MatchPercent { get; set; }
        public string? MatchReasons { get; set; }
        public bool IsSharedViaWhatsApp { get; set; }
        public DateTime? SharedAt { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // ============================================================
    // CustomerEnquiry (Public Form)
    // ============================================================
    public class CustomerEnquiry
    {
        public int EnquiryId { get; set; }
        public string? EnquiryCode { get; set; }
        [Required] public string FullName { get; set; } = "";
        [Required] public string Mobile { get; set; } = "";
        public string? WhatsApp { get; set; }
        public string? Email { get; set; }
        public string? Purpose { get; set; }
        public string? PropertyType { get; set; }
        public string? PreferredLocation { get; set; }
        public decimal? BudgetFrom { get; set; }
        [StringLength(50)] public string? BudgetFromText { get; set; }
        public decimal? BudgetTo { get; set; }
        [StringLength(50)] public string? BudgetToText { get; set; }
        public string BudgetFromDisplay => !string.IsNullOrWhiteSpace(BudgetFromText) ? BudgetFromText : BudgetFrom.HasValue ? $"₹{BudgetFrom:N0}" : "";
        public string BudgetToDisplay => !string.IsNullOrWhiteSpace(BudgetToText) ? BudgetToText : BudgetTo.HasValue ? $"₹{BudgetTo:N0}" : "";
        public string? BHK { get; set; }
        public string? AreaRequired { get; set; }
        public string? Furnishing { get; set; }
        public string? Facing { get; set; }
        public string? AdditionalRequirements { get; set; }
        public string? PreferredContactTime { get; set; }
        public string Status { get; set; } = "New";
        public int? ConvertedCustomerId { get; set; }
        public string? AdminNotes { get; set; }
        public DateTime SubmittedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? IPAddress { get; set; }
    }

    // ============================================================
    // PropertyEnquiry (Public Form)
    // ============================================================
    public class PropertyEnquiry
    {
        public int EnquiryId { get; set; }
        public string? EnquiryCode { get; set; }
        [Required] public string SubmitterName { get; set; } = "";
        [Required] public string Mobile { get; set; } = "";
        public string? WhatsApp { get; set; }
        public string? Email { get; set; }
        public string? SubmitterType { get; set; }
        public string? PropertyTitle { get; set; }
        public string? PropertyType { get; set; }
        [Required] public string Location { get; set; } = "";
        public string? Address { get; set; }
        public string? BHK { get; set; }
        [Range(typeof(decimal), "0", "99999999.99", ErrorMessage = "Carpet area must be between 0 and 99,999,999.99.")]
        public decimal? CarpetArea { get; set; }
        [Range(typeof(decimal), "0", "99999999.99", ErrorMessage = "Built-up area must be between 0 and 99,999,999.99.")]
        public decimal? BuiltUpArea { get; set; }
        [Range(typeof(decimal), "0", "99999999.99", ErrorMessage = "Plot area must be between 0 and 99,999,999.99.")]
        public decimal? PlotArea { get; set; }
        public string? AreaUnit { get; set; } = "Sqft";
        [Required] public string PropertyPurpose { get; set; } = "For Sale";
        public decimal? ExpectedPrice { get; set; }
        [StringLength(50)] public string? ExpectedPriceText { get; set; }
        public string SalePriceDisplay => !string.IsNullOrWhiteSpace(ExpectedPriceText) ? ExpectedPriceText : PriceHelper.Format(ExpectedPrice);
        public string? PriceUnit { get; set; } = "Direct";
        public string? PriceType { get; set; } = "Total";
        public bool PriceNegotiable { get; set; }
        public decimal? MaintenanceCharges { get; set; }
        [StringLength(50)] public string? MaintenanceChargesText { get; set; }
        public string MaintenanceDisplay => !string.IsNullOrWhiteSpace(MaintenanceChargesText) ? MaintenanceChargesText : MaintenanceCharges.HasValue ? $"₹{MaintenanceCharges:N0}" : "";
        public bool IsRental { get; set; }
        public decimal? ExpectedRent { get; set; }
        [StringLength(50)] public string? ExpectedRentText { get; set; }
        public string RentDisplay => !string.IsNullOrWhiteSpace(ExpectedRentText) ? ExpectedRentText : ExpectedRent.HasValue ? $"₹{ExpectedRent:N0}" : "";
        public string? Facing { get; set; }
        public string? Floor { get; set; }
        public int? TotalFloors { get; set; }
        public string? Furnishing { get; set; }
        public string? ParkingType { get; set; }
        public int? AgeOfProperty { get; set; }
        public string? VideoLink { get; set; }
        public string? Description { get; set; }
        public string? BrokerChainDetails { get; set; }
        public string Status { get; set; } = "New";
        public int? ConvertedPropertyId { get; set; }
        public string? AdminNotes { get; set; }
        public DateTime SubmittedAt { get; set; }
        public DateTime? ReviewedAt { get; set; }
        public string? IPAddress { get; set; }
        public int PhotoCount { get; set; }
        public List<PropertyEnquiryPhoto> Photos { get; set; } = new();

        // Computed display price
        public string PriceDisplay => (!string.IsNullOrWhiteSpace(ExpectedPriceText) || ExpectedPrice.HasValue)
            && (!string.IsNullOrWhiteSpace(ExpectedRentText) || ExpectedRent.HasValue)
                ? $"{SalePriceDisplay} sale | {RentDisplay}/mo rent"
            : (!string.IsNullOrWhiteSpace(ExpectedRentText) || ExpectedRent.HasValue) && (IsRental || string.IsNullOrWhiteSpace(ExpectedPriceText) && !ExpectedPrice.HasValue)
                ? $"{RentDisplay}/mo"
                : SalePriceDisplay;
    }

    public class PropertyEnquiryPhoto
    {
        public int PhotoId { get; set; }
        public int EnquiryId { get; set; }
        public string FileName { get; set; } = "";
        public string FilePath { get; set; } = "";      // legacy
        public string? IkFileId { get; set; }
        public string? IkFileUrl { get; set; }
        public string FileType { get; set; } = "image";
        public DateTime UploadedAt { get; set; }

        public string DisplayUrl => !string.IsNullOrEmpty(IkFileUrl) ? IkFileUrl : FilePath;
    }

    // ============================================================
    // ActivityLog
    // ============================================================
    public class ActivityLog
    {
        public int LogId { get; set; }
        public string ActivityType { get; set; } = "";
        public string Description { get; set; } = "";
        public string? EntityType { get; set; }
        public int? EntityId { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    // ============================================================
    // Dashboard Stats
    // ============================================================
    public class DashboardStats
    {
        public int TotalCustomers { get; set; }
        public int ActiveRequirements { get; set; }
        public int AvailableProperties { get; set; }
        public int RecentMatches { get; set; }
        public int NewLeads { get; set; }
        public int TodaysFollowUps { get; set; }
        public int ClosedDeals { get; set; }
        public decimal TotalBrokerage { get; set; }
        public decimal CompanyEarnings { get; set; }
    }

    // ============================================================
    // Property Match Result
    // ============================================================
    public class PropertyMatchResult
    {
        public Property Property { get; set; } = new();
        public int MatchPercent { get; set; }
        public List<string> MatchReasons { get; set; } = new();
        public List<string> MismatchReasons { get; set; } = new();
    }

    // ============================================================
    // PropertyShareViewModel — customer-facing DTO (NO owner info)
    // ============================================================
    public class PropertyShareViewModel
    {
        public int PropertyId { get; set; }
        public string? PropertyCode { get; set; }
        public string PropertyType { get; set; } = "";
        public string? BHK { get; set; }
        public string? Location { get; set; }
        public string? Address { get; set; }
        public string PropertyPurpose { get; set; } = "For Sale";
        public decimal? ExpectedPrice { get; set; }
        public string? ExpectedPriceText { get; set; }
        public decimal? ExpectedRent { get; set; }
        public string? ExpectedRentText { get; set; }
        public decimal? SecurityDeposit { get; set; }
        public string? SecurityDepositText { get; set; }
        public string? LeaseDuration { get; set; }
        public decimal? CarpetArea { get; set; }
        public decimal? BuiltUpArea { get; set; }
        public string? Facing { get; set; }
        public string? Floor { get; set; }
        public int? TotalFloors { get; set; }
        public string? Furnishing { get; set; }
        public string? ParkingType { get; set; }
        public int? AgeOfProperty { get; set; }
        public string? VideoLink { get; set; }
        public string? Description { get; set; }
        public string Availability { get; set; } = "Available";
        public List<PropertyPhoto> Photos { get; set; } = new();

        // Computed helpers
        public string PriceDisplay
        {
            get
            {
                if (PropertyPurpose == "For Rent")
                    return ExpectedRent.HasValue || !string.IsNullOrWhiteSpace(ExpectedRentText)
                        ? $"{(!string.IsNullOrWhiteSpace(ExpectedRentText) ? ExpectedRentText : $"₹{ExpectedRent:N0}")} / month"
                        : "Price on Request";
                if (PropertyPurpose != "For Sale & Rent")
                    return !string.IsNullOrWhiteSpace(ExpectedPriceText) ? ExpectedPriceText : PriceHelper.Format(ExpectedPrice);

                var hasSalePrice = ExpectedPrice.HasValue || !string.IsNullOrWhiteSpace(ExpectedPriceText);
                var hasRentPrice = ExpectedRent.HasValue || !string.IsNullOrWhiteSpace(ExpectedRentText);
                var sale = !string.IsNullOrWhiteSpace(ExpectedPriceText) ? ExpectedPriceText : PriceHelper.Format(ExpectedPrice);
                var rent = !string.IsNullOrWhiteSpace(ExpectedRentText) ? ExpectedRentText : $"₹{ExpectedRent:N0}";
                if (hasSalePrice && hasRentPrice) return $"{sale} sale  |  {rent}/mo rent";
                if (hasSalePrice) return $"{sale} sale";
                return hasRentPrice ? $"{rent}/mo rent" : "Price on Request";
            }
        }

        public decimal? PricePerSqFt =>
            ExpectedPrice.HasValue && CarpetArea.HasValue && CarpetArea > 0
                ? Math.Round(ExpectedPrice.Value / CarpetArea.Value, 0)
                : null;

        /// <summary>Map a full Property to the safe share DTO.</summary>
        public static PropertyShareViewModel From(Property p) => new()
        {
            PropertyId = p.PropertyId,
            PropertyCode = p.PropertyCode,
            PropertyType = p.PropertyType,
            BHK = p.BHK,
            Location = p.Location,
            Address = p.Address,
            PropertyPurpose = p.PropertyPurpose,
            ExpectedPrice = p.ExpectedPrice,
            ExpectedPriceText = p.ExpectedPriceText,
            ExpectedRent = p.ExpectedRent,
            ExpectedRentText = p.ExpectedRentText,
            SecurityDeposit = p.SecurityDeposit,
            SecurityDepositText = p.SecurityDepositText,
            LeaseDuration = p.LeaseDuration,
            CarpetArea = p.CarpetArea,
            BuiltUpArea = p.BuiltUpArea,
            Facing = p.Facing,
            Floor = p.Floor,
            TotalFloors = p.TotalFloors,
            Furnishing = p.Furnishing,
            ParkingType = p.ParkingType,
            AgeOfProperty = p.AgeOfProperty,
            VideoLink = p.VideoLink,
            Description = p.Description,
            Availability = p.Availability,
            Photos = p.Photos
        };
    }

    // ============================================================
    // Indian Currency Price Helper  (used everywhere in the CRM)
    // ============================================================
    public static class PriceHelper
    {
        /// <summary>
        /// Format a decimal amount in Indian currency notation.
        /// 500000 → ₹5 Lakh   |   7500000 → ₹75 Lakh
        /// 10000000 → ₹1 Cr   |   15000000 → ₹1.50 Cr
        /// Returns "Price on Request" if amount is null or 0.
        /// </summary>
        public static string Format(decimal? amount)
        {
            if (!amount.HasValue || amount == 0) return "Price on Request";
            if (amount >= 10_000_000m)
            {
                var cr = amount.Value / 10_000_000m;
                return $"₹{cr:0.##} Cr";
            }
            if (amount >= 100_000m)
            {
                var lakh = amount.Value / 100_000m;
                return $"₹{lakh:0.##} Lakh";
            }
            if (amount >= 1_000m)
            {
                var k = amount.Value / 1_000m;
                return $"₹{k:0.##}K";
            }
            return $"₹{amount:N0}";
        }

        /// <summary>Convert user-entered amount+unit into actual stored decimal.</summary>
        public static decimal ToActual(decimal amount, string unit) => unit?.ToLower() switch
        {
            "crore" => amount * 10_000_000m,
            "lakh"  => amount * 100_000m,
            "thousand" => amount * 1_000m,
            _ => amount   // "direct"
        };
    }
}
