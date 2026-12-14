namespace E.ABP.Modules.FileManagement.Application.Options;

public class LocalBlobOptions
{
    public string RootPath { get; set; } = Path.Combine(Path.GetTempPath(), "eabp-file-management");
}
