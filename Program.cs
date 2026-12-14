using LSGEyeCamp.Models;
using LSGEyeCamp.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages();
builder.Services.AddScoped<IEyeCampRepository, EyeCampRepository>();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
}

app.UseStaticFiles();
app.UseRouting();
app.UseAuthorization();

// Minimal API endpoints for Eye Camp operations
app.MapPost("/api/eyecamp/save", async (EyeCampCreateRequest req, IEyeCampRepository repo) =>
{
    if (string.IsNullOrWhiteSpace(req.ITSNo))
    {
        return Results.BadRequest(new ApiResponse<long>
        {
            Success = false,
            Message = "ITS Number is required."
        });
    }

    req.ITSNo = req.ITSNo.Trim();
    if (!System.Text.RegularExpressions.Regex.IsMatch(req.ITSNo, @"^\d{8}$"))
    {
        return Results.BadRequest(new ApiResponse<long>
        {
            Success = false,
            Message = "ITS Number must be an 8-digit numeric value."
        });
    }

    if (string.IsNullOrWhiteSpace(req.Gender) || 
        (!req.Gender.Equals("Male", StringComparison.OrdinalIgnoreCase) && 
         !req.Gender.Equals("Female", StringComparison.OrdinalIgnoreCase)))
    {
        return Results.BadRequest(new ApiResponse<long>
        {
            Success = false,
            Message = "Gender must be either 'Male' or 'Female'."
        });
    }

    if (!req.Age.HasValue || req.Age < 1 || req.Age > 120)
    {
        return Results.BadRequest(new ApiResponse<long>
        {
            Success = false,
            Message = "Age must be a valid number between 1 and 120."
        });
    }

    if ((req.LeftEyeIop is < 0 or > 100) || (req.RightEyeIop is < 0 or > 100))
    {
        return Results.BadRequest(new ApiResponse<long>
        {
            Success = false,
            Message = "Eye pressure (IOP) must be between 0 and 100 mmHg."
        });
    }

    if (req.FirstTimeDetection && string.IsNullOrWhiteSpace(req.Remarks))
    {
        return Results.BadRequest(new ApiResponse<long>
        {
            Success = false,
            Message = "Remarks are required when First Time Detection is Yes."
        });
    }

    try
    {
        long id = await repo.InsertAsync(req);
        return Results.Ok(new ApiResponse<object>
        {
            Success = true,
            Message = $"Screening record for ITS {req.ITSNo} saved successfully (ID #{id}).",
            Data = new { Id = id, ITSNo = req.ITSNo }
        });
    }
    catch (Exception ex)
    {
        return Results.Json(new ApiResponse<long>
        {
            Success = false,
            Message = $"Failed to save entry: {ex.Message}"
        }, statusCode: 500);
    }
});

app.MapGet("/api/eyecamp/recent", async (IEyeCampRepository repo) =>
{
    try
    {
        var recent = await repo.GetRecentEntriesAsync(15);
        return Results.Ok(new ApiResponse<List<EyeCampEntry>>
        {
            Success = true,
            Data = recent
        });
    }
    catch (Exception ex)
    {
        return Results.Json(new ApiResponse<List<EyeCampEntry>>
        {
            Success = false,
            Message = ex.Message
        }, statusCode: 500);
    }
});

app.MapGet("/api/eyecamp/today", async (IEyeCampRepository repo) =>
{
    try
    {
        var rows = await repo.GetTodayEntriesAsync();
        return Results.Ok(new ApiResponse<List<TodayScreeningRow>> { Success = true, Data = rows });
    }
    catch (Exception ex)
    {
        return Results.Json(new ApiResponse<List<TodayScreeningRow>>
        {
            Success = false,
            Message = ex.Message
        }, statusCode: 500);
    }
});

app.MapGet("/api/eyecamp/export/today", async (IEyeCampRepository repo) =>
{
    try
    {
        var entries = await repo.GetTodayFullEntriesAsync();
        var bytes = EyeCampExcelExporter.Build(entries, DateTime.Now);
        return Results.File(
            bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"EyeCamp_Screening_{DateTime.Now:yyyy-MM-dd}.xlsx");
    }
    catch (Exception ex)
    {
        return Results.Json(new ApiResponse<object> { Success = false, Message = ex.Message }, statusCode: 500);
    }
});

app.MapGet("/api/eyecamp/stats", async (IEyeCampRepository repo) =>
{
    try
    {
        var (total, firstTime, glasses, cataracts, glcHigh, glcLow, glcNormal) = await repo.GetTodayStatsAsync();
        return Results.Ok(new ApiResponse<object>
        {
            Success = true,
            Data = new
            {
                TotalToday = total,
                FirstTimeCount = firstTime,
                GlassesCount = glasses,
                CataractsCount = cataracts,
                GlaucomaHighCount = glcHigh,
                GlaucomaLowCount = glcLow,
                GlaucomaNormalCount = glcNormal
            }
        });
    }
    catch (Exception ex)
    {
        return Results.Json(new ApiResponse<object>
        {
            Success = false,
            Message = ex.Message
        }, statusCode: 500);
    }
});

app.MapRazorPages();

app.Run();
