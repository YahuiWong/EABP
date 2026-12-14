// MIT 许可证
//
// 版权 © 2020-present 百小僧, 百签科技（广东）有限公司 和所有贡献者
//
// 特此免费授予任何获得本软件副本和相关文档文件（下称“软件”）的人不受限制地处置该软件的权利，
// 包括不受限制地使用、复制、修改、合并、发布、分发、转授许可和/或出售该软件副本，
// 以及再授权被配发了本软件的人如上的权利，须在下列条件下：
//
// 上述版权声明和本许可声明应包含在该软件的所有副本或实质成分中。
//
// 本软件是“如此”提供的，没有任何形式的明示或暗示的保证，包括但不限于对适销性、特定用途的适用性和不侵权的保证。
// 在任何情况下，作者或版权持有人都不对任何索赔、损害或其他责任负责，无论这些追责来自合同、侵权或其它行为中，
// 还是产生于、源于或有关于本软件以及本软件的使用或其它处置。

using System.ComponentModel;
using System.Text.Json.Serialization;
using Newtonsoft.Json;

namespace E.ABP.Framework.AspNetCore.UnifyResult;

// /// <summary>
// /// RESTful 风格结果集 暂时没有使用这个类
// /// </summary>
// /// <typeparam name="T"></typeparam>
// public class RESTfulResult<T>
// {
//     /// <summary>
//     /// 状态码
//     /// </summary>
//     public int? StatusCode { get; set; }
//
//     /// <summary>
//     /// 数据
//     /// </summary>
//     public T Data { get; set; }
//
//     /// <summary>
//     /// 执行成功
//     /// </summary>
//     public bool Succeeded { get; set; }
//
//     /// <summary>
//     /// 错误信息
//     /// </summary>
//     public object Errors { get; set; }
//
//     /// <summary>
//     /// 附加数据
//     /// </summary>
//     public object Extras { get; set; }
//
//     /// <summary>
//     /// 时间戳
//     /// </summary>
//     public long Timestamp { get; set; }
// }

public class RESTfulResult<T>
{
    /// <summary>
    /// 是否成功
    /// </summary>
    [JsonProperty("success")]
    [JsonPropertyName("success")]
    public bool Success { get; set; }
    /// <summary>
    /// 执行返回的Code
    /// </summary>
    [JsonProperty("code")]
    [JsonPropertyName("code")]
    public int Code { get; set; }
    /// <summary>
    /// 消息说明内容
    /// </summary>
    [JsonProperty("msg")]
    [JsonPropertyName("msg")]
    public string? Message { get; set; }
    /// <summary>
    /// 返回的数据
    /// </summary>
    [JsonProperty("data")]
    [JsonPropertyName("data")]
    public T? Data { get; set; }
    [JsonProperty("t")]
    [JsonPropertyName("t")]

    public long Timestamp { get; set; }
}
public enum EnumCode
{
    /// <summary>
    /// 成功
    /// </summary>
    [Description("success")] Success = 0,
    
    /// <summary>
    /// Unauthorized
    /// </summary>
    [Description("Unauthorized")] Unauthorized = 10401,
    /// <summary>
    /// Forbidden
    /// </summary>
    [Description("Forbidden")] Forbidden = 10403,

    /// <summary>
    /// 系统异常
    /// </summary>
    [Description("system invalid")] SystemError = 1,

    /// <summary>
    /// 系统异常，需要重试
    /// </summary>
    [Description("some invalid, need resubmit")]
    SystemError_Resubmit = 10,
    
    /// <summary>
    /// 参数错误
    /// </summary>
    [Description("参数错误")]
    Invalid_Params = 20000,
    /// <summary>
    /// 参数缺失
    /// </summary>
    [Description("参数缺失")]
    Invalid_Params_Miss = 20001,

    /// <summary>
    /// 页码超出可用
    /// 取值范围: 大于 0
    /// </summary>
    [Description("page size out of limit")]
    Invalid_PageOutOfRange = 20002,
    /// <summary>
    /// 每页数量超出可用
    /// 取值范围: 大于 0 且小于 1000
    /// </summary>
    [Description("rows size out of limit")]
    Invalid_RowsOutOfRange = 20003,
    /// <summary>
    /// 时间格式不正确
    /// </summary>
    [Description("invalid time pattern 'yyyy-MM-dd HH:mm:ss'")]
    Invalid_TimePattern = 20004,
    /// <summary>
    /// 时间区间无重合
    /// </summary>
    [Description("invalid multi-time zones")]
    Invalid_TimeZones = 20005,

    /// <summary>
    /// 参数超出范围
    /// </summary>
    [Description("参数超过限制")]
    Invalid_Params_OutOfRange = 20006,

    /// <summary>
    /// 未找到微信用户
    /// </summary>
    [Description("请重新进行授权")]
    Invalid_User_NoAuth = 30005,

    /// <summary>
    /// 业务执行异常
    /// </summary>
    [Description("业务执行异常")]
    Invalid_Business_Error = 40002,
}
