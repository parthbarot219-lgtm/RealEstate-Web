using JayMatajiGroups.Models;
using JayMatajiGroups.Repositories;

namespace JayMatajiGroups.Services
{
    /// <summary>
    /// Pure C# property matching - no AI API calls, no external costs.
    /// Scores each property against a customer requirement using weighted criteria.
    /// </summary>
    public class MatchingService
    {
        private readonly PropertyRepository _propertyRepo;

        // Criterion weights - must add to 100
        private const int W_LOCATION = 30;
        private const int W_PROPERTY_TYPE = 20;
        private const int W_BUDGET = 20;
        private const int W_BHK = 15;
        private const int W_AREA = 10;
        private const int W_FURNISHING = 5;

        public MatchingService(PropertyRepository propertyRepo)
        {
            _propertyRepo = propertyRepo;
        }

        public async Task<List<PropertyMatchResult>> MatchAsync(CustomerRequirement req)
        {
            var properties = await _propertyRepo.GetForMatchingAsync(req.RequirementId);
            var results = new List<PropertyMatchResult>();

            foreach (var prop in properties)
            {
                var result = Score(req, prop);
                if (result.MatchPercent > 0)
                    results.Add(result);
            }

            return results.OrderByDescending(r => r.MatchPercent).ToList();
        }

        private PropertyMatchResult Score(CustomerRequirement req, Property prop)
        {
            var result = new PropertyMatchResult { Property = prop };
            int score = 0;

            // --- Location (30 pts) ---
            if (!string.IsNullOrEmpty(req.Location) && !string.IsNullOrEmpty(prop.Location))
            {
                var reqLoc = req.Location.ToLower().Trim();
                var propLoc = prop.Location.ToLower().Trim();
                if (propLoc == reqLoc)
                {
                    score += W_LOCATION;
                    result.MatchReasons.Add($"✅ Location matches: {prop.Location}");
                }
                else if (propLoc.Contains(reqLoc) || reqLoc.Contains(propLoc))
                {
                    score += (int)(W_LOCATION * 0.7);
                    result.MatchReasons.Add($"✅ Location nearby: {prop.Location}");
                }
                else
                {
                    result.MismatchReasons.Add($"❌ Location differs: Need {req.Location}, Got {prop.Location}");
                }
            }

            // --- Property Type (20 pts) ---
            if (!string.IsNullOrEmpty(req.PropertyType) && !string.IsNullOrEmpty(prop.PropertyType))
            {
                if (string.Equals(req.PropertyType, prop.PropertyType, StringComparison.OrdinalIgnoreCase))
                {
                    score += W_PROPERTY_TYPE;
                    result.MatchReasons.Add($"✅ Property type: {prop.PropertyType}");
                }
                else
                {
                    result.MismatchReasons.Add($"❌ Property type: Need {req.PropertyType}, Got {prop.PropertyType}");
                }
            }
            else
            {
                score += W_PROPERTY_TYPE; // Not specified = matches anything
            }

            // --- Budget (20 pts) ---
            decimal? propPrice = prop.IsRental ? prop.ExpectedRent : prop.ExpectedPrice;
            if (req.BudgetMin.HasValue || req.BudgetMax.HasValue)
            {
                if (propPrice.HasValue)
                {
                    bool inBudget = (!req.BudgetMin.HasValue || propPrice >= req.BudgetMin.Value) &&
                                   (!req.BudgetMax.HasValue || propPrice <= req.BudgetMax.Value);
                    if (inBudget)
                    {
                        score += W_BUDGET;
                        result.MatchReasons.Add($"✅ Price ₹{propPrice:N0} within budget");
                    }
                    else
                    {
                        // Partial credit if within 15% above max
                        if (req.BudgetMax.HasValue && propPrice <= req.BudgetMax.Value * 1.15m)
                        {
                            score += (int)(W_BUDGET * 0.5);
                            result.MatchReasons.Add($"⚠️ Price ₹{propPrice:N0} slightly above budget");
                        }
                        else
                        {
                            result.MismatchReasons.Add($"❌ Price ₹{propPrice:N0} out of budget (₹{req.BudgetMin:N0}–₹{req.BudgetMax:N0})");
                        }
                    }
                }
            }
            else
            {
                score += W_BUDGET;
            }

            // --- BHK (15 pts) ---
            if (!string.IsNullOrEmpty(req.BHK) && !string.IsNullOrEmpty(prop.BHK))
            {
                if (string.Equals(req.BHK, prop.BHK, StringComparison.OrdinalIgnoreCase))
                {
                    score += W_BHK;
                    result.MatchReasons.Add($"✅ BHK: {prop.BHK}");
                }
                else
                {
                    result.MismatchReasons.Add($"❌ BHK: Need {req.BHK}, Got {prop.BHK}");
                }
            }
            else
            {
                score += W_BHK;
            }

            // --- Area (10 pts) ---
            if (req.AreaMin.HasValue || req.AreaMax.HasValue)
            {
                decimal? propArea = prop.CarpetArea ?? prop.BuiltUpArea;
                if (propArea.HasValue)
                {
                    bool inArea = (!req.AreaMin.HasValue || propArea >= req.AreaMin.Value) &&
                                  (!req.AreaMax.HasValue || propArea <= req.AreaMax.Value);
                    if (inArea)
                    {
                        score += W_AREA;
                        result.MatchReasons.Add($"✅ Area {propArea} sq.ft within range");
                    }
                    else
                    {
                        result.MismatchReasons.Add($"❌ Area {propArea} sq.ft out of range ({req.AreaMin}–{req.AreaMax} sq.ft)");
                    }
                }
                else
                {
                    score += (int)(W_AREA * 0.5);
                }
            }
            else
            {
                score += W_AREA;
            }

            // --- Furnishing (5 pts) ---
            if (!string.IsNullOrEmpty(req.Furnishing) && !string.IsNullOrEmpty(prop.Furnishing))
            {
                if (string.Equals(req.Furnishing, prop.Furnishing, StringComparison.OrdinalIgnoreCase))
                {
                    score += W_FURNISHING;
                    result.MatchReasons.Add($"✅ Furnishing: {prop.Furnishing}");
                }
                else if (req.Furnishing.ToLower() == "furnished" && prop.Furnishing.ToLower() == "semi-furnished")
                {
                    score += (int)(W_FURNISHING * 0.5);
                    result.MatchReasons.Add($"⚠️ Furnishing: Semi-furnished (need Furnished)");
                }
                else
                {
                    result.MismatchReasons.Add($"❌ Furnishing: Need {req.Furnishing}, Got {prop.Furnishing}");
                }
            }
            else
            {
                score += W_FURNISHING;
            }

            result.MatchPercent = Math.Min(score, 100);
            return result;
        }
    }
}
