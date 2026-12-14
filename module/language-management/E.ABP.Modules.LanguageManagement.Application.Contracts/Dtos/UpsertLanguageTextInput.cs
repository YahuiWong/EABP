namespace E.ABP.Modules.LanguageManagement.Application.Contracts.Dtos;

public class UpsertLanguageTextInput
{
    public string Resource { get; set; } = "Default";

    public string Culture { get; set; } = "en";

    public string Key { get; set; } = string.Empty;

    public string Value { get; set; } = string.Empty;
}
