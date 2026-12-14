namespace E.ABP.Modules.GdprManagement.Application.Contracts.Dtos;

public class RecordConsentInput
{
    public ConsentPurpose Purpose { get; set; }
    public int ConsentVersion { get; set; }
    public string? IpAddress { get; set; }
}
