
using E.ABP.Framework.Core.Test;
using FreeRedis;


namespace E.ABP.Framework.Cacheings.FreeRedis.Test;

public class RedisTest:EAbpTestBase
{
    public class RedisTestClass
    {
        public string Test { get; set; }
        public DateTime TestDateTime { get; set; }
    }
    [Fact]
    public void TestSimpleSetGet()
    {
        var key="test";
        var redisClient = GetRequiredService<IRedisClient>();
        var obj = new RedisTestClass
        {
            TestDateTime = DateTime.Now,
            Test = "test"
        };
        redisClient.Set(key, obj);
        var obj2= redisClient.Get<RedisTestClass>(key);
        Assert.Equal(obj.TestDateTime, obj2.TestDateTime);
        Assert.Equal(obj.Test, obj2.Test);
    }
}