namespace E.ABP.Modules.CmsManagement.Domain.Shared.Cms;

public static class CmsDatasetSourceTypes
{
    public const string Page = "page";
    public const string BlogPost = "blog-post";
    public const string Category = "category";
    public const string Tag = "tag";
    public const string Media = "media";

    public static readonly string[] All = [Page, BlogPost, Category, Tag, Media];
}
