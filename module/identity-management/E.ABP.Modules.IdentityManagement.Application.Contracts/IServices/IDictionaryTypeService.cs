using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.DictionaryType;

namespace E.ABP.Framework.Rbac.Application.Contracts.IServices
{
    /// <summary>
    /// DictionaryType服务抽象
    /// </summary>
    public interface IDictionaryTypeService : IEABPCrudAppService<DictionaryTypeGetOutputDto, DictionaryTypeGetListOutputDto, Guid, DictionaryTypeGetListInputVo, DictionaryTypeCreateInputVo, DictionaryTypeUpdateInputVo>
    {

    }
}
