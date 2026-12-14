using System.ComponentModel.DataAnnotations;

namespace LSGEyeCamp.Models;

public class EyeCampEntry
{
    public long Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string ITSNo { get; set; } = string.Empty;

    [Required]
    [MaxLength(10)]
    public string Gender { get; set; } = string.Empty;

    [Range(1, 120)]
    public int Age { get; set; }

    public bool CurrentlyWearingGlasses { get; set; }

    public bool CataractsDetected { get; set; }

    public bool FirstTimeDetection { get; set; }

    [MaxLength(50)]
    public string? DistanceVisionLeft { get; set; }

    [MaxLength(50)]
    public string? DistanceVisionRight { get; set; }

    [MaxLength(50)]
    public string? NearVisionLeft { get; set; }

    [MaxLength(50)]
    public string? NearVisionRight { get; set; }

    [MaxLength(50)]
    public string? ColorBlindnessLeft { get; set; }

    [MaxLength(50)]
    public string? ColorBlindnessRight { get; set; }

    [MaxLength(50)]
    public string? RightEyeSph { get; set; }

    [MaxLength(50)]
    public string? RightEyeCyl { get; set; }

    [MaxLength(50)]
    public string? RightEyeAxis { get; set; }

    [MaxLength(50)]
    public string? RightEyeAdd { get; set; }

    [MaxLength(50)]
    public string? RightEyeVa { get; set; }

    [MaxLength(50)]
    public string? LeftEyeSph { get; set; }

    [MaxLength(50)]
    public string? LeftEyeCyl { get; set; }

    [MaxLength(50)]
    public string? LeftEyeAxis { get; set; }

    [MaxLength(50)]
    public string? LeftEyeAdd { get; set; }

    [MaxLength(50)]
    public string? LeftEyeVa { get; set; }

    public decimal? LeftEyeIop { get; set; }

    public decimal? RightEyeIop { get; set; }

    [MaxLength(50)]
    public string? LeftEyeGlaucomaStatus { get; set; }

    [MaxLength(50)]
    public string? RightEyeGlaucomaStatus { get; set; }

    [MaxLength(1000)]
    public string? Remarks { get; set; }

    public DateTime CreatedDate { get; set; } = DateTime.Now;

    public long? CreatedBy { get; set; }

    public DateTime? UpdatedDate { get; set; }

    public long? UpdatedBy { get; set; }

    public bool IsActive { get; set; } = true;
}

public class EyeCampCreateRequest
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

    public bool CurrentlyWearingGlasses { get; set; }

    public bool CataractsDetected { get; set; }

    public bool FirstTimeDetection { get; set; }

    [MaxLength(50, ErrorMessage = "Distance vision (left) cannot exceed 50 characters")]
    public string? DistanceVisionLeft { get; set; }

    [MaxLength(50, ErrorMessage = "Distance vision (right) cannot exceed 50 characters")]
    public string? DistanceVisionRight { get; set; }

    [MaxLength(50, ErrorMessage = "Near vision (left) cannot exceed 50 characters")]
    public string? NearVisionLeft { get; set; }

    [MaxLength(50, ErrorMessage = "Near vision (right) cannot exceed 50 characters")]
    public string? NearVisionRight { get; set; }

    [MaxLength(50, ErrorMessage = "Color blindness (left) cannot exceed 50 characters")]
    public string? ColorBlindnessLeft { get; set; }

    [MaxLength(50, ErrorMessage = "Color blindness (right) cannot exceed 50 characters")]
    public string? ColorBlindnessRight { get; set; }

    [MaxLength(50)]
    public string? RightEyeSph { get; set; }

    [MaxLength(50)]
    public string? RightEyeCyl { get; set; }

    [MaxLength(50)]
    public string? RightEyeAxis { get; set; }

    [MaxLength(50)]
    public string? RightEyeAdd { get; set; }

    [MaxLength(50)]
    public string? RightEyeVa { get; set; }

    [MaxLength(50)]
    public string? LeftEyeSph { get; set; }

    [MaxLength(50)]
    public string? LeftEyeCyl { get; set; }

    [MaxLength(50)]
    public string? LeftEyeAxis { get; set; }

    [MaxLength(50)]
    public string? LeftEyeAdd { get; set; }

    [MaxLength(50)]
    public string? LeftEyeVa { get; set; }

    [Range(0, 100, ErrorMessage = "Left eye IOP must be between 0 and 100 mmHg")]
    public decimal? LeftEyeIop { get; set; }

    [Range(0, 100, ErrorMessage = "Right eye IOP must be between 0 and 100 mmHg")]
    public decimal? RightEyeIop { get; set; }

    [MaxLength(1000, ErrorMessage = "Remarks cannot exceed 1000 characters")]
    public string? Remarks { get; set; }
}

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
}

public class TodayScreeningRow
{
    public long Id { get; set; }
    public string ITSNo { get; set; } = string.Empty;
    public string Gender { get; set; } = string.Empty;
    public int Age { get; set; }
    public decimal? RightEyeIop { get; set; }
    public decimal? LeftEyeIop { get; set; }
    public string? RightEyeGlaucomaStatus { get; set; }
    public string? LeftEyeGlaucomaStatus { get; set; }
    public DateTime CreatedDate { get; set; }
}

public class ApiResponse<T>
{
    public bool Success { get; set; }
    public string Message { get; set; } = string.Empty;
    public T? Data { get; set; }
}
