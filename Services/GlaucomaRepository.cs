using System.Data;
using Microsoft.Data.SqlClient;
using LSGEyeCamp.Models;

namespace LSGEyeCamp.Services;

public interface IGlaucomaRepository
{
    Task<long> InsertAsync(GlaucomaCreateRequest request);
    Task<List<GlaucomaEntry>> GetTodayAsync();
    Task<bool> ExistsTodayAsync(string itsNo);
}

public class GlaucomaRepository : IGlaucomaRepository
{
    /// <summary>Value stored in EyeCamp.CreatedBy to mark rows created by the Glaucoma Test form.</summary>
    public const long GlaucomaSource = -1;

    private readonly string _connectionString;
    private readonly ILogger<GlaucomaRepository> _logger;

    public GlaucomaRepository(IConfiguration configuration, ILogger<GlaucomaRepository> logger)
    {
        _connectionString = configuration.GetConnectionString("LSGUnified")
            ?? throw new InvalidOperationException("Connection string 'LSGUnified' is not configured.");
        _logger = logger;
    }

    public async Task<long> InsertAsync(GlaucomaCreateRequest request)
    {
        // Glaucoma tests are stored in the existing EyeCamp table. The screening-only columns get
        // neutral defaults and CreatedBy = GlaucomaSource marks the row so Eye Camp counts/exports skip it.
        const string sql = @"
            INSERT INTO [LSGUnified].[dbo].[EyeCamp]
                ([ITSNo], [Gender], [Age], [CurrentlyWearingGlasses], [CataractsDetected], [FirstTimeDetection],
                 [RightEyeIop], [LeftEyeIop], [RightEyeGlaucomaStatus], [LeftEyeGlaucomaStatus],
                 [Remarks], [CreatedDate], [CreatedBy], [IsActive])
            OUTPUT INSERTED.Id
            VALUES
                (@ITSNo, @Gender, @Age, 0, 0, 0,
                 @RightEyeIop, @LeftEyeIop, @RightEyeStatus, @LeftEyeStatus,
                 @Remarks, @CreatedDate, @CreatedBy, 1);";

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);

        command.Parameters.Add("@ITSNo", SqlDbType.NVarChar, 50).Value = request.ITSNo.Trim();
        command.Parameters.Add("@Gender", SqlDbType.VarChar, 10).Value = request.Gender.Trim();
        command.Parameters.Add("@Age", SqlDbType.Int).Value = request.Age ?? 0;
        AddIop(command, "@RightEyeIop", request.RightEyeIop);
        AddIop(command, "@LeftEyeIop", request.LeftEyeIop);
        command.Parameters.Add("@RightEyeStatus", SqlDbType.NVarChar, 50).Value =
            (object?)GlaucomaClassifier.GetStatus(request.RightEyeIop) ?? DBNull.Value;
        command.Parameters.Add("@LeftEyeStatus", SqlDbType.NVarChar, 50).Value =
            (object?)GlaucomaClassifier.GetStatus(request.LeftEyeIop) ?? DBNull.Value;
        command.Parameters.Add("@Remarks", SqlDbType.NVarChar, 500).Value =
            string.IsNullOrWhiteSpace(request.Remarks) ? DBNull.Value : request.Remarks.Trim();
        command.Parameters.Add("@CreatedDate", SqlDbType.DateTime2).Value = DateTime.Now;
        command.Parameters.Add("@CreatedBy", SqlDbType.BigInt).Value = GlaucomaSource;

        long id = Convert.ToInt64(await command.ExecuteScalarAsync());
        _logger.LogInformation("Glaucoma test saved. Id: {Id}, ITSNo: {ITSNo}", id, request.ITSNo);
        return id;
    }

    public async Task<List<GlaucomaEntry>> GetTodayAsync()
    {
        const string sql = @"
            SELECT [Id], [ITSNo], [RightEyeIop], [LeftEyeIop], [RightEyeGlaucomaStatus], [LeftEyeGlaucomaStatus], [Remarks], [CreatedDate], [Gender], [Age]
            FROM [LSGUnified].[dbo].[EyeCamp]
            WHERE [IsActive] = 1 AND [CreatedBy] = @CreatedBy AND CAST([CreatedDate] AS DATE) = CAST(GETDATE() AS DATE)
            ORDER BY [Id] DESC;";

        var list = new List<GlaucomaEntry>();
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@CreatedBy", SqlDbType.BigInt).Value = GlaucomaSource;
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new GlaucomaEntry
            {
                Id = reader.GetInt64(0),
                ITSNo = reader.GetString(1),
                RightEyeIop = reader.IsDBNull(2) ? null : reader.GetDecimal(2),
                LeftEyeIop = reader.IsDBNull(3) ? null : reader.GetDecimal(3),
                RightEyeStatus = reader.IsDBNull(4) ? null : reader.GetString(4),
                LeftEyeStatus = reader.IsDBNull(5) ? null : reader.GetString(5),
                Remarks = reader.IsDBNull(6) ? null : reader.GetString(6),
                CreatedDate = reader.GetDateTime(7),
                Gender = reader.IsDBNull(8) ? null : reader.GetString(8),
                Age = reader.IsDBNull(9) ? null : reader.GetInt32(9)
            });
        }
        return list;
    }

    public async Task<bool> ExistsTodayAsync(string itsNo)
    {
        const string sql = @"
            SELECT TOP 1 1 FROM [LSGUnified].[dbo].[EyeCamp]
            WHERE [ITSNo] = @ITSNo AND [IsActive] = 1 AND [CreatedBy] = @CreatedBy
              AND CAST([CreatedDate] AS DATE) = CAST(GETDATE() AS DATE);";

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@ITSNo", SqlDbType.NVarChar, 50).Value = itsNo.Trim();
        command.Parameters.Add("@CreatedBy", SqlDbType.BigInt).Value = GlaucomaSource;
        return await command.ExecuteScalarAsync() is not null;
    }

    private static void AddIop(SqlCommand command, string name, decimal? value)
    {
        var p = command.Parameters.Add(name, SqlDbType.Decimal);
        p.Precision = 5;
        p.Scale = 1;
        p.Value = value.HasValue ? Math.Round(value.Value, 1) : DBNull.Value;
    }
}
