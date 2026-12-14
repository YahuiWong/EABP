using E.ABP.Framework.Ddd.Application.Contracts;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Dictionary;

namespace E.ABP.Framework.Rbac.Application.Contracts.IServices
{
    /// <summary>
    /// Dictionary服务抽象
    /// </summary>
    public interface IDictionaryService : IEABPCrudAppService<DictionaryGetOutputDto, DictionaryGetListOutputDto, Guid, DictionaryGetListInputVo, DictionaryCreateInputVo, DictionaryUpdateInputVo>
    {

    }
}
