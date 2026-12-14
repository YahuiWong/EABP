using System.Text.Json;
using SqlSugar;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.GdprManagement.Domain.Services;

/// <summary>
/// Collects all personal data for a user across modules using entity-based queries.
/// Uses lightweight stub entities mapped to cross-module tables — no circular project references.
/// </summary>
public class PersonalDataExporter : ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public PersonalDataExporter(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// Collects all PII data for a user from all known tables.
    /// Returns a structured dictionary grouped by data source.
    /// </summary>
    public async Task<Dictionary<string, object>> ExportPersonalDataAsync(Guid userId)
    {
        var client = _dbContext.SqlSugarClient;
        var result = new Dictionary<string, object>(StringComparer.OrdinalIgnoreCase);

        // 1. sys_user — primary identity data (dynamic query to avoid cross-module stub dependencies)
        var users = await client.Queryable<dynamic>()
            .AS("sys_user")
            .Where("id = @userId", new { userId })
            .ToListAsync();
        result["userProfile"] = users;

        // 2. LoginLog — login activity PII (dynamic query)
        var logs = await client.Queryable<dynamic>()
            .AS("LoginLog")
            .Where("creatorid = @userId", new { userId })
            .OrderBy("creationtime DESC")
            .ToListAsync();
        result["loginHistory"] = logs;

        // 3. sys_audit_event — audit trail (dynamic query)
        var audits = await client.Queryable<dynamic>()
            .AS("sys_audit_event")
            .Where("userid = @userId", new { userId })
            .OrderBy("creationtime DESC")
            .ToListAsync();
        result["auditEvents"] = audits;

        // 4. chat_message — messages sent by the user (dynamic query)
        var messages = await client.Queryable<dynamic>()
            .AS("chat_message")
            .Where("senderid = @userId", new { userId })
            .OrderBy("creationtime DESC")
            .ToListAsync();
        result["chatMessages"] = messages;

        // 5. chat_conversation — conversations where user is a member (dynamic query)
        var userIdStr = userId.ToString();
        var convos = await client.Queryable<dynamic>()
            .AS("chat_conversation")
            .Where("members LIKE @memberPattern", new { memberPattern = $"%{userIdStr}%" })
            .ToListAsync();
        result["conversations"] = convos;

        // 6. gdpr_user_consent — consent records (dynamic query, same as cross-module tables)
        var consents = await client.Queryable<dynamic>()
            .AS("gdpr_user_consent")
            .Where("userid = @userId", new { userId })
            .ToListAsync();
        result["consents"] = consents;

        // 7. gdpr_personal_data_request — own data requests
        var requests = await client.Queryable<dynamic>()
            .AS("gdpr_personal_data_request")
            .Where("userid = @userId", new { userId })
            .ToListAsync();
        result["dataRequests"] = requests;

        return result;
    }

    /// <summary>
    /// Serializes the collected data to a JSON string for storage.
    /// </summary>
    public static string SerializeExport(Dictionary<string, object> data)
    {
        var options = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };

        return JsonSerializer.Serialize(data, options);
    }

    /// <summary>
    /// Deserializes a JSON export string back to a dictionary.
    /// </summary>
    public static Dictionary<string, object> DeserializeExport(string json)
    {
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true
        };

        return JsonSerializer.Deserialize<Dictionary<string, object>>(json, options)
               ?? throw new InvalidOperationException("Failed to deserialize GDPR export data");
    }
}
