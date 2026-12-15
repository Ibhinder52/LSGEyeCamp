using System.ComponentModel.DataAnnotations;

namespace LSGEyeCamp.Models;

/// <summary>
/// Glaucoma screening based on intraocular pressure (mmHg).
/// Below 10 = Low, 10 to 24 = Normal, above 24 = High risk of glaucoma.
/// </summary>
public static class GlaucomaClassifier
{
    public const string Low = "Low";
    public const string Normal = "Normal";
    public const string HighRisk = "High Risk of Glaucoma";

    public static string? GetStatus(decimal? iop)
    {
        if (iop is null) return null;
        if (iop < 10m) return Low;
        if (iop <= 24m) return Normal;
        return HighRisk;
    }

    /// <summary>Overall result for a person: worst eye wins (High Risk &gt; Low &gt; Normal).</summary>
    public static string? Overall(string? right, string? left)
    {
        if (right == HighRisk || left == HighRisk) return HighRisk;
        if (right == Low || left == Low) return Low;
        if (right == Normal || left == Normal) return Normal;
        return null;
    }
}

public class GlaucomaEntry
{
    public long Id { get; set; }
    public string ITSNo { get; set; } = string.Empty;
    public string? Gender { get; set; }
    public int? Age { get; set; }
    public decimal? RightEyeIop { get; set; }
    public decimal? LeftEyeIop { get; set; }
    public string? RightEyeStatus { get; set; }
    public string? LeftEyeStatus { get; set; }
    public string? Remarks { get; set; }
    public DateTime CreatedDate { get; set; }
}

public class GlaucomaCreateRequest
{
    [Required(ErrorMessage = "ITS Number is required")]
    [RegularExpression(@"^\d{8}$", ErrorMessage = "ITS Number must be an 8-digit number")]
    public string ITSNo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Gender selection is required")]
    [RegularExpression(@"^(Male|Female)$", ErrorMessage = "Gender must be Male or Female")]
    public string Gender { get; set; } = string.Empty;

    [Required(ErrorMessage = "Age is required")]
    [Range(1, 120, ErrorMessage = "Age must be between 1 and 120")]
    public int? Age { get; set; }

    [Range(0, 100, ErrorMessage = "Right eye IOP must be between 0 and 100 mmHg")]
    public decimal? RightEyeIop { get; set; }

    [Range(0, 100, ErrorMessage = "Left eye IOP must be between 0 and 100 mmHg")]
    public decimal? LeftEyeIop { get; set; }

    [MaxLength(500)]
    public string? Remarks { get; set; }
}

public record GlaucomaStats(int Total, int Low, int Normal, int High);
