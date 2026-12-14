using System.Data;
using Microsoft.Data.SqlClient;
using LSGEyeCamp.Models;

namespace LSGEyeCamp.Services;

public interface IEyeCampRepository
{
    Task<long> InsertAsync(EyeCampCreateRequest request);
    Task<List<EyeCampEntry>> GetRecentEntriesAsync(int count = 15);
    Task<List<TodayScreeningRow>> GetTodayEntriesAsync();
    Task<List<EyeCampEntry>> GetTodayFullEntriesAsync();
    Task<(int TotalToday, int FirstTimeCount, int GlassesCount, int CataractsCount, int GlaucomaHigh, int GlaucomaLow, int GlaucomaNormal)> GetTodayStatsAsync();
}

public class EyeCampRepository : IEyeCampRepository
{
    private readonly string _connectionString;
    private readonly ILogger<EyeCampRepository> _logger;

    public EyeCampRepository(IConfiguration configuration, ILogger<EyeCampRepository> logger)
    {
        _connectionString = configuration.GetConnectionString("LSGUnified")
            ?? throw new InvalidOperationException("Connection string 'LSGUnified' is not configured.");
        _logger = logger;
    }

    public async Task<long> InsertAsync(EyeCampCreateRequest request)
    {
        const string sql = @"
            INSERT INTO [LSGUnified].[dbo].[EyeCamp]
            (
                [ITSNo],
                [Gender],
                [Age],
                [CurrentlyWearingGlasses],
                [CataractsDetected],
                [FirstTimeDetection],
                [DistanceVisionLeft],
                [DistanceVisionRight],
                [NearVisionLeft],
                [NearVisionRight],
                [ColorBlindnessLeft],
                [ColorBlindnessRight],
                [RightEyeSph],
                [RightEyeCyl],
                [RightEyeAxis],
                [RightEyeAdd],
                [RightEyeVa],
                [LeftEyeSph],
                [LeftEyeCyl],
                [LeftEyeAxis],
                [LeftEyeAdd],
                [LeftEyeVa],
                [LeftEyeIop],
                [RightEyeIop],
                [LeftEyeGlaucomaStatus],
                [RightEyeGlaucomaStatus],
                [Remarks],
                [CreatedDate],
                [CreatedBy],
                [IsActive]
            )
            OUTPUT INSERTED.Id
            VALUES
            (
                @ITSNo,
                @Gender,
                @Age,
                @CurrentlyWearingGlasses,
                @CataractsDetected,
                @FirstTimeDetection,
                @DistanceVisionLeft,
                @DistanceVisionRight,
                @NearVisionLeft,
                @NearVisionRight,
                @ColorBlindnessLeft,
                @ColorBlindnessRight,
                @RightEyeSph,
                @RightEyeCyl,
                @RightEyeAxis,
                @RightEyeAdd,
                @RightEyeVa,
                @LeftEyeSph,
                @LeftEyeCyl,
                @LeftEyeAxis,
                @LeftEyeAdd,
                @LeftEyeVa,
                @LeftEyeIop,
                @RightEyeIop,
                @LeftEyeGlaucomaStatus,
                @RightEyeGlaucomaStatus,
                @Remarks,
                @CreatedDate,
                @CreatedBy,
                @IsActive
            );";

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@ITSNo", SqlDbType.NVarChar, 50).Value = request.ITSNo.Trim();
        command.Parameters.Add("@Gender", SqlDbType.VarChar, 10).Value = request.Gender.Trim();
        command.Parameters.Add("@Age", SqlDbType.Int).Value = request.Age ?? 0;
        command.Parameters.Add("@CurrentlyWearingGlasses", SqlDbType.Bit).Value = request.CurrentlyWearingGlasses;
        command.Parameters.Add("@CataractsDetected", SqlDbType.Int).Value = request.CataractsDetected ? 1 : 0;
        command.Parameters.Add("@FirstTimeDetection", SqlDbType.Bit).Value = request.FirstTimeDetection;

        command.Parameters.Add("@DistanceVisionLeft", SqlDbType.NVarChar, 50).Value = 
            string.IsNullOrWhiteSpace(request.DistanceVisionLeft) ? DBNull.Value : request.DistanceVisionLeft.Trim();
        command.Parameters.Add("@DistanceVisionRight", SqlDbType.NVarChar, 50).Value = 
            string.IsNullOrWhiteSpace(request.DistanceVisionRight) ? DBNull.Value : request.DistanceVisionRight.Trim();

        command.Parameters.Add("@NearVisionLeft", SqlDbType.NVarChar, 50).Value = 
            string.IsNullOrWhiteSpace(request.NearVisionLeft) ? DBNull.Value : request.NearVisionLeft.Trim();
        command.Parameters.Add("@NearVisionRight", SqlDbType.NVarChar, 50).Value = 
            string.IsNullOrWhiteSpace(request.NearVisionRight) ? DBNull.Value : request.NearVisionRight.Trim();

        command.Parameters.Add("@ColorBlindnessLeft", SqlDbType.NVarChar, 50).Value = 
            string.IsNullOrWhiteSpace(request.ColorBlindnessLeft) ? DBNull.Value : request.ColorBlindnessLeft.Trim();
        command.Parameters.Add("@ColorBlindnessRight", SqlDbType.NVarChar, 50).Value = 
            string.IsNullOrWhiteSpace(request.ColorBlindnessRight) ? DBNull.Value : request.ColorBlindnessRight.Trim();

        command.Parameters.Add("@RightEyeSph", SqlDbType.NVarChar, 50).Value = 
            string.IsNullOrWhiteSpace(request.RightEyeSph) ? DBNull.Value : request.RightEyeSph.Trim();
        command.Parameters.Add("@RightEyeCyl", SqlDbType.NVarChar, 50).Value = 
            string.IsNullOrWhiteSpace(request.RightEyeCyl) ? DBNull.Value : request.RightEyeCyl.Trim();
        command.Parameters.Add("@RightEyeAxis", SqlDbType.NVarChar, 50).Value = 
            string.IsNullOrWhiteSpace(request.RightEyeAxis) ? DBNull.Value : request.RightEyeAxis.Trim();
        command.Parameters.Add("@RightEyeAdd", SqlDbType.NVarChar, 50).Value = 
            string.IsNullOrWhiteSpace(request.RightEyeAdd) ? DBNull.Value : request.RightEyeAdd.Trim();
        command.Parameters.Add("@RightEyeVa", SqlDbType.NVarChar, 50).Value = 
            string.IsNullOrWhiteSpace(request.RightEyeVa) ? DBNull.Value : request.RightEyeVa.Trim();

        command.Parameters.Add("@LeftEyeSph", SqlDbType.NVarChar, 50).Value = 
            string.IsNullOrWhiteSpace(request.LeftEyeSph) ? DBNull.Value : request.LeftEyeSph.Trim();
        command.Parameters.Add("@LeftEyeCyl", SqlDbType.NVarChar, 50).Value = 
            string.IsNullOrWhiteSpace(request.LeftEyeCyl) ? DBNull.Value : request.LeftEyeCyl.Trim();
        command.Parameters.Add("@LeftEyeAxis", SqlDbType.NVarChar, 50).Value = 
            string.IsNullOrWhiteSpace(request.LeftEyeAxis) ? DBNull.Value : request.LeftEyeAxis.Trim();
        command.Parameters.Add("@LeftEyeAdd", SqlDbType.NVarChar, 50).Value = 
            string.IsNullOrWhiteSpace(request.LeftEyeAdd) ? DBNull.Value : request.LeftEyeAdd.Trim();
        command.Parameters.Add("@LeftEyeVa", SqlDbType.NVarChar, 50).Value = 
            string.IsNullOrWhiteSpace(request.LeftEyeVa) ? DBNull.Value : request.LeftEyeVa.Trim();
        
        // Glaucoma screening: IOP values and server-computed status
        var leftStatus = GlaucomaClassifier.GetStatus(request.LeftEyeIop);
        var rightStatus = GlaucomaClassifier.GetStatus(request.RightEyeIop);

        var pLeftIop = command.Parameters.Add("@LeftEyeIop", SqlDbType.Decimal);
        pLeftIop.Precision = 5; pLeftIop.Scale = 1;
        pLeftIop.Value = request.LeftEyeIop.HasValue ? Math.Round(request.LeftEyeIop.Value, 1) : DBNull.Value;
        var pRightIop = command.Parameters.Add("@RightEyeIop", SqlDbType.Decimal);
        pRightIop.Precision = 5; pRightIop.Scale = 1;
        pRightIop.Value = request.RightEyeIop.HasValue ? Math.Round(request.RightEyeIop.Value, 1) : DBNull.Value;
        command.Parameters.Add("@LeftEyeGlaucomaStatus", SqlDbType.NVarChar, 50).Value = (object?)leftStatus ?? DBNull.Value;
        command.Parameters.Add("@RightEyeGlaucomaStatus", SqlDbType.NVarChar, 50).Value = (object?)rightStatus ?? DBNull.Value;

        // If not first time or remarks is empty, set DBNull
        if (request.FirstTimeDetection && !string.IsNullOrWhiteSpace(request.Remarks))
        {
            command.Parameters.Add("@Remarks", SqlDbType.NVarChar, 1000).Value = request.Remarks.Trim();
        }
        else if (!string.IsNullOrWhiteSpace(request.Remarks))
        {
            command.Parameters.Add("@Remarks", SqlDbType.NVarChar, 1000).Value = request.Remarks.Trim();
        }
        else
        {
            command.Parameters.Add("@Remarks", SqlDbType.NVarChar, 1000).Value = DBNull.Value;
        }

        command.Parameters.Add("@CreatedDate", SqlDbType.DateTime2).Value = DateTime.Now;
        command.Parameters.Add("@CreatedBy", SqlDbType.BigInt).Value = DBNull.Value;
        command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = true;

        var insertedIdObj = await command.ExecuteScalarAsync();
        long insertedId = Convert.ToInt64(insertedIdObj);

        _logger.LogInformation("EyeCamp entry saved successfully. New Id: {Id}, ITSNo: {ITSNo}", insertedId, request.ITSNo);
        return insertedId;
    }

    public Task<List<EyeCampEntry>> GetRecentEntriesAsync(int count = 15) => QueryEntriesAsync(count, todayOnly: false);

    public Task<List<EyeCampEntry>> GetTodayFullEntriesAsync() => QueryEntriesAsync(int.MaxValue, todayOnly: true);

    private async Task<List<EyeCampEntry>> QueryEntriesAsync(int count, bool todayOnly)
    {
        const string sql = @"
            SELECT TOP (@Count)
                [Id],
                [ITSNo],
                [Gender],
                [Age],
                [CurrentlyWearingGlasses],
                [CataractsDetected],
                [FirstTimeDetection],
                [DistanceVisionLeft],
                [DistanceVisionRight],
                [NearVisionLeft],
                [NearVisionRight],
                [ColorBlindnessLeft],
                [ColorBlindnessRight],
                [RightEyeSph],
                [RightEyeCyl],
                [RightEyeAxis],
                [RightEyeAdd],
                [RightEyeVa],
                [LeftEyeSph],
                [LeftEyeCyl],
                [LeftEyeAxis],
                [LeftEyeAdd],
                [LeftEyeVa],
                [LeftEyeIop],
                [RightEyeIop],
                [LeftEyeGlaucomaStatus],
                [RightEyeGlaucomaStatus],
                [Remarks],
                [CreatedDate],
                [CreatedBy],
                [UpdatedDate],
                [UpdatedBy],
                [IsActive]
            FROM [LSGUnified].[dbo].[EyeCamp]
            WHERE (@TodayOnly = 0 OR CAST([CreatedDate] AS DATE) = CAST(GETDATE() AS DATE))
            ORDER BY [Id] DESC;";

        var list = new List<EyeCampEntry>();
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Count", SqlDbType.Int).Value = count;
        command.Parameters.Add("@TodayOnly", SqlDbType.Bit).Value = todayOnly;

        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new EyeCampEntry
            {
                Id = reader.GetInt64(reader.GetOrdinal("Id")),
                ITSNo = reader.GetString(reader.GetOrdinal("ITSNo")),
                Gender = reader.GetString(reader.GetOrdinal("Gender")),
                Age = reader.GetInt32(reader.GetOrdinal("Age")),
                CurrentlyWearingGlasses = reader.GetBoolean(reader.GetOrdinal("CurrentlyWearingGlasses")),
                CataractsDetected = !reader.IsDBNull(reader.GetOrdinal("CataractsDetected")) && Convert.ToBoolean(reader["CataractsDetected"]),
                FirstTimeDetection = reader.GetBoolean(reader.GetOrdinal("FirstTimeDetection")),
                DistanceVisionLeft = reader.IsDBNull(reader.GetOrdinal("DistanceVisionLeft")) ? null : reader.GetString(reader.GetOrdinal("DistanceVisionLeft")),
                DistanceVisionRight = reader.IsDBNull(reader.GetOrdinal("DistanceVisionRight")) ? null : reader.GetString(reader.GetOrdinal("DistanceVisionRight")),
                NearVisionLeft = reader.IsDBNull(reader.GetOrdinal("NearVisionLeft")) ? null : reader.GetString(reader.GetOrdinal("NearVisionLeft")),
                NearVisionRight = reader.IsDBNull(reader.GetOrdinal("NearVisionRight")) ? null : reader.GetString(reader.GetOrdinal("NearVisionRight")),
                ColorBlindnessLeft = reader.IsDBNull(reader.GetOrdinal("ColorBlindnessLeft")) ? null : reader.GetString(reader.GetOrdinal("ColorBlindnessLeft")),
                ColorBlindnessRight = reader.IsDBNull(reader.GetOrdinal("ColorBlindnessRight")) ? null : reader.GetString(reader.GetOrdinal("ColorBlindnessRight")),
                RightEyeSph = reader.IsDBNull(reader.GetOrdinal("RightEyeSph")) ? null : reader.GetString(reader.GetOrdinal("RightEyeSph")),
                RightEyeCyl = reader.IsDBNull(reader.GetOrdinal("RightEyeCyl")) ? null : reader.GetString(reader.GetOrdinal("RightEyeCyl")),
                RightEyeAxis = reader.IsDBNull(reader.GetOrdinal("RightEyeAxis")) ? null : reader.GetString(reader.GetOrdinal("RightEyeAxis")),
                RightEyeAdd = reader.IsDBNull(reader.GetOrdinal("RightEyeAdd")) ? null : reader.GetString(reader.GetOrdinal("RightEyeAdd")),
                RightEyeVa = reader.IsDBNull(reader.GetOrdinal("RightEyeVa")) ? null : reader.GetString(reader.GetOrdinal("RightEyeVa")),
                LeftEyeSph = reader.IsDBNull(reader.GetOrdinal("LeftEyeSph")) ? null : reader.GetString(reader.GetOrdinal("LeftEyeSph")),
                LeftEyeCyl = reader.IsDBNull(reader.GetOrdinal("LeftEyeCyl")) ? null : reader.GetString(reader.GetOrdinal("LeftEyeCyl")),
                LeftEyeAxis = reader.IsDBNull(reader.GetOrdinal("LeftEyeAxis")) ? null : reader.GetString(reader.GetOrdinal("LeftEyeAxis")),
                LeftEyeAdd = reader.IsDBNull(reader.GetOrdinal("LeftEyeAdd")) ? null : reader.GetString(reader.GetOrdinal("LeftEyeAdd")),
                LeftEyeVa = reader.IsDBNull(reader.GetOrdinal("LeftEyeVa")) ? null : reader.GetString(reader.GetOrdinal("LeftEyeVa")),
                LeftEyeIop = reader.IsDBNull(reader.GetOrdinal("LeftEyeIop")) ? null : reader.GetDecimal(reader.GetOrdinal("LeftEyeIop")),
                RightEyeIop = reader.IsDBNull(reader.GetOrdinal("RightEyeIop")) ? null : reader.GetDecimal(reader.GetOrdinal("RightEyeIop")),
                LeftEyeGlaucomaStatus = reader.IsDBNull(reader.GetOrdinal("LeftEyeGlaucomaStatus")) ? null : reader.GetString(reader.GetOrdinal("LeftEyeGlaucomaStatus")),
                RightEyeGlaucomaStatus = reader.IsDBNull(reader.GetOrdinal("RightEyeGlaucomaStatus")) ? null : reader.GetString(reader.GetOrdinal("RightEyeGlaucomaStatus")),
                Remarks = reader.IsDBNull(reader.GetOrdinal("Remarks")) ? null : reader.GetString(reader.GetOrdinal("Remarks")),
                CreatedDate = reader.GetDateTime(reader.GetOrdinal("CreatedDate")),
                CreatedBy = reader.IsDBNull(reader.GetOrdinal("CreatedBy")) ? null : reader.GetInt64(reader.GetOrdinal("CreatedBy")),
                UpdatedDate = reader.IsDBNull(reader.GetOrdinal("UpdatedDate")) ? null : reader.GetDateTime(reader.GetOrdinal("UpdatedDate")),
                UpdatedBy = reader.IsDBNull(reader.GetOrdinal("UpdatedBy")) ? null : reader.GetInt64(reader.GetOrdinal("UpdatedBy")),
                IsActive = reader.GetBoolean(reader.GetOrdinal("IsActive"))
            });
        }

        return list;
    }

    public async Task<List<TodayScreeningRow>> GetTodayEntriesAsync()
    {
        const string sql = @"
            SELECT [Id], [ITSNo], [Gender], [Age], [RightEyeIop], [LeftEyeIop],
                   [RightEyeGlaucomaStatus], [LeftEyeGlaucomaStatus], [CreatedDate]
            FROM [LSGUnified].[dbo].[EyeCamp]
            WHERE CAST([CreatedDate] AS DATE) = CAST(GETDATE() AS DATE)
            ORDER BY [Id] DESC;";

        var list = new List<TodayScreeningRow>();
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            list.Add(new TodayScreeningRow
            {
                Id = reader.GetInt64(0),
                ITSNo = reader.GetString(1),
                Gender = reader.GetString(2),
                Age = reader.GetInt32(3),
                RightEyeIop = reader.IsDBNull(4) ? null : reader.GetDecimal(4),
                LeftEyeIop = reader.IsDBNull(5) ? null : reader.GetDecimal(5),
                RightEyeGlaucomaStatus = reader.IsDBNull(6) ? null : reader.GetString(6),
                LeftEyeGlaucomaStatus = reader.IsDBNull(7) ? null : reader.GetString(7),
                CreatedDate = reader.GetDateTime(8)
            });
        }
        return list;
    }

    public async Task<(int TotalToday, int FirstTimeCount, int GlassesCount, int CataractsCount, int GlaucomaHigh, int GlaucomaLow, int GlaucomaNormal)> GetTodayStatsAsync()
    {
        const string sql = @"
            SELECT 
                COUNT(*) AS TotalCount,
                SUM(CASE WHEN [FirstTimeDetection] = 1 THEN 1 ELSE 0 END) AS FirstTimeCount,
                SUM(CASE WHEN [CurrentlyWearingGlasses] = 1 THEN 1 ELSE 0 END) AS GlassesCount,
                SUM(CASE WHEN [CataractsDetected] = 1 THEN 1 ELSE 0 END) AS CataractsCount,
                SUM(CASE WHEN [LeftEyeGlaucomaStatus] = 'High Risk of Glaucoma' OR [RightEyeGlaucomaStatus] = 'High Risk of Glaucoma' THEN 1 ELSE 0 END) AS GlaucomaHigh,
                SUM(CASE WHEN ISNULL([LeftEyeGlaucomaStatus], '') <> 'High Risk of Glaucoma' AND ISNULL([RightEyeGlaucomaStatus], '') <> 'High Risk of Glaucoma'
                          AND ([LeftEyeGlaucomaStatus] = 'Low' OR [RightEyeGlaucomaStatus] = 'Low') THEN 1 ELSE 0 END) AS GlaucomaLow,
                SUM(CASE WHEN ISNULL([LeftEyeGlaucomaStatus], '') NOT IN ('High Risk of Glaucoma', 'Low') AND ISNULL([RightEyeGlaucomaStatus], '') NOT IN ('High Risk of Glaucoma', 'Low')
                          AND ([LeftEyeGlaucomaStatus] = 'Normal' OR [RightEyeGlaucomaStatus] = 'Normal') THEN 1 ELSE 0 END) AS GlaucomaNormal
            FROM [LSGUnified].[dbo].[EyeCamp]
            WHERE CAST([CreatedDate] AS DATE) = CAST(GETDATE() AS DATE);";

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync();

        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        if (await reader.ReadAsync())
        {
            int total = reader.IsDBNull(0) ? 0 : reader.GetInt32(0);
            int firstTime = reader.IsDBNull(1) ? 0 : reader.GetInt32(1);
            int glasses = reader.IsDBNull(2) ? 0 : reader.GetInt32(2);
            int cataracts = reader.IsDBNull(3) ? 0 : reader.GetInt32(3);
            int high = reader.IsDBNull(4) ? 0 : reader.GetInt32(4);
            int low = reader.IsDBNull(5) ? 0 : reader.GetInt32(5);
            int normal = reader.IsDBNull(6) ? 0 : reader.GetInt32(6);
            return (total, firstTime, glasses, cataracts, high, low, normal);
        }

        return (0, 0, 0, 0, 0, 0, 0);
    }
}
