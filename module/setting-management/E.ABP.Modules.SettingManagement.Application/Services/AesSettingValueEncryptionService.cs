using System.Security.Cryptography;
using System.Text;
using E.ABP.Modules.SettingManagement.Application.Options;
using Microsoft.Extensions.Options;

namespace E.ABP.Modules.SettingManagement.Application.Services;

public class AesSettingValueEncryptionService : ISettingValueEncryptionService
{
    private readonly byte[] _key;

    public AesSettingValueEncryptionService(IOptions<SettingEncryptionOptions> options)
    {
        var secret = options.Value.Secret;
        if (string.IsNullOrWhiteSpace(secret))
        {
            throw new ArgumentException("SettingEncryption.Secret cannot be empty.");
        }

        _key = SHA256.HashData(Encoding.UTF8.GetBytes(secret));
    }

    public string Encrypt(string plainText)
    {
        using var aes = Aes.Create();
        aes.Key = _key;
        aes.GenerateIV();
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var encryptor = aes.CreateEncryptor(aes.Key, aes.IV);
        var plainBytes = Encoding.UTF8.GetBytes(plainText);
        var encryptedBytes = encryptor.TransformFinalBlock(plainBytes, 0, plainBytes.Length);

        var payload = new byte[aes.IV.Length + encryptedBytes.Length];
        Buffer.BlockCopy(aes.IV, 0, payload, 0, aes.IV.Length);
        Buffer.BlockCopy(encryptedBytes, 0, payload, aes.IV.Length, encryptedBytes.Length);
        return Convert.ToBase64String(payload);
    }

    public string Decrypt(string cipherText)
    {
        var payload = Convert.FromBase64String(cipherText);
        if (payload.Length <= 16)
        {
            throw new UserFriendlyException("Invalid encrypted setting payload.");
        }

        var iv = new byte[16];
        var encrypted = new byte[payload.Length - 16];
        Buffer.BlockCopy(payload, 0, iv, 0, iv.Length);
        Buffer.BlockCopy(payload, iv.Length, encrypted, 0, encrypted.Length);

        using var aes = Aes.Create();
        aes.Key = _key;
        aes.IV = iv;
        aes.Mode = CipherMode.CBC;
        aes.Padding = PaddingMode.PKCS7;

        using var decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
        var plainBytes = decryptor.TransformFinalBlock(encrypted, 0, encrypted.Length);
        return Encoding.UTF8.GetString(plainBytes);
    }
}
