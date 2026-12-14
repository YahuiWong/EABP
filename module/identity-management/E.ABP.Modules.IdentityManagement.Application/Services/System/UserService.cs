using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Hosting;
using SqlSugar;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Caching;
using Volo.Abp.EventBus.Local;
using Volo.Abp.Users;
using E.ABP.Framework.Email.Caches;
using E.ABP.Framework.Email.Verification.Dtos;
using E.ABP.Framework.Email.Verification.Services;
// using E.ABP.Framework.Bbs.Domain.Shared.Enums;
// using E.ABP.Framework.Bbs.Domain.Shared.Etos;
using E.ABP.Framework.Ddd.Application;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.User;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Authorization;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Entities.ValueObjects;
using E.ABP.Framework.Rbac.Domain.Managers;
using E.ABP.Framework.Rbac.Domain.Repositories;
using E.ABP.Framework.Rbac.Domain.Shared.Caches;
using E.ABP.Framework.Rbac.Domain.Shared.Consts;
using E.ABP.Framework.Rbac.Domain.Shared.Dtos;
using E.ABP.Framework.Rbac.Domain.Shared.Etos;
using E.ABP.Framework.Rbac.Domain.Shared.Enums;
using E.ABP.Framework.Rbac.Domain.Shared.OperLog;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using Microsoft.AspNetCore.Authorization;

namespace E.ABP.Framework.Rbac.Application.Services.System
{
    /// <summary>
    /// User服务实现
    /// </summary>
    public class UserService : EABPCrudAppService<SysUserAggregateRoot, UserGetOutputDto, UserGetListOutputDto, Guid,
        UserGetListInputVo, UserCreateInputVo, UserUpdateInputVo>, IUserService
    //IUserService
    {
        protected ILocalEventBus LocalEventBus => LazyServiceProvider.LazyGetRequiredService<ILocalEventBus>();

        public UserService(ISqlSugarRepository<SysUserAggregateRoot, Guid> repository, UserManager userManager,
            IUserRepository userRepository, ICurrentUser currentUser, IDeptService deptService,
            ILocalEventBus localEventBus,
            IDistributedCache<UserInfoCacheItem, UserInfoCacheKey> userCache) : base(repository)
            =>
                (_userManager, _userRepository, _currentUser, _deptService, _repository, _localEventBus) =
                (userManager, userRepository, currentUser, deptService, repository, localEventBus);

        private UserManager _userManager { get; set; }
        private ISqlSugarRepository<SysUserAggregateRoot, Guid> _repository;
        private IUserRepository _userRepository { get; set; }
        private IDeptService _deptService { get; set; }

        private ICurrentUser _currentUser { get; set; }

        private ILocalEventBus _localEventBus;

        /// <summary>
        /// 查询用户
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        [Permission("system:user:list")]
        public override async Task<PagedResultDto<UserGetListOutputDto>> GetListAsync(UserGetListInputVo input)
        {
            RefAsync<int> total = 0;
            List<Guid> deptIds = null;
            if (input.DeptId is not null)
            {
                deptIds = await _deptService.GetChildListAsync(input.DeptId ?? Guid.Empty);
            }


            List<Guid> ids = input.Ids?.Split(",").Select(x => Guid.Parse(x)).ToList();
            var outPut = await _repository._DbQueryable
                .Where(x => !x.IsDeleted)
                .WhereIF(!string.IsNullOrEmpty(input.UserName), x => x.Username.Contains(input.UserName!))
                .WhereIF(input.Phone is not null, x => x.Phone.ToString()!.Contains(input.Phone.ToString()!))
                .WhereIF(!string.IsNullOrEmpty(input.Name), x => x.Name!.Contains(input.Name!))
                .WhereIF(input.State is not null, x => x.State == input.State)
                .WhereIF(input.StartTime is not null && input.EndTime is not null,
                    x => x.CreationTime >= input.StartTime && x.CreationTime <= input.EndTime)

                //这个为过滤当前部门，加入数据权限后，将由数据权限控制
                .WhereIF(input.DeptId is not null, x => deptIds.Contains(x.DeptId ?? Guid.Empty))
                .WhereIF(ids is not null, x => ids.Contains(x.Id))
                .LeftJoin<SysDeptAggregateRoot>((user, dept) => user.DeptId == dept.Id)
                .OrderByDescending(user => user.CreationTime)
                .Select((user, dept) => new UserGetListOutputDto(), true)
                .ToPageListAsync(input.SkipCount, input.MaxResultCount, total);

            var result = new PagedResultDto<UserGetListOutputDto>();
            result.Items = outPut;
            result.TotalCount = total;
            return result;
        }


        protected override SysUserAggregateRoot MapToEntity(UserCreateInputVo createInput)
        {
            var output = base.MapToEntity(createInput);
            output.Username = createInput.UserName?.Trim() ?? string.Empty;
            output.Gender = createInput.Sex;
            output.Name = string.IsNullOrWhiteSpace(createInput.Name) ? output.Username : createInput.Name;
            output.Nick = string.IsNullOrWhiteSpace(createInput.Nick) ? output.Username : createInput.Nick;
            output.Email = createInput.Email ?? string.Empty;
            output.EncryPassword = new Domain.Entities.ValueObjects.EncryPasswordValueObject(createInput.Password);
            return output;
        }

        protected override async Task MapToEntityAsync(UserUpdateInputVo updateInput, SysUserAggregateRoot entity)
        {
            await base.MapToEntityAsync(updateInput, entity);

            if (!string.IsNullOrWhiteSpace(updateInput.UserName))
            {
                entity.Username = updateInput.UserName.Trim();
            }

            if (updateInput.Sex.HasValue)
            {
                entity.Gender = updateInput.Sex.Value;
            }

            if (updateInput.Email is not null)
            {
                entity.Email = updateInput.Email;
            }

            if (string.IsNullOrWhiteSpace(entity.Name))
            {
                entity.Name = entity.Username;
            }

            if (string.IsNullOrWhiteSpace(entity.Nick))
            {
                entity.Nick = entity.Username;
            }

            entity.Email ??= string.Empty;
        }

        /// <summary>
        /// 添加用户
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        [OperLog("添加用户", OperEnum.Insert)]
        [Permission("system:user:add")]
        public async override Task<UserGetOutputDto> CreateAsync(UserCreateInputVo input)
        {
            var entitiy = await MapToEntityAsync(input);

            await _userManager.CreateAsync(entitiy);
            await _userManager.GiveUserSetRoleAsync(new List<Guid> { entitiy.Id }, input.RoleIds);
            await _userManager.GiveUserSetPostAsync(new List<Guid> { entitiy.Id }, input.PostIds);

            var result = await MapToGetOutputDtoAsync(entitiy);
            return result;
        }

        protected override async Task<SysUserAggregateRoot> MapToEntityAsync(UserCreateInputVo createInput)
        {
            var entitiy = await base.MapToEntityAsync(createInput);
            entitiy.BuildPassword();
            return entitiy;
        }

        /// <summary>
        /// 单查
        /// </summary>
        /// <param name="id"></param>
        /// <returns></returns>
        [Permission("system:user:list")]
        public override async Task<UserGetOutputDto> GetAsync(Guid id)
        {
            //使用导航树形查询
            var entity = await _repository._DbQueryable.Includes(u => u.Roles).Includes(u => u.Posts)
                .Includes(u => u.Dept).InSingleAsync(id);
            if (entity is null)
            {
                throw new UserFriendlyException("用户不存在");
            }

            var output =await MapToGetOutputDtoAsync(entity);
            output.RoleIds = entity.Roles?.Select(r=>r.Id).ToList() ?? [];
            output.PostIds = entity.Posts?.Select(p => p.Id).ToList() ?? [];
            output.DeptId=entity.Dept?.Id;
            return output;
        }

        /// <summary>
        /// 更新用户
        /// </summary>
        /// <param name="id"></param>
        /// <param name="input"></param>
        /// <returns></returns>
        [OperLog("更新用户", OperEnum.Update)]
        [Permission("system:user:edit")]
        public async override Task<UserGetOutputDto> UpdateAsync(Guid id, UserUpdateInputVo input)
        {
            // if (input.UserName == UserConst.Admin || input.UserName == UserConst.TenantAdmin)
            // {
            //     throw new UserFriendlyException(UserConst.Name_Not_Allowed);
            // }

            if (await _repository.IsAnyAsync(u => input.UserName!.Equals(u.Username) && !id.Equals(u.Id)))
            {
                throw new UserFriendlyException(UserConst.Exist);
            }

            var entity = await _repository.GetByIdAsync(id);
            //更新密码，特殊处理
            if (!string.IsNullOrWhiteSpace(input.Password))
            {
                entity.EncryPassword.Password = input.Password;
                entity.BuildPassword();
            }

            await MapToEntityAsync(input, entity);

            var res1 = await _repository.UpdateAsync(entity);
            await _userManager.GiveUserSetRoleAsync(new List<Guid> { id }, input.RoleIds);
            await _userManager.GiveUserSetPostAsync(new List<Guid> { id }, input.PostIds);
            return await MapToGetOutputDtoAsync(entity);
        }

        /// <summary>
        /// 更新个人中心
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        [OperLog("更新个人信息", OperEnum.Update)]
        public async Task<UserGetOutputDto> UpdateProfileAsync(ProfileUpdateInputVo input)
        {
            var currentUserId = _currentUser.Id ?? throw new UserFriendlyException("用户未登录");
            var entity = await _repository.GetByIdAsync(currentUserId);
            entity.Nick=input.Nickname ?? entity.Nick;
            entity.Gender=input.Gender;

            await _repository.UpdateAsync(entity);
            var dto = await MapToGetOutputDtoAsync(entity);
            // //发布更新昵称任务事件
            // if (input.Nick != entity.Icon)
            // {
            //     await this.LocalEventBus.PublishAsync(
            //         new AssignmentEventArgs(AssignmentRequirementTypeEnum.UpdateNick, _currentUser.GetId(), input.Nick),
            //         false);
            // }

            return dto;
        }
        /// <summary>
        /// 更新个人中心
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        
        [Route("user/profile/avatar")]
        [OperLog("更新个人信息", OperEnum.Update)]
        public async Task<UserGetOutputDto> UpdateProfileAvatarAsync(ProfileUpdateAvatarInputVo input)
        {
            var currentUserId = _currentUser.Id ?? throw new UserFriendlyException("用户未登录");
            var entity = await _repository.GetByIdAsync(currentUserId);
            entity.Icon=input.Avatar;

            await _repository.UpdateAsync(entity);
            var dto = await MapToGetOutputDtoAsync(entity);
            // //发布更新昵称任务事件
            // if (input.Nick != entity.Icon)
            // {
            //     await this.LocalEventBus.PublishAsync(
            //         new AssignmentEventArgs(AssignmentRequirementTypeEnum.UpdateNick, _currentUser.GetId(), input.Nick),
            //         false);
            // }

            return dto;
        }

        [HttpPost]
        [Route("user/mobile/code")]
        [Authorize]
        public async Task<ProfileVerificationCodeSendOutputDto> SendProfileMobileCodeAsync([FromQuery] long mobile)
        {
            var currentUserId = _currentUser.Id ?? throw new UserFriendlyException("用户未登录");
            if (!Regex.IsMatch(mobile.ToString(), @"^1[3-9]\d{9}$"))
            {
                throw new UserFriendlyException("手机号格式不正确");
            }

            if (await _repository.IsAnyAsync(x => x.Id != currentUserId && x.Phone == mobile && !x.IsDeleted))
            {
                throw new UserFriendlyException("该手机号已被其他账号占用");
            }

            var phoneCache = LazyServiceProvider.LazyGetRequiredService<IDistributedCache<CaptchaPhoneCacheItem, CaptchaPhoneCacheKey>>();
            var cacheKey = new CaptchaPhoneCacheKey(ValidationPhoneTypeEnum.Bind, mobile.ToString());
            var existing = await phoneCache.GetAsync(cacheKey);
            if (existing is not null)
            {
                throw new UserFriendlyException($"{mobile}已发送过验证码，10分钟后可重试");
            }

            var code = Random.Shared.Next(100000, 999999).ToString();
            var aliyunManager = LazyServiceProvider.LazyGetRequiredService<IAliyunManger>();
            await aliyunManager.SendSmsAsync(mobile.ToString(), code);
            await phoneCache.SetAsync(cacheKey, new CaptchaPhoneCacheItem(code), new DistributedCacheEntryOptions
            {
                SlidingExpiration = TimeSpan.FromMinutes(10)
            });

            var hostEnvironment = LazyServiceProvider.LazyGetRequiredService<IHostEnvironment>();
            return new ProfileVerificationCodeSendOutputDto
            {
                Target = mobile.ToString(),
                Purpose = "bind",
                SentAt = DateTime.UtcNow,
                ExpiresInSeconds = 600,
                DebugCode = hostEnvironment.IsDevelopment() ? code : null
            };
        }

        [HttpPost]
        [Route("user/email/code")]
        [Authorize]
        public async Task<ProfileVerificationCodeSendOutputDto> SendProfileEmailCodeAsync([FromQuery] string email)
        {
            var currentUserId = _currentUser.Id ?? throw new UserFriendlyException("用户未登录");
            var normalizedEmail = email.Trim().ToLowerInvariant();
            if (!Regex.IsMatch(normalizedEmail, @"^[^\s@]+@[^\s@]+\.[^\s@]+$"))
            {
                throw new UserFriendlyException("邮箱格式不正确");
            }

            if (await _repository.IsAnyAsync(x => x.Id != currentUserId && x.Email == normalizedEmail && !x.IsDeleted))
            {
                throw new UserFriendlyException("该邮箱已被其他账号占用");
            }

            var emailVerificationService = LazyServiceProvider.LazyGetService<IEmailVerificationService>();
            if (emailVerificationService is null)
            {
                var hostEnvironment = LazyServiceProvider.LazyGetRequiredService<IHostEnvironment>();
                if (!hostEnvironment.IsDevelopment())
                {
                    throw new UserFriendlyException("邮件模块未启用，无法发送邮箱验证码");
                }

                var code = Random.Shared.Next(100000, 999999).ToString();
                var emailCache = LazyServiceProvider.LazyGetRequiredService<IDistributedCache<EmailVerificationCodeCacheItem, EmailVerificationCodeCacheKey>>();
                await emailCache.SetAsync(
                    new EmailVerificationCodeCacheKey("bind", normalizedEmail),
                    new EmailVerificationCodeCacheItem(code),
                    new DistributedCacheEntryOptions { SlidingExpiration = TimeSpan.FromMinutes(10) });

                return new ProfileVerificationCodeSendOutputDto
                {
                    Target = normalizedEmail,
                    Purpose = "bind",
                    SentAt = DateTime.UtcNow,
                    ExpiresInSeconds = 600,
                    DebugCode = code
                };
            }

            var result = await emailVerificationService.SendVerificationCodeAsync(new EmailVerificationSendInput
            {
                Email = normalizedEmail,
                Purpose = "bind"
            });

            return new ProfileVerificationCodeSendOutputDto
            {
                Target = normalizedEmail,
                Purpose = result.Purpose,
                SentAt = result.SentAt,
                ExpiresInSeconds = result.ExpiresInSeconds,
                DebugCode = result.DebugCode
            };
        }

        /// <summary>
        /// 更新个人中心
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        
        [Route("user/profile/mobile")]
        [OperLog("更新个人信息", OperEnum.Update)]
        public async Task<UserGetOutputDto> UpdateProfileMobileAsync(ProfileUpdateMobileInputVo input)
        {
            var currentUserId = _currentUser.Id ?? throw new UserFriendlyException("用户未登录");
            var entity = await _repository.GetByIdAsync(currentUserId);
            var mobileCache = LazyServiceProvider.LazyGetRequiredService<IDistributedCache<CaptchaPhoneCacheItem, CaptchaPhoneCacheKey>>();
            var cacheItem = await mobileCache.GetAsync(new CaptchaPhoneCacheKey(ValidationPhoneTypeEnum.Bind, input.Mobile.ToString()));
            if (cacheItem is null || !string.Equals(cacheItem.Code, input.Code, StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException("手机验证码错误或已过期");
            }

            if (await _repository.IsAnyAsync(x => x.Id != currentUserId && x.Phone == input.Mobile && !x.IsDeleted))
            {
                throw new UserFriendlyException("该手机号已被其他账号占用");
            }

            await mobileCache.RemoveAsync(new CaptchaPhoneCacheKey(ValidationPhoneTypeEnum.Bind, input.Mobile.ToString()));
            entity.Phone=input.Mobile;

            await _repository.UpdateAsync(entity);
            var dto = await MapToGetOutputDtoAsync(entity);
            // //发布更新昵称任务事件
            // if (input.Nick != entity.Icon)
            // {
            //     await this.LocalEventBus.PublishAsync(
            //         new AssignmentEventArgs(AssignmentRequirementTypeEnum.UpdateNick, _currentUser.GetId(), input.Nick),
            //         false);
            // }

            return dto;
        }
        /// <summary>
        /// 更新个人中心
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        
        [Route("user/profile/email")]
        [OperLog("更新个人信息", OperEnum.Update)]
        public async Task<UserGetOutputDto> UpdateProfileEmailAsync(ProfileUpdateEmailInputVo input)
        {
            var currentUserId = _currentUser.Id ?? throw new UserFriendlyException("用户未登录");
            var entity = await _repository.GetByIdAsync(currentUserId);
            var normalizedEmail = input.Email.Trim().ToLowerInvariant();
            var emailCache = LazyServiceProvider.LazyGetRequiredService<IDistributedCache<EmailVerificationCodeCacheItem, EmailVerificationCodeCacheKey>>();
            var cacheItem = await emailCache.GetAsync(new EmailVerificationCodeCacheKey("bind", normalizedEmail));
            if (cacheItem is null || !string.Equals(cacheItem.Code, input.Code, StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException("邮箱验证码错误或已过期");
            }

            if (await _repository.IsAnyAsync(x => x.Id != currentUserId && x.Email == normalizedEmail && !x.IsDeleted))
            {
                throw new UserFriendlyException("该邮箱已被其他账号占用");
            }

            await emailCache.RemoveAsync(new EmailVerificationCodeCacheKey("bind", normalizedEmail));
            entity.Email=normalizedEmail;

            await _repository.UpdateAsync(entity);
            var dto = await MapToGetOutputDtoAsync(entity);
            // //发布更新昵称任务事件
            // if (input.Nick != entity.Icon)
            // {
            //     await this.LocalEventBus.PublishAsync(
            //         new AssignmentEventArgs(AssignmentRequirementTypeEnum.UpdateNick, _currentUser.GetId(), input.Nick),
            //         false);
            // }

            return dto;
        }
        /// <summary>
        /// 更新个人中心
        /// </summary>
        /// <param name="input"></param>
        /// <returns></returns>
        
        [Route("user/profile/nick")]
        [OperLog("更新个人信息", OperEnum.Update)]
        public async Task<UserGetOutputDto> UpdateProfileAsync(ProfileUpdateNickInputVo input)
        {
            var currentUserId = _currentUser.Id ?? throw new UserFriendlyException("用户未登录");
            var entity = await _repository.GetByIdAsync(currentUserId);
            entity.Nick=input.Nick;

            await _repository.UpdateAsync(entity);
            var dto = await MapToGetOutputDtoAsync(entity);
            // //发布更新昵称任务事件
            // if (input.Nick != entity.Icon)
            // {
            //     await this.LocalEventBus.PublishAsync(
            //         new AssignmentEventArgs(AssignmentRequirementTypeEnum.UpdateNick, _currentUser.GetId(), input.Nick),
            //         false);
            // }

            return dto;
        }
        /// <summary>
        /// 查询已登录的账户信息
        /// </summary>
        /// <returns></returns>
        [Authorize]
        public async Task<UserProfileDto> GetProfileAsync()
        {
            //通过鉴权jwt获取到用户的id
            var userId = _currentUser.Id;
            if (userId is null)
            {
                throw new UserFriendlyException("用户未登录");
            }

            //此处优先从缓存中获取
            var userInfo = await _userRepository.GetUserAllInfoAsync(userId.Value);
            var output = new UserProfileDto
            {
                avatar = userInfo.Icon ?? string.Empty,
                Nickname = userInfo.Nick ?? string.Empty,
                UserName = userInfo.Username,
                DeptName = userInfo.Dept?.DeptName,
                Mobile = userInfo.Phone,
                Email = userInfo.Email,
                RoleNames = string.Join(",", userInfo.Roles?.Select(r=>r.RoleName).Where(x => !string.IsNullOrWhiteSpace(x)).ToList() ?? []),
                CreateTime = userInfo.CreationTime,
                Gender = userInfo.Gender.HasValue ? (int)userInfo.Gender.Value : 0,
            };
            return output;
        }

        /// <summary>
        /// 更新状态
        /// </summary>
        /// <param name="id"></param>
        /// <param name="state"></param>
        /// <returns></returns>
        [Route("user/{id}/{state}")]
        [OperLog("更新用户状态", OperEnum.Update)]
        [Permission("system:user:update")]
        public async Task<UserGetOutputDto> UpdateStateAsync([FromRoute] Guid id, [FromRoute] bool state)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity is null)
            {
                throw new ApplicationException("用户未存在");
            }

            entity.State = state;
            await _repository.UpdateAsync(entity);
            return await MapToGetOutputDtoAsync(entity);
        }
        /// <summary>
        /// reset password
        /// </summary>
        /// <param name="id"></param>
        /// <param name="password"></param>
        /// <returns></returns>
        [Route("user/{id}/resetpassword")]
        [OperLog("更新用户状态", OperEnum.Update)]
        [Permission("system:user:update")]
        public async Task<UserGetOutputDto> UpdateresetpasswordAsync([FromRoute] Guid id, [FromQuery] string password)
        {
            var entity = await _repository.GetByIdAsync(id);
            if (entity is null)
            {
                throw new ApplicationException("用户未存在");
            }

            entity.EncryPassword = new EncryPasswordValueObject(password);
            entity.BuildPassword();
            await _repository.UpdateAsync(entity);
            return await MapToGetOutputDtoAsync(entity);
        }
        [Permission("system:user:export")]
        public override Task<IActionResult> GetExportExcelAsync(UserGetListInputVo input)
        {
            return base.GetExportExcelAsync(input);
        }

        [Permission("system:user:import")]
        public override Task PostImportExcelAsync(List<UserCreateInputVo> input)
        {
            return base.PostImportExcelAsync(input);
        }
    }
}
