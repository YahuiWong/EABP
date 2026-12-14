using System;
using System.Collections.Generic;
using System.Text.Json;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Guids;

namespace E.ABP.Modules.ChatManagement.SqlSugarCore.DataSeeds;

public class ChatDataSeed : IDataSeedContributor, ITransientDependency
{
    private readonly IGuidGenerator _guidGenerator;

    public ChatDataSeed(IGuidGenerator guidGenerator)
    {
        _guidGenerator = guidGenerator;
    }

    public async Task SeedAsync(DataSeedContext context)
    {
        // 默认数据种子
        await Task.CompletedTask;
    }
}
