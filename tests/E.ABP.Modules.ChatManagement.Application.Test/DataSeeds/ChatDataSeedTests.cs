using Microsoft.Extensions.Options;
using E.ABP.Modules.ChatManagement.SqlSugarCore.DataSeeds;
using Volo.Abp.Data;
using Volo.Abp.Guids;

namespace E.ABP.Modules.ChatManagement.Application.Test.DataSeeds;

/// <summary>
/// ChatDataSeed 单元测试
/// 测试数据种子逻辑
/// </summary>
public class ChatDataSeedTests
{
    private readonly ChatDataSeed _seed;

    public ChatDataSeedTests()
    {
        var options = Options.Create(new AbpSequentialGuidGeneratorOptions());
        var guidGenerator = new SequentialGuidGenerator(options);
        _seed = new ChatDataSeed(guidGenerator);
    }

    [Fact]
    public async Task SeedAsync_Should_Complete_Successfully()
    {
        // Arrange
        var context = new DataSeedContext();

        // Act
        await _seed.SeedAsync(context);

        // Assert
        // Should complete without exceptions
    }
}
