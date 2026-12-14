using E.ABP.Framework.Rbac.Domain.Shared.Enums;

namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.User
{
    public class ProfileUpdateInputVo
    {
        public string? Name { get; set; }
        public int? Age { get; set; }
        public string? Nickname { get; set; }
        public string? Email { get; set; }
        public string? Address { get; set; }
        public long? Phone { get; set; }
        public string? Introduction { get; set; }
        public string? Remark { get; set; }
        public GenderEnum? Gender { get; set; }
    }
    
    public class ProfileUpdateAvatarInputVo
    {
        public string Avatar { get; set; }
    }
    public class ProfileUpdateNickInputVo
    {
        public string Nick { get; set; }
    }
    public class ProfileUpdateMobileInputVo
    {
        public string Code { get; set; }
        public long Mobile { get; set; }
    }
    public class ProfileUpdateEmailInputVo
    {
        public string Code { get; set; }
        public string Email { get; set; }
    }
    
}
