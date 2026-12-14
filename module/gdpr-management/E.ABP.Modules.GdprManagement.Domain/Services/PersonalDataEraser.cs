using E.ABP.Framework.SqlSugarCore.Abstractions;
using Volo.Abp.DependencyInjection;

namespace E.ABP.Modules.GdprManagement.Domain.Services;

/// <summary>
/// Anonymizes personal data across modules for Art.17 Right to Erasure.
/// Uses entity-based operations with lightweight stub entities — no raw SQL scripts.
/// </summary>
public class PersonalDataEraser : ITransientDependency
{
    private readonly ISqlSugarDbContext _dbContext;

    public PersonalDataEraser(ISqlSugarDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    /// <summary>
    /// Anonymizes all PII for a given user across all known tables.
    /// Performs soft anonymization (nullifying PII fields, removing from JSON arrays) rather than hard deletes.
    /// </summary>
    public async Task ErasePersonalDataAsync(Guid userId)
    {
        var client = _dbContext.SqlSugarClient;

        // 1. sys_user — anonymize identity fields (raw SQL to avoid cross-module stub dependency)
        await client.Ado.ExecuteCommandAsync(
            $"UPDATE sys_user SET Email=NULL,Phone=NULL,Address=NULL,Nick=NULL,Introduction=NULL,Remark=NULL,Icon=NULL,Gender=NULL,Age=NULL WHERE UserId='{userId:N}'");

        // Replace name with anonymized identifier
        var anonName = $"Deleted User {Guid.NewGuid():N}";
        await client.Ado.ExecuteCommandAsync(
            $"UPDATE sys_user SET Name='{anonName.Replace("'", "''")}' WHERE UserId='{userId:N}'");

        // 2. LoginLog — nullify PII fields (raw SQL)
        await client.Ado.ExecuteCommandAsync(
            $"UPDATE LoginLog SET LoginIp=NULL,LoginLocation=NULL,Browser=NULL,Os=NULL WHERE UserId='{userId:N}'");

        // 3. sys_audit_event — nullify PII-containing fields (raw SQL)
        await client.Ado.ExecuteCommandAsync(
            $"UPDATE sys_audit_event SET Payload=NULL,Result=NULL,ClientIp=NULL,ClientLocation=NULL WHERE UserId='{userId:N}'");

        // 4. chat_message — null attachment URLs (raw SQL)
        await client.Ado.ExecuteCommandAsync(
            $"UPDATE chat_message SET AttachmentUrl=NULL WHERE SenderId='{userId:N}' AND AttachmentUrl IS NOT NULL");

        // 5. chat_conversation — remove user from Members JSON arrays (dynamic query + raw update)
        var userIdStr = userId.ToString("N");
        var conversations = await client.Queryable<dynamic>()
            .AS("chat_conversation")
            .Where("Members LIKE @0", $"%{userIdStr}%")
            .ToListAsync();

        foreach (var convo in conversations)
        {
            var membersJson = convo.Members;
            if (!string.IsNullOrEmpty(membersJson))
            {
                var userIdGuid = $"\"{userId}\"";
                var newMembers = membersJson.Replace(userIdGuid, "").Replace(",,", ",").Trim(',');
                newMembers = System.Text.RegularExpressions.Regex.Replace(newMembers, "^,|,$", "");
                if (newMembers.StartsWith("[") && newMembers.EndsWith("]"))
                {
                    var escapedMembers = newMembers.Replace("'", "''");
                    await client.Ado.ExecuteCommandAsync(
                        $"UPDATE chat_conversation SET Members='{escapedMembers}' WHERE Id='{convo.Id}'");
                }
            }
        }

        // 6. gdpr_user_consent — delete consent records (raw SQL)
        await client.Ado.ExecuteCommandAsync(
            $"DELETE FROM gdpr_user_consent WHERE UserId='{userId:N}'");

        // 7. gdpr_personal_data_request — mark erasure requests as completed (raw SQL)
        await client.Ado.ExecuteCommandAsync(
            $"UPDATE gdpr_personal_data_request SET Status=3, CompletedTime='{DateTime.UtcNow:yyyy-MM-dd HH:mm:ss}' WHERE UserId='{userId:N}' AND RequestType=1");
    }
}
