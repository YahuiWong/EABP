using E.ABP.Framework.Core.Helper;
using E.ABP.Framework.Core.Test;
using Volo.Abp.ObjectMapping;

namespace E.ABP.Framework.Mapster.Test;

public class MapsterTest:EAbpTestBase
{
    public class MapperTestClass
    {
        public string Test { get; set; }
        public DateTime TestDateTime { get; set; }
    }
    [Fact]
    public void TestSimpleMap()
    {
        var autoObjectMappingProvider = GetRequiredService<IAutoObjectMappingProvider>();
        var obj = new MapperTestClass()
            ;
        obj.TestDateTime = DateTime.Now;
        obj.Test = "test";
        var obj2=new MapperTestClass();
        obj2= autoObjectMappingProvider.Map(obj,obj2);
        Assert.Equal(obj.TestDateTime, obj2.TestDateTime);
        Assert.Equal(obj.Test, obj2.Test);
    }
}