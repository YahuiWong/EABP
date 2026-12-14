namespace E.ABP.Modules.CmsManagement.Domain.Shared.Cms;

public static class CmsTemplateTypes
{
    public const string Page = "page";
    public const string Layout = "layout";
    public const string Block = "block";
    public const string Partial = "partial";

    public static readonly string[] All = [Page, Layout, Block, Partial];
}
