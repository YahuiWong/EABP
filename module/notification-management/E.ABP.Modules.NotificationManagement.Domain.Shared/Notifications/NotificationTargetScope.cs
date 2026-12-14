namespace E.ABP.Modules.NotificationManagement.Domain.Shared.Notifications;

public static class NotificationTargetScope
{
    public const string All = "All";
    public const string Tenant = "Tenant";
    public const string Users = "Users";
    public const string Roles = "Roles";

    public static readonly IReadOnlyList<string> AllValues = [All, Tenant, Users, Roles];
}
