using System.ComponentModel.DataAnnotations;

namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.Role
{
    public class RoleAuthUserCreateOrDeleteInput
    {
        [Required]
        public Guid RoleId { get; set; }

        [Required]
        public List<Guid> UserIds { get; set; }
    }
}
