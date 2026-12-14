namespace E.ABP.Framework.BlobStoring;

public interface IBlobProviderResolver
{
    IBlobProvider Resolve(string providerName);
}
