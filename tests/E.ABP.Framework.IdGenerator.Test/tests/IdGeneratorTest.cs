using System.Collections.Concurrent;
using E.ABP.Framework.Core.Helper;
using E.ABP.Framework.Core.Test;
using Nito.AsyncEx;

namespace E.ABP.Framework.IdGenerator.Test;

public class IdGeneratorTest:EAbpTestBase
{
    
    [Fact]
    public void TestSimpleIdGeneratorCreate()
    {
        var distributedIdGenerator = GetRequiredService<IDistributedIdGenerator>();
        var id1 = distributedIdGenerator.Create();
        var id2 = distributedIdGenerator.Create();
        Assert.NotEqual(id1, id2);
       
    }
    
    [Fact]
    public void TestBatchIdGeneratorCreate()
    {
        var distributedIdGenerator = GetRequiredService<IDistributedIdGenerator>();
        ConcurrentDictionary<long, string> ids = new ConcurrentDictionary<long, string>();
        List<Task> tasks = new List<Task>();
        for (int i = 0; i < 100; i++)
        {
            tasks.Add(Task.Factory.StartNew(() =>
            {
                Parallel.For(0,100, 
                    i =>
                    {
                        if (!ids.TryAdd(distributedIdGenerator.Create(), string.Empty))
                        {
                            Assert.True(false);
                        }
                    }
       
                );
                
            }));
        }

        tasks.WhenAll();

    }
}