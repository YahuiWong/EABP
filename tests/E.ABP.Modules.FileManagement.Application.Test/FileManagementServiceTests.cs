using E.ABP.Modules.FileManagement.Application.Options;
using E.ABP.Modules.FileManagement.Application.Providers;
using E.ABP.Modules.FileManagement.Application.Services;
using E.ABP.Framework.BlobStoring;
using Microsoft.Extensions.Options;
using Shouldly;
using Volo.Abp;

namespace E.ABP.Modules.FileManagement.Application.Test;

public class FileManagementServiceTests
{
    [Fact]
    public async Task UploadAsync_Should_Store_Metadata_And_Content_InMemory()
    {
        var metadataStore = new InMemoryFileMetadataStore();
        var service = CreateService(metadataStore, CreateProviderSet());
        var content = new byte[] { 1, 2, 3, 4, 5 };

        var metadata = await service.UploadAsync(new E.ABP.Modules.FileManagement.Application.Contracts.Dtos.UploadFileInput
        {
            FileName = "demo.txt",
            ContentType = "text/plain",
            Content = content
        });

        metadata.ProviderName.ShouldBe("in-memory");
        metadata.Size.ShouldBe(content.LongLength);

        var storedMetadata = await metadataStore.GetAsync(metadata.Id);
        storedMetadata.ShouldNotBeNull();
        storedMetadata!.BlobName.ShouldNotBeNullOrWhiteSpace();

        var file = await service.GetAsync(metadata.Id);
        file.Metadata.FileName.ShouldBe("demo.txt");
        file.Content.ShouldBe(content);
    }

    [Fact]
    public async Task UploadAsync_Should_Support_Local_Provider()
    {
        var tempRoot = Path.Combine(Path.GetTempPath(), "eabp-file-module-test", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempRoot);

        try
        {
            var metadataStore = new InMemoryFileMetadataStore();
            var localProvider = new LocalBlobProvider(Microsoft.Extensions.Options.Options.Create(new LocalBlobOptions { RootPath = tempRoot }));
            var service = CreateService(metadataStore, CreateProviderSet(localProvider));

            var metadata = await service.UploadAsync(new E.ABP.Modules.FileManagement.Application.Contracts.Dtos.UploadFileInput
            {
                FileName = "avatar.png",
                ContentType = "image/png",
                Content = new byte[] { 9, 8, 7 },
                ProviderName = "local"
            });

            metadata.ProviderName.ShouldBe("local");
            var storedMetadata = await metadataStore.GetAsync(metadata.Id);
            storedMetadata.ShouldNotBeNull();
            var localPath = Path.Combine(tempRoot, storedMetadata!.BlobName);
            File.Exists(localPath).ShouldBeTrue();

            var file = await service.GetAsync(metadata.Id);
            file.Content.ShouldBe(new byte[] { 9, 8, 7 });
        }
        finally
        {
            if (Directory.Exists(tempRoot))
            {
                Directory.Delete(tempRoot, true);
            }
        }
    }

    [Fact]
    public async Task DeleteAsync_Should_Remove_Metadata_And_Content()
    {
        var metadataStore = new InMemoryFileMetadataStore();
        var service = CreateService(metadataStore, CreateProviderSet());

        var metadata = await service.UploadAsync(new E.ABP.Modules.FileManagement.Application.Contracts.Dtos.UploadFileInput
        {
            FileName = "delete.me",
            Content = new byte[] { 1 }
        });

        await service.DeleteAsync(metadata.Id);

        (await metadataStore.GetAsync(metadata.Id)).ShouldBeNull();
        await Should.ThrowAsync<UserFriendlyException>(() => service.GetAsync(metadata.Id));
    }

    [Fact]
    public async Task UploadAsync_Should_Throw_When_Provider_Unknown()
    {
        var service = CreateService(new InMemoryFileMetadataStore(), CreateProviderSet());

        await Should.ThrowAsync<UserFriendlyException>(() => service.UploadAsync(new E.ABP.Modules.FileManagement.Application.Contracts.Dtos.UploadFileInput
        {
            FileName = "x.txt",
            Content = new byte[] { 1 },
            ProviderName = "oss"
        }));
    }

    private static FileManagementService CreateService(InMemoryFileMetadataStore metadataStore, IEnumerable<IBlobProvider> providers)
    {
        return new FileManagementService(metadataStore, new BlobProviderResolver(providers));
    }

    private static IEnumerable<IBlobProvider> CreateProviderSet(LocalBlobProvider? localBlobProvider = null)
    {
        var providers = new List<IBlobProvider>
        {
            new InMemoryBlobProvider()
        };

        if (localBlobProvider is not null)
        {
            providers.Add(localBlobProvider);
        }

        return providers;
    }
}
