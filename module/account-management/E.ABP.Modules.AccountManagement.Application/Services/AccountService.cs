using System.Text.RegularExpressions;
using System.Text.Json;
using Lazy.Captcha.Core;
using Mapster;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SqlSugar;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;
using Volo.Abp.Caching;
using Volo.Abp.EventBus.Local;
using Volo.Abp.Guids;
using Volo.Abp.Uow;
using Volo.Abp.Users;
// using E.ABP.Framework.Bbs.Domain.Shared.Enums;
// using E.ABP.Framework.Bbs.Domain.Shared.Etos;
using E.ABP.Framework.Email.Caches;
using E.ABP.Framework.Email.Verification.Dtos;
using E.ABP.Framework.Email.Verification.Services;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Account;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.LdapAd;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Authorization;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Managers;
using E.ABP.Framework.Rbac.Domain.Repositories;
using E.ABP.Framework.Rbac.Domain.Shared.Caches;
using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.Rbac.Domain.Shared.Dtos;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;
using E.ABP.Framework.Rbac.Domain.Shared.Etos;
using E.ABP.Framework.Rbac.Domain.Shared.Options;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Modules.AccountManagement.Application.Services
{
    public class AccountService : ApplicationService, IAccountService
    {
        protected ILocalEventBus LocalEventBus => LazyServiceProvider.LazyGetRequiredService<ILocalEventBus>();
        private IDistributedCache<CaptchaPhoneCacheItem, CaptchaPhoneCacheKey> _phoneCache;
        private IDistributedCache<EmailVerificationCodeCacheItem, EmailVerificationCodeCacheKey> _emailVerificationCache;
        private IDistributedCache<ExternalOauthStateCacheItem, ExternalOauthStateCacheKey> _externalOauthStateCache;
        private IDistributedCache<ExternalPendingBindingCacheItem, ExternalPendingBindingCacheKey> _externalPendingBindingCache;
        private readonly ICaptcha _captcha;
        private readonly IGuidGenerator _guidGenerator;
        private readonly RbacOptions _rbacOptions;
        private readonly ExternalOauthOptions _externalOauthOptions;
        private readonly IAliyunManger _aliyunManger;
        private readonly IHttpClientFactory _httpClientFactory;
        private IDistributedCache<UserInfoCacheItem, UserInfoCacheKey> _userCache;
        private UserManager _userManager;
        private IHttpContextAccessor _httpContextAccessor;
        private readonly ISqlSugarRepository<AuthAggregateRoot> _authRepository;
        private readonly ISqlSugarRepository<SysRoleAggregateRoot> _roleRepository;
        private readonly ILdapAdAuthenticationService _ldapAdAuthenticationService;

        public AccountService(IUserRepository userRepository,
            ICurrentUser currentUser,
            IAccountManager accountManager,
            ISqlSugarRepository<SysMenuAggregateRoot> menuRepository,
            ISqlSugarRepository<AuthAggregateRoot> authRepository,
            ISqlSugarRepository<SysRoleAggregateRoot> roleRepository,
            IDistributedCache<CaptchaPhoneCacheItem, CaptchaPhoneCacheKey> phoneCache,
            IDistributedCache<EmailVerificationCodeCacheItem, EmailVerificationCodeCacheKey> emailVerificationCache,
            IDistributedCache<ExternalOauthStateCacheItem, ExternalOauthStateCacheKey> externalOauthStateCache,
            IDistributedCache<ExternalPendingBindingCacheItem, ExternalPendingBindingCacheKey> externalPendingBindingCache,
            IDistributedCache<UserInfoCacheItem, UserInfoCacheKey> userCache,
            ICaptcha captcha,
            IGuidGenerator guidGenerator,
            IOptions<RbacOptions> options,
            IOptions<ExternalOauthOptions> externalOauthOptions,
            IAliyunManger aliyunManger,
            IHttpClientFactory httpClientFactory,
            UserManager userManager,
            IHttpContextAccessor httpContextAccessor,
            ILdapAdAuthenticationService ldapAdAuthenticationService)
        {
            _userRepository = userRepository;
            _currentUser = currentUser;
            _accountManager = accountManager;
            _menuRepository = menuRepository;
            _authRepository = authRepository;
            _roleRepository = roleRepository;
            _phoneCache = phoneCache;
            _emailVerificationCache = emailVerificationCache;
            _externalOauthStateCache = externalOauthStateCache;
            _externalPendingBindingCache = externalPendingBindingCache;
            _captcha = captcha;
            _guidGenerator = guidGenerator;
            _rbacOptions = options.Value;
            _externalOauthOptions = externalOauthOptions.Value;
            _aliyunManger = aliyunManger;
            _httpClientFactory = httpClientFactory;
            _userCache = userCache;
            _userManager = userManager;
            _httpContextAccessor = httpContextAccessor;
            _ldapAdAuthenticationService = ldapAdAuthenticationService;
        }


        private IUserRepository _userRepository;
        private ICurrentUser _currentUser;
        private IAccountManager _accountManager;
        private ISqlSugarRepository<SysMenuAggregateRoot> _menuRepository;

        /// <summary>
        /// 校验图片登录验证码,无需和账号绑定
        /// </summary>
        [RemoteService(isEnabled:false)]
        public void ValidationImageCaptcha(string? uuid,string? code )
        {
            if (_rbacOptions.EnableCaptcha)
            {
                //登录不想要验证码 ，可不校验
                if (!_captcha.Validate(uuid, code))
                {
                    throw new UserFriendlyException("验证码错误");
                }
            }
        }


        /// <summary>
        /// 登录
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        [AllowAnonymous]
        public async Task<LoginOutputDto> PostLoginAsync(LoginInputVo input)
        {
            if (string.IsNullOrEmpty(input.Password) || string.IsNullOrEmpty(input.UserName))
            {
                throw new UserFriendlyException("请输入合理数据！");
            }

            //校验验证码
            ValidationImageCaptcha(input.Uuid,input.Code);

            SysUserAggregateRoot user = new();
            try
            {
                //校验
                await _accountManager.LoginValidationAsync(input.UserName, input.Password, x => user = x);
            }
            catch (UserFriendlyException ex) when (ShouldTryLdapFallback(ex))
            {
                var ldapUser = await TryResolveLdapAuthenticatedUserAsync(input.UserName, input.Password);
                if (ldapUser is null)
                {
                    throw;
                }

                user = ldapUser;
            }

            return await PostLoginAsync(user.Id);
        }

        /// <summary>
        /// 邮箱验证码-注册
        /// </summary>
        [HttpPost("account/captcha-email/register")]
        [AllowAnonymous]
        public async Task<EmailCaptchaSendOutputDto> PostCaptchaEmailForRegisterAsync(EmailCaptchaSendInputDto input)
        {
            if (string.IsNullOrWhiteSpace(input.Email))
            {
                throw new UserFriendlyException("邮箱不能为空");
            }

            var purpose = string.IsNullOrWhiteSpace(input.Purpose) ? "register" : input.Purpose.Trim();
            var emailVerificationService = LazyServiceProvider.LazyGetService<IEmailVerificationService>();
            if (emailVerificationService is null)
            {
                var hostEnvironment = LazyServiceProvider.LazyGetRequiredService<IHostEnvironment>();
                if (!hostEnvironment.IsDevelopment())
                {
                    throw new UserFriendlyException("邮件模块未启用，无法发送邮箱验证码");
                }

                var normalizedEmail = input.Email.Trim().ToLowerInvariant();
                var code = Random.Shared.Next(100000, 999999).ToString();
                await _emailVerificationCache.SetAsync(
                    new EmailVerificationCodeCacheKey(purpose, normalizedEmail),
                    new EmailVerificationCodeCacheItem(code),
                    new DistributedCacheEntryOptions { SlidingExpiration = TimeSpan.FromMinutes(10) });

                return new EmailCaptchaSendOutputDto
                {
                    Email = normalizedEmail,
                    Purpose = purpose,
                    SentAt = DateTime.UtcNow,
                    ExpiresInSeconds = 600,
                    DebugCode = code
                };
            }

            var result = await emailVerificationService.SendVerificationCodeAsync(new EmailVerificationSendInput
            {
                Email = input.Email.Trim(),
                Purpose = purpose
            });

            return new EmailCaptchaSendOutputDto
            {
                Email = result.Email,
                Purpose = result.Purpose,
                SentAt = result.SentAt,
                ExpiresInSeconds = result.ExpiresInSeconds,
                DebugCode = result.DebugCode
            };
        }

        /// <summary>
        /// 邮箱密码登录
        /// </summary>
        [AllowAnonymous]
        [HttpPost("account/login/email")]
        public Task<LoginOutputDto> PostEmailLoginAsync(EmailLoginInputDto input)
        {
            if (string.IsNullOrWhiteSpace(input.Email))
            {
                throw new UserFriendlyException("邮箱不能为空");
            }

            return PostLoginAsync(new LoginInputVo
            {
                UserName = input.Email.Trim(),
                Password = input.Password ?? string.Empty
            });
        }

        /// <summary>
        /// 手机登录（验证码或密码二选一）
        /// </summary>
        [AllowAnonymous]
        [HttpPost("account/login/phone")]
        public async Task<LoginOutputDto> PostPhoneLoginAsync(PhoneLoginInputDto input)
        {
            var user = await _userRepository.GetFirstAsync(x => x.Phone == input.Phone && x.State);
            if (user is null)
            {
                throw new UserFriendlyException("该手机号码未注册");
            }

            if (!string.IsNullOrWhiteSpace(input.Code))
            {
                await ValidationPhoneCaptchaAsync(ValidationPhoneTypeEnum.Login, input.Phone, input.Code);
                return await PostLoginAsync(user.Id);
            }

            if (!string.IsNullOrWhiteSpace(input.Password))
            {
                await _accountManager.LoginValidationAsync(user.Username, input.Password, x => user = x);
                return await PostLoginAsync(user.Id);
            }

            throw new UserFriendlyException("请提供登录密码或验证码");
        }

        /// <summary>
        /// 第三方ID登录（wechat/github/email/phone）
        /// </summary>
        [AllowAnonymous]
        [HttpPost("account/login/external")]
        public async Task<LoginOutputDto> PostExternalLoginAsync(ExternalLoginInputDto input)
        {
            var normalizedProvider = NormalizeProvider(input.Provider);
            var providerUserId = NormalizeProviderUserId(input.ProviderUserId);
            var user = await FindBoundUserAsync(normalizedProvider, providerUserId);

            if (user is null)
            {
                throw new UserFriendlyException("第三方账号未绑定，请先绑定后再登录");
            }

            return await PostLoginAsync(user.Id);
        }

        /// <summary>
        /// 获取第三方 OAuth2 授权地址（登录/绑定）。
        /// </summary>
        [AllowAnonymous]
        [HttpGet("account/external/oauth/authorize-url")]
        public async Task<ExternalOauthAuthorizeUrlOutputDto> GetExternalOauthAuthorizeUrlAsync([FromQuery] ExternalOauthAuthorizeUrlInputDto input)
        {
            var provider = NormalizeProvider(input.Provider);
            if (!string.Equals(provider, AuthProviderConst.Wechat, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(provider, AuthProviderConst.Github, StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException("仅支持微信/GitHub OAuth 登录");
            }

            var redirectUri = NormalizeRedirectUri(input.RedirectUri);
            var scene = NormalizeOauthScene(input.Scene);
            var state = Guid.NewGuid().ToString("N");
            var expireSeconds = Math.Max(60, _externalOauthOptions.StateExpireSeconds);
            var expireAt = DateTime.UtcNow.AddSeconds(expireSeconds);

            await _externalOauthStateCache.SetAsync(
                new ExternalOauthStateCacheKey(state),
                new ExternalOauthStateCacheItem
                {
                    Provider = provider,
                    Scene = scene,
                    RedirectUri = redirectUri,
                    CreationTime = DateTime.UtcNow
                },
                new DistributedCacheEntryOptions
                {
                    SlidingExpiration = TimeSpan.FromSeconds(expireSeconds)
                });

            return new ExternalOauthAuthorizeUrlOutputDto
            {
                Provider = provider,
                State = state,
                ExpireAt = expireAt,
                AuthorizeUrl = BuildOauthAuthorizeUrl(provider, redirectUri, state)
            };
        }

        /// <summary>
        /// 第三方 OAuth 登录（code 换取第三方用户并尝试登录）。
        /// </summary>
        [AllowAnonymous]
        [HttpPost("account/external/oauth/login")]
        public async Task<ExternalOauthLoginResultDto> PostExternalOauthLoginAsync(ExternalOauthExchangeInputDto input)
        {
            var resolved = await ResolveExternalOauthUserAsync(input, "login");
            var boundUser = await FindBoundUserAsync(resolved.Provider, resolved.ProviderUserId);
            if (boundUser is not null)
            {
                var login = await PostLoginAsync(boundUser.Id);
                return new ExternalOauthLoginResultDto
                {
                    IsBound = true,
                    Provider = resolved.Provider,
                    ProviderUserId = resolved.ProviderUserId,
                    DisplayName = resolved.DisplayName,
                    UserId = boundUser.Id,
                    Token = login.Token,
                    RefreshToken = login.RefreshToken
                };
            }

            var ticket = Guid.NewGuid().ToString("N");
            var pendingSeconds = Math.Max(120, _externalOauthOptions.PendingBindingExpireSeconds);
            await _externalPendingBindingCache.SetAsync(
                new ExternalPendingBindingCacheKey(ticket),
                new ExternalPendingBindingCacheItem
                {
                    Provider = resolved.Provider,
                    ProviderUserId = resolved.ProviderUserId,
                    DisplayName = resolved.DisplayName,
                    CreationTime = DateTime.UtcNow
                },
                new DistributedCacheEntryOptions
                {
                    SlidingExpiration = TimeSpan.FromSeconds(pendingSeconds)
                });

            return new ExternalOauthLoginResultDto
            {
                IsBound = false,
                Provider = resolved.Provider,
                ProviderUserId = resolved.ProviderUserId,
                DisplayName = resolved.DisplayName,
                PendingBindingTicket = ticket
            };
        }

        /// <summary>
        /// 第三方 OAuth 绑定（登录后在个人中心触发）。
        /// </summary>
        [Authorize]
        [HttpPost("account/external/oauth/bind")]
        [UnitOfWork]
        public async Task<ExternalBindingOutputDto> PostExternalOauthBindAsync(ExternalOauthExchangeInputDto input)
        {
            var userId = CurrentUser.Id ?? throw new UserFriendlyException("用户未登录");
            var resolved = await ResolveExternalOauthUserAsync(input, "bind");
            await EnsureBindingNotExistsAsync(resolved.Provider, resolved.ProviderUserId, userId);
            return await BindExternalForUserAsync(userId, resolved.Provider, resolved.ProviderUserId, resolved.DisplayName);
        }


        /// <summary>
        /// 提供其他服务使用，根据用户id，直接返回token
        /// </summary>
        /// <returns></returns>
        [RemoteService(isEnabled: false)]
        public async Task<LoginOutputDto> PostLoginAsync(Guid userId)
        {
            var userInfo = new UserRoleMenuDto();
            //获取token
            var accessToken = await _accountManager.GetTokenByUserIdAsync(userId, (info) => userInfo = info);
            var refreshToken = _accountManager.CreateRefreshToken(userId);

            //这里抛出一个登录的事件,也可以在全部流程走完，在应用层组装
            if (_httpContextAccessor.HttpContext is not null)
            {
                var loginEntity = new SysLoginLogAggregateRoot().GetInfoByHttpContext(_httpContextAccessor.HttpContext);
                var loginEto = loginEntity.Adapt<LoginEventArgs>();
                loginEto.Username = userInfo.User.Username;
                loginEto.UserId = userInfo.User.Id;
                await LocalEventBus.PublishAsync(loginEto);
            }

            return new LoginOutputDto { Token = accessToken, RefreshToken = refreshToken };
        }

        /// <summary>
        /// 刷新token
        /// </summary>
        /// <param name="refresh_token"></param>
        /// <returns></returns>
        [Authorize(AuthenticationSchemes = TokenTypeConst.Refresh)]
        public async Task<object> PostRefreshAsync([FromQuery] string refresh_token)
        {
            var userId = CurrentUser.Id ?? throw new UserFriendlyException("用户未登录");
            var accessToken = await _accountManager.GetTokenByUserIdAsync(userId);
            var refreshToken = _accountManager.CreateRefreshToken(userId);
            return new { Token = accessToken, RefreshToken = refreshToken };
        }

        /// <summary>
        /// 生成验证码
        /// </summary>
        /// <returns></returns>
        [AllowAnonymous]
        public async Task<CaptchaImageDto> GetCaptchaImageAsync()
        {
            var uuid = _guidGenerator.Create();
            var captcha = _captcha.Generate(uuid.ToString());
            var enableCaptcha = _rbacOptions.EnableCaptcha;
            var hostEnvironment = LazyServiceProvider.LazyGetRequiredService<IHostEnvironment>();
            return new CaptchaImageDto
            {
                Img = captcha.Bytes,
                Uuid = uuid,
                IsEnableCaptcha = enableCaptcha,
                DebugCode = hostEnvironment.IsDevelopment() ? captcha.Code : null
            };
        }

        /// <summary>
        /// 验证电话号码
        /// </summary>
        /// <param name="phone"></param>
        private async Task ValidationPhone(string phone)
        {
            var res = Regex.IsMatch(phone, @"^\d{11}$");
            if (res == false)
            {
                throw new UserFriendlyException("手机号码格式错误！请检查");
            }
        }


        /// <summary>
        /// 手机验证码-注册
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        [HttpPost("account/captcha-phone")]
        [AllowAnonymous]
        public async Task<object> PostCaptchaPhoneForRegisterAsync(PhoneCaptchaImageDto input)
        {
            return await PostCaptchaPhoneAsync(ValidationPhoneTypeEnum.Register, input);
        }

        /// <summary>
        /// 手机验证码-找回密码
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        [HttpPost("account/captcha-phone/repassword")]
        public async Task<object> PostCaptchaPhoneForRetrievePasswordAsync(PhoneCaptchaImageDto input)
        {
            return await PostCaptchaPhoneAsync(ValidationPhoneTypeEnum.RetrievePassword, input);
        }
        
        /// <summary>
        /// 手机验证码-绑定
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        [HttpPost("account/captcha-phone/bind")]
        [AllowAnonymous]
        public async Task<object> PostCaptchaPhoneForBindAsync(PhoneCaptchaImageDto input)
        {
            return await PostCaptchaPhoneAsync(ValidationPhoneTypeEnum.Bind, input);
        }

        /// <summary>
        /// 手机验证码-登录
        /// </summary>
        [HttpPost("account/captcha-phone/login")]
        [AllowAnonymous]
        public async Task<object> PostCaptchaPhoneForLoginAsync(PhoneCaptchaImageDto input)
        {
            return await PostCaptchaPhoneAsync(ValidationPhoneTypeEnum.Login, input);
        }
        
        /// <summary>
        /// 手机验证码-需通过图形验证码
        /// </summary>
        /// <returns></returns>
        [RemoteService(isEnabled:false)]
        private async Task<object> PostCaptchaPhoneAsync(ValidationPhoneTypeEnum validationPhoneType,
            PhoneCaptchaImageDto input)
        {
            //验证uuid 和 验证码
            ValidationImageCaptcha(input.Uuid,input.Code);
            
            await ValidationPhone(input.Phone);
            
            if (validationPhoneType == ValidationPhoneTypeEnum.Register &&
                await _userRepository.IsAnyAsync(x => x.Phone.ToString() == input.Phone))
            {
                throw new UserFriendlyException("该手机号已被注册！");
            }

            var value = await _phoneCache.GetAsync(new CaptchaPhoneCacheKey(validationPhoneType, input.Phone));

            //防止暴刷
            if (value is not null)
            {
                throw new UserFriendlyException($"{input.Phone}已发送过验证码，10分钟后可重试");
            }

            //生成一个4位数的验证码
            //发送短信，同时生成uuid
            ////key： 电话号码  value:验证码+uuid  
            var code = Guid.NewGuid().ToString().Substring(0, 4);
            var uuid = Guid.NewGuid();
            await _aliyunManger.SendSmsAsync(input.Phone, code);

            await _phoneCache.SetAsync(new CaptchaPhoneCacheKey(validationPhoneType, input.Phone),
                new CaptchaPhoneCacheItem(code),
                new DistributedCacheEntryOptions { SlidingExpiration = TimeSpan.FromMinutes(10) });
            var hostEnvironment = LazyServiceProvider.LazyGetRequiredService<IHostEnvironment>();
            return new
            {
                Uuid = uuid,
                DebugCode = hostEnvironment.IsDevelopment() ? code : null,
                ExpiresInSeconds = 600
            };
        }

        /// <summary>
        /// 校验电话验证码，需要与电话号码绑定
        /// </summary>
        public async Task ValidationPhoneCaptchaAsync(ValidationPhoneTypeEnum validationPhoneType, long phone,
            string code)
        {
            var item = await _phoneCache.GetAsync(new CaptchaPhoneCacheKey(validationPhoneType, phone.ToString()));
            if (item is not null && item.Code.Equals($"{code}"))
            {
                //成功，需要清空
                await _phoneCache.RemoveAsync(new CaptchaPhoneCacheKey(validationPhoneType, phone.ToString()));
                return;
            }

            throw new UserFriendlyException("验证码错误");
        }

        private async Task ValidateEmailCaptchaAsync(string email, string code)
        {
            var normalizedEmail = email.Trim().ToLowerInvariant();
            var cacheKey = new EmailVerificationCodeCacheKey("register", normalizedEmail);
            var item = await _emailVerificationCache.GetAsync(cacheKey);
            if (item is null || !string.Equals(item.Code, code.Trim(), StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException("邮箱验证码错误或已过期");
            }

            await _emailVerificationCache.RemoveAsync(cacheKey);
        }

        /// <summary>
        /// 找回密码
        /// </summary>
        /// <param name="input"></param>
        [AllowAnonymous]
        [UnitOfWork]
        public async Task<string> PostRetrievePasswordAsync(RetrievePasswordDto input)
        {
            //校验验证码，根据电话号码获取 value，比对验证码已经uuid
            await ValidationPhoneCaptchaAsync(ValidationPhoneTypeEnum.RetrievePassword, input.Phone, input.Code);

            var entity = await _userRepository.GetFirstAsync(x => x.Phone == input.Phone);
            if (entity is null)
            {
                throw new UserFriendlyException("该手机号码未注册");
            }

            await _accountManager.RestPasswordAsync(entity.Id, input.Password);

            return entity.Username;
        }


        /// <summary>
        /// 注册，需要验证码通过
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        [AllowAnonymous]
        [UnitOfWork]
        public async Task PostRegisterAsync(RegisterDto input)
        {
            if (_rbacOptions.EnableRegister == false)
            {
                throw new UserFriendlyException("该系统暂未开放注册功能");
            }

            if (input.Phone is null && string.IsNullOrWhiteSpace(input.Email))
            {
                throw new UserFriendlyException("手机号或邮箱至少填写一个");
            }
            //临时账号
            if (input.UserName.StartsWith("ls_"))
            {
                throw new UserFriendlyException("注册账号不能以ls_字符开头");
            }

            if (_rbacOptions.EnableCaptcha && input.Phone.HasValue)
            {
                //校验验证码，根据电话号码获取 value，比对验证码已经uuid
                await ValidationPhoneCaptchaAsync(ValidationPhoneTypeEnum.Register, input.Phone.Value, input.Code);
            }

            if (!string.IsNullOrWhiteSpace(input.Email) && !IsEmail(input.Email))
            {
                throw new UserFriendlyException("邮箱格式错误");
            }

            if (!string.IsNullOrWhiteSpace(input.Email))
            {
                input.Email = input.Email.Trim().ToLowerInvariant();
                var shouldVerifyEmailCode = !input.Phone.HasValue || !string.IsNullOrWhiteSpace(input.EmailCode);
                if (shouldVerifyEmailCode)
                {
                    var emailCode = string.IsNullOrWhiteSpace(input.EmailCode) ? input.Code : input.EmailCode;
                    if (string.IsNullOrWhiteSpace(emailCode))
                    {
                        throw new UserFriendlyException("邮箱注册请先获取并填写邮箱验证码");
                    }

                    await ValidateEmailCaptchaAsync(input.Email, emailCode);
                }
            }

            var registerBinding = await ResolveRegisterExternalBindingAsync(input);
            if (registerBinding is not null)
            {
                await EnsureBindingNotExistsAsync(registerBinding.Provider, registerBinding.ProviderUserId);
            }

            //注册领域逻辑
            await _accountManager.RegisterAsync(input.UserName, input.Password, input.Phone, input.Nick, input.Email);

            if (registerBinding is not null)
            {
                var user = await _userRepository.GetFirstAsync(x => x.Username == input.UserName.Trim());
                if (user is not null)
                {
                    await BindExternalForUserAsync(
                        user.Id,
                        registerBinding.Provider,
                        registerBinding.ProviderUserId,
                        registerBinding.DisplayName ?? user.Nick);

                    if (!string.IsNullOrWhiteSpace(registerBinding.Ticket))
                    {
                        await _externalPendingBindingCache.RemoveAsync(new ExternalPendingBindingCacheKey(registerBinding.Ticket));
                    }
                }
            }
        }

        /// <summary>
        /// 临时注册
        /// 不需要验证，为了给第三方使用，例如微信小程序，后续可通过绑定操作，进行账号合并
        /// </summary>
        /// <param name="input"></param>
        [RemoteService(isEnabled:false)]
        public async Task PostTempRegisterAsync(RegisterDto input)
        {
            //注册领域逻辑
            await _accountManager.RegisterAsync(input.UserName, input.Password, input.Phone, input.Nick, input.Email);
        }

        [AllowAnonymous]
        [HttpGet("account/external/binding-exists")]
        public async Task<ExternalBindingCheckOutputDto> GetExternalBindingStatusAsync(string provider, string providerUserId)
        {
            var normalizedProvider = NormalizeProvider(provider);
            var normalizedProviderUserId = NormalizeProviderUserId(providerUserId);
            var user = await FindBoundUserAsync(normalizedProvider, normalizedProviderUserId, mustBeActive: false);
            return new ExternalBindingCheckOutputDto
            {
                Exists = user is not null,
                UserId = user?.Id,
                Provider = normalizedProvider,
                ProviderUserId = normalizedProviderUserId
            };
        }

        [Authorize]
        [HttpGet("account/external/bindings")]
        public async Task<IReadOnlyList<ExternalBindingOutputDto>> GetExternalBindingsAsync()
        {
            var userId = CurrentUser.Id ?? throw new UserFriendlyException("用户未登录");
            var user = await _userRepository.GetByIdAsync(userId);
            var output = new List<ExternalBindingOutputDto>();

            if (!string.IsNullOrWhiteSpace(user.Email))
            {
                output.Add(new ExternalBindingOutputDto
                {
                    Provider = AuthProviderConst.Email,
                    ProviderUserId = user.Email,
                    DisplayName = user.Nick,
                    UserId = userId
                });
            }

            if (user.Phone.HasValue)
            {
                output.Add(new ExternalBindingOutputDto
                {
                    Provider = AuthProviderConst.Phone,
                    ProviderUserId = user.Phone.Value.ToString(),
                    DisplayName = user.Nick,
                    UserId = userId
                });
            }

            var externalList = await _authRepository._DbQueryable
                .Where(x => x.UserId == userId)
                .ToListAsync();

            output.AddRange(externalList.Select(x => new ExternalBindingOutputDto
            {
                Provider = x.AuthType,
                ProviderUserId = x.OpenId,
                DisplayName = x.Name,
                UserId = x.UserId,
                BindTime = x.CreationTime
            }));

            return output;
        }

        [Authorize]
        [HttpPost("account/external/bind")]
        [UnitOfWork]
        public async Task<ExternalBindingOutputDto> BindExternalLoginAsync(ExternalBindingInputDto input)
        {
            var userId = CurrentUser.Id ?? throw new UserFriendlyException("用户未登录");
            var normalizedProvider = NormalizeProvider(input.Provider);
            var normalizedProviderUserId = NormalizeProviderUserId(input.ProviderUserId);

            await EnsureBindingNotExistsAsync(normalizedProvider, normalizedProviderUserId, userId);
            return await BindExternalForUserAsync(userId, normalizedProvider, normalizedProviderUserId, input.DisplayName);
        }

        [Authorize]
        [HttpDelete("account/external/bind")]
        [UnitOfWork]
        public async Task<bool> UnbindExternalLoginAsync(string provider, string providerUserId)
        {
            var userId = CurrentUser.Id ?? throw new UserFriendlyException("用户未登录");
            var normalizedProvider = NormalizeProvider(provider);
            var normalizedProviderUserId = NormalizeProviderUserId(providerUserId);
            var user = await _userRepository.GetByIdAsync(userId);

            if (string.Equals(normalizedProvider, AuthProviderConst.Email, StringComparison.OrdinalIgnoreCase))
            {
                if (!string.Equals(user.Email, normalizedProviderUserId, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }

                user.Email = string.Empty;
                await _userRepository.UpdateAsync(user);
                return true;
            }

            if (string.Equals(normalizedProvider, AuthProviderConst.Phone, StringComparison.OrdinalIgnoreCase))
            {
                if (!user.Phone.HasValue || user.Phone.Value.ToString() != normalizedProviderUserId)
                {
                    return false;
                }

                user.Phone = null;
                await _userRepository.UpdateAsync(user);
                return true;
            }

            var deleted = await _authRepository._DbQueryable
                .Where(x => x.UserId == userId && x.AuthType == normalizedProvider && x.OpenId == normalizedProviderUserId)
                .AnyAsync();

            if (deleted)
            {
                await _authRepository.DeleteAsync(x =>
                    x.UserId == userId &&
                    x.AuthType == normalizedProvider &&
                    x.OpenId == normalizedProviderUserId);
            }

            return deleted;
        }

        /// <summary>
        /// 查询已登录的账户信息
        /// </summary>
        /// <returns></returns>
        [Route("account")]
        [Authorize]
        public async Task<UseMeDto?> GetAsync()
        {
            //通过鉴权jwt获取到用户的id
            var userId = _currentUser.Id;
            if (userId is null)
            {
                throw new UserFriendlyException("用户未登录");
            }

            //此处优先从缓存中获取
            var userInfo = await _userManager.GetInfoAsync(userId.Value);
            var output = new UseMeDto
            {
                UserId = userInfo.User.Id,
                avatar = userInfo.User.Icon ?? string.Empty,
                Nickname = userInfo.User.Nick ?? string.Empty,
                UserName = userInfo.User.Username,
                Perms = userInfo.PermissionCodes,
                Roles = userInfo.RoleCodes,
            };
            return output;
        }
      
        [RemoteService(isEnabled: false)]
        public async Task<UserRoleMenuDto?> GetAsync(string? userName, long? phone)
        {
            var user = await _userRepository._DbQueryable
                .WhereIF(userName is not null, x => x.Username == userName)
                .WhereIF(phone is not null, x => x.Phone == phone)
                .Where(x => x.State == true)
                .FirstAsync();

            //该用户不存在
            if (user is null)
            {
                return null;
            }

            //注意用户名大小写数据库不敏感问题
            if (userName is not null && !user.Username.Equals(userName))
            {
                throw new UserFriendlyException($"该用户名不存在或已禁用-{userName}");
            }

            var userInfo = await _userManager.GetInfoAsync(user.Id);
            return userInfo;
        }

        /// <summary>
        /// 获取当前登录用户的前端路由
        /// 支持ruoyi/pure
        /// </summary>
        /// <returns></returns>
        [Authorize]
        [Route("account/Vue3Router/{routerType?}")]
        public async Task<object> GetVue3Router([FromRoute] string? routerType)
        {
            var userId = _currentUser.Id;
            if (_currentUser.Id is null)
            {
                throw new AbpAuthorizationException("用户未登录");
            }

            var data = await _userManager.GetInfoAsync(userId!.Value);
            var menus = data.Menus.ToList();

            //为超级管理员直接给全部路由
            if (UserConst.Admin.Equals(data.User.Username))
            {
                menus = ObjectMapper.Map<List<SysMenuAggregateRoot>, List<MenuDto>>(await _menuRepository.GetListAsync());
            }

            object output = null;
            // if (routerType is null || routerType == "ruoyi")
            // {
            //     //将后端菜单转换成前端路由，组件级别需要过滤
            //     output =
            //         ObjectMapper.Map<List<MenuDto>, List<SysMenuAggregateRoot>>(menus.Where(x=>x.MenuSource==MenuSourceEnum.Ruoyi).ToList()).Vue3RuoEABPRouterBuild();
            // }
            // else if (routerType == "pure")
            {
                //将后端菜单转换成前端路由，组件级别需要过滤
                output =
                    ObjectMapper.Map<List<MenuDto>, List<SysMenuAggregateRoot>>(menus.ToList()).Vue3PureRouterBuild();
            }

            return output;
        }

        /// <summary>
        /// 退出登录
        /// </summary>
        /// <returns></returns>
        public async Task<bool> PostLogout()
        {
            //通过鉴权jwt获取到用户的id
            var userId = _currentUser.Id;
            if (userId is null)
            {
                return false;
                // throw new UserFriendlyException("用户已退出");
            }

            await _userCache.RemoveAsync(new UserInfoCacheKey(userId.Value));
            //Jwt去中心化登出，只需用记录日志即可
            return true;
        }

        /// <summary>
        /// 更新密码
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public async Task<bool> UpdatePasswordAsync(UpdatePasswordDto input)
        {
            if (input.OldPassword.Equals(input.NewPassword))
            {
                throw new UserFriendlyException("无效更新！输入的数据，新密码不能与老密码相同");
            }

            if (_currentUser.Id is null)
            {
                throw new UserFriendlyException("用户未登录");
            }

            await _accountManager.UpdatePasswordAsync(_currentUser.Id ?? Guid.Empty, input.NewPassword,
                input.OldPassword);
            return true;
        }

        /// <summary>
        /// 重置密码
        /// </summary>
        /// <param name="userId"></param>
        /// <param name="input"></param>
        /// <returns></returns>
        [HttpPut]
        public async Task<bool> RestPasswordAsync(Guid userId, RestPasswordDto input)
        {
            if (string.IsNullOrEmpty(input.Password))
            {
                throw new UserFriendlyException("重置密码不能为空！");
            }

            await _accountManager.RestPasswordAsync(userId, input.Password);
            return true;
        }

        private async Task<ResolvedExternalOauthUser> ResolveExternalOauthUserAsync(ExternalOauthExchangeInputDto input, string expectedScene)
        {
            var provider = NormalizeProvider(input.Provider);
            var code = string.IsNullOrWhiteSpace(input.Code)
                ? throw new UserFriendlyException("OAuth code 不能为空")
                : input.Code.Trim();
            var state = string.IsNullOrWhiteSpace(input.State)
                ? throw new UserFriendlyException("OAuth state 不能为空")
                : input.State.Trim();
            var redirectUri = NormalizeRedirectUri(input.RedirectUri);

            var stateKey = new ExternalOauthStateCacheKey(state);
            var cachedState = await _externalOauthStateCache.GetAsync(stateKey);
            await _externalOauthStateCache.RemoveAsync(stateKey);
            if (cachedState is null)
            {
                throw new UserFriendlyException("OAuth state 无效或已过期，请重试");
            }

            var scene = NormalizeOauthScene(cachedState.Scene);
            if (!string.Equals(scene, expectedScene, StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException("OAuth 场景不匹配");
            }

            if (!string.Equals(cachedState.Provider, provider, StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException("OAuth 提供方不匹配");
            }

            if (!string.Equals(cachedState.RedirectUri, redirectUri, StringComparison.Ordinal))
            {
                throw new UserFriendlyException("OAuth redirectUri 不匹配");
            }

            return string.Equals(provider, AuthProviderConst.Github, StringComparison.OrdinalIgnoreCase)
                ? await ResolveGithubOauthUserAsync(code, redirectUri)
                : await ResolveWechatOauthUserAsync(code, redirectUri);
        }

        private async Task<ResolvedExternalOauthUser> ResolveGithubOauthUserAsync(string code, string redirectUri)
        {
            if (string.IsNullOrWhiteSpace(_externalOauthOptions.Github.ClientId) ||
                string.IsNullOrWhiteSpace(_externalOauthOptions.Github.ClientSecret))
            {
                throw new UserFriendlyException("GitHub OAuth 配置不完整");
            }

            var httpClient = _httpClientFactory.CreateClient();
            using var tokenRequest = new HttpRequestMessage(HttpMethod.Post, _externalOauthOptions.Github.TokenUrl);
            tokenRequest.Headers.Accept.ParseAdd("application/json");
            tokenRequest.Content = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["client_id"] = _externalOauthOptions.Github.ClientId,
                ["client_secret"] = _externalOauthOptions.Github.ClientSecret,
                ["code"] = code,
                ["redirect_uri"] = redirectUri
            });

            using var tokenResponse = await httpClient.SendAsync(tokenRequest);
            var tokenPayload = await tokenResponse.Content.ReadAsStringAsync();
            if (!tokenResponse.IsSuccessStatusCode)
            {
                throw new UserFriendlyException($"GitHub OAuth token 获取失败: {tokenResponse.StatusCode}");
            }

            using var tokenJson = JsonDocument.Parse(tokenPayload);
            if (!tokenJson.RootElement.TryGetProperty("access_token", out var accessTokenElement))
            {
                throw new UserFriendlyException("GitHub OAuth token 响应缺少 access_token");
            }

            var accessToken = accessTokenElement.GetString();
            if (string.IsNullOrWhiteSpace(accessToken))
            {
                throw new UserFriendlyException("GitHub access_token 为空");
            }

            using var userRequest = new HttpRequestMessage(HttpMethod.Get, _externalOauthOptions.Github.UserInfoUrl);
            userRequest.Headers.Authorization = new global::System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", accessToken);
            userRequest.Headers.UserAgent.ParseAdd("EABP-RBAC/1.0");
            userRequest.Headers.Accept.ParseAdd("application/json");
            using var userResponse = await httpClient.SendAsync(userRequest);
            var userPayload = await userResponse.Content.ReadAsStringAsync();
            if (!userResponse.IsSuccessStatusCode)
            {
                throw new UserFriendlyException($"GitHub 用户信息获取失败: {userResponse.StatusCode}");
            }

            using var userJson = JsonDocument.Parse(userPayload);
            var id = userJson.RootElement.GetProperty("id").ToString();
            var login = userJson.RootElement.TryGetProperty("login", out var loginElement) ? loginElement.GetString() : null;
            var name = userJson.RootElement.TryGetProperty("name", out var nameElement) ? nameElement.GetString() : null;

            return new ResolvedExternalOauthUser(
                AuthProviderConst.Github,
                NormalizeProviderUserId(id),
                string.IsNullOrWhiteSpace(name) ? login : name);
        }

        private async Task<ResolvedExternalOauthUser> ResolveWechatOauthUserAsync(string code, string redirectUri)
        {
            if (string.IsNullOrWhiteSpace(_externalOauthOptions.Wechat.AppId) ||
                string.IsNullOrWhiteSpace(_externalOauthOptions.Wechat.AppSecret))
            {
                throw new UserFriendlyException("微信 OAuth 配置不完整");
            }

            var tokenUrl =
                $"{_externalOauthOptions.Wechat.TokenUrl}?appid={Uri.EscapeDataString(_externalOauthOptions.Wechat.AppId)}&secret={Uri.EscapeDataString(_externalOauthOptions.Wechat.AppSecret)}&code={Uri.EscapeDataString(code)}&grant_type=authorization_code";
            var httpClient = _httpClientFactory.CreateClient();
            using var tokenResponse = await httpClient.GetAsync(tokenUrl);
            var tokenPayload = await tokenResponse.Content.ReadAsStringAsync();
            if (!tokenResponse.IsSuccessStatusCode)
            {
                throw new UserFriendlyException($"微信 token 获取失败: {tokenResponse.StatusCode}");
            }

            using var tokenJson = JsonDocument.Parse(tokenPayload);
            EnsureWechatNoError(tokenJson.RootElement);
            var accessToken = tokenJson.RootElement.GetProperty("access_token").GetString();
            var openId = tokenJson.RootElement.GetProperty("openid").GetString();
            if (string.IsNullOrWhiteSpace(accessToken) || string.IsNullOrWhiteSpace(openId))
            {
                throw new UserFriendlyException("微信 token 响应缺少 access_token/openid");
            }

            var userInfoUrl =
                $"{_externalOauthOptions.Wechat.UserInfoUrl}?access_token={Uri.EscapeDataString(accessToken)}&openid={Uri.EscapeDataString(openId)}&lang=zh_CN";
            using var userResponse = await httpClient.GetAsync(userInfoUrl);
            var userPayload = await userResponse.Content.ReadAsStringAsync();
            if (!userResponse.IsSuccessStatusCode)
            {
                return new ResolvedExternalOauthUser(AuthProviderConst.Wechat, NormalizeProviderUserId(openId), "微信用户");
            }

            using var userJson = JsonDocument.Parse(userPayload);
            EnsureWechatNoError(userJson.RootElement);
            var nickname = userJson.RootElement.TryGetProperty("nickname", out var nicknameElement)
                ? nicknameElement.GetString()
                : "微信用户";

            return new ResolvedExternalOauthUser(AuthProviderConst.Wechat, NormalizeProviderUserId(openId), nickname);
        }

        private static void EnsureWechatNoError(JsonElement rootElement)
        {
            if (rootElement.TryGetProperty("errcode", out var errCodeElement))
            {
                var errCode = errCodeElement.GetInt32();
                if (errCode != 0)
                {
                    var message = rootElement.TryGetProperty("errmsg", out var errMsgElement)
                        ? errMsgElement.GetString()
                        : "unknown";
                    throw new UserFriendlyException($"微信 OAuth 错误: {errCode} - {message}");
                }
            }
        }

        private string BuildOauthAuthorizeUrl(string provider, string redirectUri, string state)
        {
            if (string.Equals(provider, AuthProviderConst.Github, StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace(_externalOauthOptions.Github.ClientId))
                {
                    throw new UserFriendlyException("GitHub OAuth ClientId 未配置");
                }

                return
                    $"{_externalOauthOptions.Github.AuthorizeUrl}?client_id={Uri.EscapeDataString(_externalOauthOptions.Github.ClientId)}&redirect_uri={Uri.EscapeDataString(redirectUri)}&scope={Uri.EscapeDataString(_externalOauthOptions.Github.Scope)}&state={Uri.EscapeDataString(state)}";
            }

            if (string.IsNullOrWhiteSpace(_externalOauthOptions.Wechat.AppId))
            {
                throw new UserFriendlyException("微信 OAuth AppId 未配置");
            }

            return
                $"{_externalOauthOptions.Wechat.AuthorizeUrl}?appid={Uri.EscapeDataString(_externalOauthOptions.Wechat.AppId)}&redirect_uri={Uri.EscapeDataString(redirectUri)}&response_type=code&scope={Uri.EscapeDataString(_externalOauthOptions.Wechat.Scope)}&state={Uri.EscapeDataString(state)}#wechat_redirect";
        }

        private async Task<RegisterExternalBindingCandidate?> ResolveRegisterExternalBindingAsync(RegisterDto input)
        {
            if (!string.IsNullOrWhiteSpace(input.ExternalBindingTicket))
            {
                var ticket = input.ExternalBindingTicket.Trim();
                var pending = await _externalPendingBindingCache.GetAsync(new ExternalPendingBindingCacheKey(ticket));
                if (pending is null)
                {
                    throw new UserFriendlyException("第三方绑定票据已过期，请重新发起第三方授权");
                }

                return new RegisterExternalBindingCandidate(
                    pending.Provider,
                    NormalizeProviderUserId(pending.ProviderUserId),
                    pending.DisplayName,
                    ticket);
            }

            if (!string.IsNullOrWhiteSpace(input.ExternalProvider) || !string.IsNullOrWhiteSpace(input.ExternalProviderUserId))
            {
                if (string.IsNullOrWhiteSpace(input.ExternalProvider) || string.IsNullOrWhiteSpace(input.ExternalProviderUserId))
                {
                    throw new UserFriendlyException("第三方绑定信息不完整");
                }

                var provider = NormalizeProvider(input.ExternalProvider);
                if (!string.Equals(provider, AuthProviderConst.Wechat, StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(provider, AuthProviderConst.Github, StringComparison.OrdinalIgnoreCase))
                {
                    throw new UserFriendlyException("注册时仅支持绑定微信或GitHub账号");
                }

                return new RegisterExternalBindingCandidate(
                    provider,
                    NormalizeProviderUserId(input.ExternalProviderUserId),
                    null,
                    null);
            }

            return null;
        }

        private static string NormalizeOauthScene(string? scene)
        {
            var normalized = string.IsNullOrWhiteSpace(scene) ? "login" : scene.Trim().ToLowerInvariant();
            if (normalized != "login" && normalized != "bind")
            {
                throw new UserFriendlyException("OAuth 场景仅支持 login/bind");
            }

            return normalized;
        }

        private static string NormalizeRedirectUri(string redirectUri)
        {
            if (string.IsNullOrWhiteSpace(redirectUri))
            {
                throw new UserFriendlyException("OAuth redirectUri 不能为空");
            }

            var normalized = redirectUri.Trim();
            if (!Uri.TryCreate(normalized, UriKind.Absolute, out var uri))
            {
                throw new UserFriendlyException("OAuth redirectUri 格式错误");
            }

            if (!string.Equals(uri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(uri.Scheme, Uri.UriSchemeHttp, StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException("OAuth redirectUri 仅支持 http/https");
            }

            return normalized;
        }

        private sealed record ResolvedExternalOauthUser(string Provider, string ProviderUserId, string? DisplayName);
        private sealed record RegisterExternalBindingCandidate(string Provider, string ProviderUserId, string? DisplayName, string? Ticket);

        private static string NormalizeProvider(string provider)
        {
            if (string.IsNullOrWhiteSpace(provider))
            {
                throw new UserFriendlyException("第三方提供方不能为空");
            }

            var normalized = provider.Trim().ToLowerInvariant();
            if (!AuthProviderConst.SupportedProviders.Contains(normalized))
            {
                throw new UserFriendlyException($"不支持的登录提供方: {provider}");
            }

            return normalized;
        }

        private static string NormalizeProviderUserId(string providerUserId)
        {
            if (string.IsNullOrWhiteSpace(providerUserId))
            {
                throw new UserFriendlyException("第三方用户ID不能为空");
            }

            return providerUserId.Trim();
        }

        private static bool IsEmail(string email)
        {
            return Regex.IsMatch(email.Trim(), @"^[^\s@]+@[^\s@]+\.[^\s@]+$");
        }

        private async Task<SysUserAggregateRoot?> FindBoundUserAsync(string provider, string providerUserId, bool mustBeActive = true)
        {
            if (string.Equals(provider, AuthProviderConst.Email, StringComparison.OrdinalIgnoreCase))
            {
                var normalizedEmail = providerUserId.Trim().ToLowerInvariant();
                return await _userRepository.GetFirstAsync(x =>
                    (!mustBeActive || x.State) &&
                    x.Email != null &&
                    x.Email.ToLower() == normalizedEmail);
            }

            if (string.Equals(provider, AuthProviderConst.Phone, StringComparison.OrdinalIgnoreCase))
            {
                if (!long.TryParse(providerUserId, out var phone))
                {
                    throw new UserFriendlyException("手机号格式错误");
                }

                return await _userRepository.GetFirstAsync(x => (!mustBeActive || x.State) && x.Phone == phone);
            }

            var relation = await _authRepository._DbQueryable
                .Where(x => x.AuthType == provider && x.OpenId == providerUserId)
                .FirstAsync();
            if (relation is null)
            {
                return null;
            }

            return await _userRepository.GetFirstAsync(x => x.Id == relation.UserId && (!mustBeActive || x.State));
        }

        private async Task EnsureBindingNotExistsAsync(string provider, string providerUserId, Guid? currentUserId = null)
        {
            var boundUser = await FindBoundUserAsync(provider, providerUserId, mustBeActive: false);
            if (boundUser is not null && boundUser.Id != currentUserId)
            {
                throw new UserFriendlyException("该账号标识已被绑定");
            }
        }

        private async Task<ExternalBindingOutputDto> BindExternalForUserAsync(Guid userId, string provider, string providerUserId, string? displayName)
        {
            var user = await _userRepository.GetByIdAsync(userId);

            if (string.Equals(provider, AuthProviderConst.Email, StringComparison.OrdinalIgnoreCase))
            {
                user.Email = providerUserId;
                await _userRepository.UpdateAsync(user);
                return new ExternalBindingOutputDto
                {
                    Provider = provider,
                    ProviderUserId = providerUserId,
                    DisplayName = user.Nick,
                    UserId = userId
                };
            }

            if (string.Equals(provider, AuthProviderConst.Phone, StringComparison.OrdinalIgnoreCase))
            {
                if (!long.TryParse(providerUserId, out var phone))
                {
                    throw new UserFriendlyException("手机号格式错误");
                }

                user.Phone = phone;
                await _userRepository.UpdateAsync(user);
                return new ExternalBindingOutputDto
                {
                    Provider = provider,
                    ProviderUserId = providerUserId,
                    DisplayName = user.Nick,
                    UserId = userId
                };
            }

            var existing = await _authRepository._DbQueryable
                .Where(x => x.UserId == userId && x.AuthType == provider)
                .FirstAsync();
            if (existing is null)
            {
                existing = new AuthAggregateRoot(provider, userId, providerUserId, displayName ?? user.Nick);
                await _authRepository.InsertAsync(existing);
            }
            else
            {
                existing.OpenId = providerUserId;
                existing.Name = displayName ?? existing.Name;
                await _authRepository.UpdateAsync(existing);
            }

            return new ExternalBindingOutputDto
            {
                Provider = provider,
                ProviderUserId = providerUserId,
                DisplayName = existing.Name,
                UserId = userId,
                BindTime = existing.CreationTime
            };
        }

        [RemoteService(isEnabled: false)]
        private static bool ShouldTryLdapFallback(UserFriendlyException ex)
        {
            return string.Equals(ex.Message, UserConst.Login_User_No_Exist, StringComparison.Ordinal)
                   || string.Equals(ex.Message, UserConst.Login_Error, StringComparison.Ordinal);
        }

        [RemoteService(isEnabled: false)]
        private async Task<SysUserAggregateRoot?> TryResolveLdapAuthenticatedUserAsync(string account, string password)
        {
            var ldapResult = await _ldapAdAuthenticationService.TryAuthenticateAsync(account, password);
            if (ldapResult is null)
            {
                return null;
            }

            if (ldapResult.LocalUserId.HasValue)
            {
                return await _userRepository.GetByIdAsync(ldapResult.LocalUserId.Value);
            }

            var existingUser = await _userRepository.GetFirstAsync(x =>
                x.Username == ldapResult.LocalUserNameCandidate
                || (!string.IsNullOrWhiteSpace(ldapResult.Email) && x.Email == ldapResult.Email)
                || (!string.IsNullOrWhiteSpace(ldapResult.PrincipalName) && x.Email == ldapResult.PrincipalName));
            if (existingUser is not null)
            {
                return existingUser;
            }

            if (!ldapResult.AutoCreateUser)
            {
                throw new UserFriendlyException("目录账号未映射本地用户，且未开启自动创建");
            }

            await _accountManager.RegisterAsync(
                ldapResult.LocalUserNameCandidate,
                BuildDirectoryShadowPassword(),
                null,
                string.IsNullOrWhiteSpace(ldapResult.DisplayName) ? ldapResult.LocalUserNameCandidate : ldapResult.DisplayName,
                string.IsNullOrWhiteSpace(ldapResult.Email) ? null : ldapResult.Email);

            var createdUser = await _userRepository.GetFirstAsync(x => x.Username == ldapResult.LocalUserNameCandidate);
            if (createdUser is null)
            {
                return null;
            }

            var updated = false;
            if (!string.IsNullOrWhiteSpace(ldapResult.DisplayName)
                && !string.Equals(createdUser.Name, ldapResult.DisplayName, StringComparison.Ordinal))
            {
                createdUser.Name = ldapResult.DisplayName.Trim();
                if (string.IsNullOrWhiteSpace(createdUser.Nick)
                    || createdUser.Nick.StartsWith("萌新-", StringComparison.Ordinal))
                {
                    createdUser.Nick = ldapResult.DisplayName.Trim();
                }

                updated = true;
            }

            if (!string.IsNullOrWhiteSpace(ldapResult.Email)
                && !string.Equals(createdUser.Email, ldapResult.Email, StringComparison.OrdinalIgnoreCase))
            {
                createdUser.Email = ldapResult.Email.Trim();
                updated = true;
            }

            if (updated)
            {
                await _userRepository.UpdateAsync(createdUser);
            }

            if (!string.IsNullOrWhiteSpace(ldapResult.DefaultRoleCode)
                && !string.Equals(ldapResult.DefaultRoleCode, UserConst.DefaultRoleCode, StringComparison.OrdinalIgnoreCase))
            {
                var role = await _roleRepository.GetFirstAsync(x => x.RoleCode == ldapResult.DefaultRoleCode);
                if (role is not null)
                {
                    await _userManager.GiveUserSetRoleAsync(new List<Guid> { createdUser.Id }, new List<Guid> { role.Id });
                }
            }

            return createdUser;
        }

        [RemoteService(isEnabled: false)]
        private static string BuildDirectoryShadowPassword()
        {
            return $"Ldap_{Guid.NewGuid():N}!";
        }

        /// <summary>
        ///  更新头像
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        public async Task<bool> UpdateIconAsync(UpdateIconDto input)
        {
            Guid userId = input.UserId == null ? _currentUser.GetId() : input.UserId.Value;

            var entity = await _userRepository.GetByIdAsync(userId);

            if (entity.Icon == input.Icon)
            {
                return false;
            }

            entity.Icon = input.Icon;
            await _userRepository.UpdateAsync(entity);

            // //发布更新头像任务事件
            // await this.LocalEventBus.PublishAsync(
            //     new AssignmentEventArgs(AssignmentRequirementTypeEnum.UpdateIcon, userId), false);
            return true;
        }
    }
}
