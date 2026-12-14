namespace E.ABP.Modules.SettingManagement.Application.Services;

public interface ISettingValueEncryptionService
{
    string Encrypt(string plainText);

    string Decrypt(string cipherText);
}
