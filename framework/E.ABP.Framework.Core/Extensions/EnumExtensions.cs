using System.ComponentModel;

namespace E.ABP.Framework.Core.Extensions;

public static class EnumExtensions
{
    public static string ToDescription(this Enum @this)
    {
        if (@this == null)
            return @this.ToString();
        var type = @this.GetType();
        var f = type.GetField(@this.ToString());
        if (f == null)
            return @this.ToString();
        var da = (DescriptionAttribute)Attribute.GetCustomAttribute(f, typeof(DescriptionAttribute));
        return da?.Description ?? @this.ToString();
    }
}