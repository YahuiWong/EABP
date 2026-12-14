using E.ABP.Framework.Ddd.Application.Contracts;

namespace E.ABP.Framework.Rbac.Application.Contracts.Dtos.DictionaryType
{
    public class DictionaryTypeGetListInputVo : PagedAllResultRequestDto
    {
        public string? DictName { get; set; }
        public string? DictType { get; set; }
        public string? Remark { get; set; }

        public bool? State { get; set; }
    }
}
