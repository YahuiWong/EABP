using Volo.Abp.Data;
using Volo.Abp.DependencyInjection;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.SqlSugarCore.Abstractions;

namespace E.ABP.Framework.Rbac.SqlSugarCore.DataSeeds
{
    public class PostDataSeed : IDataSeedContributor, ITransientDependency
    {
        private ISqlSugarRepository<SysPostAggregateRoot> _repository;
        public PostDataSeed(ISqlSugarRepository<SysPostAggregateRoot> repository)
        {
            _repository = repository;
        }
        public async Task SeedAsync(DataSeedContext context)
        {
            if (!await _repository.IsAnyAsync(x => true))
            {
                await _repository.InsertManyAsync(GetSeedData());
            }
        }
        public List<SysPostAggregateRoot> GetSeedData()
        {
            var entites = new List<SysPostAggregateRoot>();

            SysPostAggregateRoot Post1 = new SysPostAggregateRoot()
            {

                PostName = "董事长",
                PostCode = "ceo",
                OrderNum = 100,
                IsDeleted = false
            };
            entites.Add(Post1);

            SysPostAggregateRoot Post2 = new SysPostAggregateRoot()
            {

                PostName = "项目经理",
                PostCode = "se",
                OrderNum = 100,
                IsDeleted = false
            };
            entites.Add(Post2);

            SysPostAggregateRoot Post3 = new SysPostAggregateRoot()
            {

                PostName = "人力资源",
                PostCode = "hr",
                OrderNum = 100,
                IsDeleted = false
            };
            entites.Add(Post3);

            SysPostAggregateRoot Post4 = new SysPostAggregateRoot()
            {

                PostName = "普通员工",
                PostCode = "user",
                OrderNum = 100,
                IsDeleted = false
            };

            entites.Add(Post4);
            return entites;
        }
    }


}
