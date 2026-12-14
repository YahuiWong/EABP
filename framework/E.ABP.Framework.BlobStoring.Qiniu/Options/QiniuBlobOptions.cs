namespace E.ABP.Framework.BlobStoring.Qiniu.Options;

public class QiniuBlobOptions
{
    public string ProviderName { get; set; } = "qiniu";

    public string AccessKey { get; set; } = string.Empty;

    public string SecretKey { get; set; } = string.Empty;

    public string Bucket { get; set; } = string.Empty;

    public string UploadEndpoint { get; set; } = "https://upload.qiniup.com";

    public string ManagementEndpoint { get; set; } = "https://rs.qiniuapi.com";

    public string ResourceDomain { get; set; } = string.Empty;

    public bool PrivateBucket { get; set; }

    public int TokenExpireSeconds { get; set; } = 3600;
}
