using E.ABP.Framework.Core.Helper;

namespace E.ABP.Framework.Core.Test;

public class JsonHelperTest:EAbpTestBase
{
    public class JsonConvTestClass
    {
        public string Test { get; set; }
        public DateTime TestDateTime { get; set; }
    }
    [Fact]
    public void TestJsonTimeFormat()
    {
        var obj=new JsonConvTestClass();
        obj.TestDateTime = new DateTime(2000,1,1,1,1,1);
        obj.Test = "Test";
        var objStr= JsonHelper.ObjToStr(obj,"yyyy-MM-dd HH:mm:ss");
        Assert.Equal(@"{""Test"":""Test"",""TestDateTime"":""2000-01-01 01:01:01""}", objStr);
        var objStr2= JsonHelper.ObjToStr(obj,"yyyy-MM-ddTTHH:mm:ss");
        Assert.Equal(@"{""Test"":""Test"",""TestDateTime"":""2000-01-01TT01:01:01""}", objStr2);
    }
}