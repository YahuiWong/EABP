using AlibabaCloud.SDK.Dysmsapi20170525;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Volo.Abp;
using Volo.Abp.Domain.Services;
using E.ABP.Framework.Rbac.Domain.Shared.Options;

namespace E.ABP.Framework.Rbac.Domain.Managers
{
    public class AliyunManger : DomainService, IAliyunManger
    {
        private ILogger<AliyunManger> _logger;
        private readonly IHostEnvironment _hostEnvironment;
        private AliyunOptions Options { get; set; }
        public AliyunManger(ILogger<AliyunManger> logger, IOptions<AliyunOptions> options, IHostEnvironment hostEnvironment)
        {
            Options = options.Value;
            _logger = logger;
            _hostEnvironment = hostEnvironment;
        }

        private Client CreateClient()
        {
            AlibabaCloud.OpenApiClient.Models.Config config = new AlibabaCloud.OpenApiClient.Models.Config
            {
                // 必填，您的 AccessKey ID
                AccessKeyId = Options.AccessKeyId,
                // 必填，您的 AccessKey Secret
                AccessKeySecret = Options.AccessKeySecret,
            };
            // 访问的域名
            config.Endpoint = "dysmsapi.aliyuncs.com";
            return new Client(config);
        }


        /// <summary>
        /// 发送短信
        /// </summary>
        /// <param name="phoneNumbers"></param>
        /// <param name="code"></param>
        /// <returns></returns>
        public async Task SendSmsAsync(string phoneNumbers, string code)
        {
            if (string.IsNullOrWhiteSpace(Options.AccessKeyId) ||
                string.IsNullOrWhiteSpace(Options.AccessKeySecret) ||
                Options.Sms is null ||
                string.IsNullOrWhiteSpace(Options.Sms.SignName) ||
                string.IsNullOrWhiteSpace(Options.Sms.TemplateCode))
            {
                if (_hostEnvironment.IsDevelopment())
                {
                    _logger.LogWarning("Aliyun SMS is not configured. Skip remote send in development. phone={Phone}", phoneNumbers);
                    return;
                }

                throw new UserFriendlyException("短信服务未配置");
            }

            try
            {
                var _aliyunClient = CreateClient();
                AlibabaCloud.SDK.Dysmsapi20170525.Models.SendSmsRequest sendSmsRequest = new AlibabaCloud.SDK.Dysmsapi20170525.Models.SendSmsRequest
                {
                    PhoneNumbers = phoneNumbers,
                    SignName = Options.Sms.SignName,
                    TemplateCode = Options.Sms.TemplateCode,
                    TemplateParam = System.Text.Json.JsonSerializer.Serialize(new { code })
                };

                var response = await _aliyunClient.SendSmsAsync(sendSmsRequest);
            }

            catch (Exception _error)
            {
                _logger.LogError(_error, "阿里云短信发送错误:" + _error.Message);
                throw new UserFriendlyException("阿里云短信发送错误:" + _error.Message);
            }
        }
    }

    public interface IAliyunManger
    {
        Task SendSmsAsync(string phoneNumbers, string code);
    }
}

