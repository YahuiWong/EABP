namespace E.ABP.Framework.Email.Caches;

public class EmailVerificationCodeCacheItem
{
    public EmailVerificationCodeCacheItem(string code)
    {
        Code = code;
        CreationTime = DateTime.UtcNow;
    }

    public string Code { get; set; }

    public DateTime CreationTime { get; set; }
}

public class EmailVerificationCodeCacheKey
{
    public EmailVerificationCodeCacheKey(string purpose, string email)
    {
        Purpose = purpose;
        Email = email;
    }

    public string Purpose { get; set; }

    public string Email { get; set; }

    public override string ToString()
    {
        return $"Email:{Purpose}:{Email}";
    }
}
