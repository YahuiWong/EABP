using Microsoft.Extensions.DependencyInjection;
using SqlSugar;
using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using Volo.Abp.Users;

namespace E.ABP.Framework.SqlSugarCore.Test;

public class EABPRbacTESTDbContext: SqlSugarDbContext
{
public EABPRbacTESTDbContext(IAbpLazyServiceProvider lazyServiceProvider) : base(lazyServiceProvider)
{
}
}