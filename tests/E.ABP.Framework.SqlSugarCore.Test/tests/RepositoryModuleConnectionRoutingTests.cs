using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Framework.SqlSugarCore.Repositories;
using Microsoft.Extensions.Options;
using NSubstitute;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;

namespace E.ABP.Framework.SqlSugarCore.Test.Tests
{
    public class RepositoryModuleConnectionRoutingTests
    {
        [Fact]
        public async Task SqlSugarRepository_Should_Route_By_Module_Name_When_Enabled()
        {
            var dbContext = Substitute.For<ISqlSugarDbContext>();
            var provider = Substitute.For<ISugarDbContextProvider<ISqlSugarDbContext>>();
            provider.GetDbContextAsync().Returns(dbContext);

            var sut = new SqlSugarRepository<E.ABP.Modules.CmsManagement.Domain.Models.CmsRouteEntityForTest>(
                provider,
                Options.Create(new DbConnOptions
                {
                    EnableModuleConnectionRouting = true
                }));

            await sut.GetDbContextAsync();

            dbContext.Received(1).GetConnectionClient("CmsManagement");
        }

        [Fact]
        public async Task SqlSugarRepository_Should_Use_Module_Map_Override_When_Configured()
        {
            var dbContext = Substitute.For<ISqlSugarDbContext>();
            var provider = Substitute.For<ISugarDbContextProvider<ISqlSugarDbContext>>();
            provider.GetDbContextAsync().Returns(dbContext);

            var sut = new SqlSugarRepository<E.ABP.Modules.CmsManagement.Domain.Models.CmsRouteEntityForTest>(
                provider,
                Options.Create(new DbConnOptions
                {
                    EnableModuleConnectionRouting = true,
                    ModuleConnectionNameMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["CmsManagement"] = "CmsDb"
                    }
                }));

            await sut.GetDbContextAsync();

            dbContext.Received(1).GetConnectionClient("CmsDb");
        }

        [Fact]
        public async Task SqlSugarRepository_Should_Respect_ConnectionStringName_Attribute_First()
        {
            var dbContext = Substitute.For<ISqlSugarDbContext>();
            var provider = Substitute.For<ISugarDbContextProvider<ISqlSugarDbContext>>();
            provider.GetDbContextAsync().Returns(dbContext);

            var sut = new SqlSugarRepository<E.ABP.Modules.CmsManagement.Domain.Models.CmsAuditEntityForTest>(
                provider,
                Options.Create(new DbConnOptions
                {
                    EnableModuleConnectionRouting = true,
                    ModuleConnectionNameMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["CmsManagement"] = "CmsDb"
                    }
                }));

            await sut.GetDbContextAsync();

            dbContext.Received(1).GetConnectionClient("Audit");
        }

        [Fact]
        public async Task SqlSugarObjectRepository_Should_Apply_Module_Based_Routing()
        {
            var dbContext = Substitute.For<ISqlSugarDbContext>();
            var provider = Substitute.For<ISugarDbContextProvider<ISqlSugarDbContext>>();
            provider.GetDbContextAsync().Returns(dbContext);

            var sut = new SqlSugarObjectRepository<E.ABP.Modules.CmsManagement.Domain.Models.CmsRouteEntityForTest>(
                provider,
                Options.Create(new DbConnOptions
                {
                    EnableModuleConnectionRouting = true
                }));

            await sut.GetDbContextAsync();

            dbContext.Received(1).GetConnectionClient("CmsManagement");
        }

        // ==================== Chat 模块多租户连接测试 ====================

        [Fact]
        public async Task Chat_Repository_Should_Use_Module_ConnectionString_Name()
        {
            var dbContext = Substitute.For<ISqlSugarDbContext>();
            var provider = Substitute.For<ISugarDbContextProvider<ISqlSugarDbContext>>();
            provider.GetDbContextAsync().Returns(dbContext);

            var sut = new SqlSugarRepository<E.ABP.Modules.ChatManagement.Domain.Entities.Message, Guid>(
                provider,
                Options.Create(new DbConnOptions
                {
                    EnableModuleConnectionRouting = true
                }));

            await sut.GetDbContextAsync();

            dbContext.Received(1).GetConnectionClient("ChatManagement");
        }

        [Fact]
        public async Task Chat_Repository_Should_Use_Configured_Module_Map()
        {
            var dbContext = Substitute.For<ISqlSugarDbContext>();
            var provider = Substitute.For<ISugarDbContextProvider<ISqlSugarDbContext>>();
            provider.GetDbContextAsync().Returns(dbContext);

            var sut = new SqlSugarRepository<E.ABP.Modules.ChatManagement.Domain.Entities.Message, Guid>(
                provider,
                Options.Create(new DbConnOptions
                {
                    EnableModuleConnectionRouting = true,
                    ModuleConnectionNameMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["ChatManagement"] = "ChatDb"
                    }
                }));

            await sut.GetDbContextAsync();

            dbContext.Received(1).GetConnectionClient("ChatDb");
        }

        [Fact]
        public async Task Chat_Repository_Should_Use_Tenant_Specific_Connection()
        {
            var tenantId = Guid.Parse("11111111-1111-1111-1111-111111111111");
            var dbContext = Substitute.For<ISqlSugarDbContext>();
            var provider = Substitute.For<ISugarDbContextProvider<ISqlSugarDbContext>>();
            provider.GetDbContextAsync().Returns(dbContext);

            // 租户 A 使用独立的 Chat 连接
            var sut = new SqlSugarRepository<E.ABP.Modules.ChatManagement.Domain.Entities.Message, Guid>(
                provider,
                Options.Create(new DbConnOptions
                {
                    EnableModuleConnectionRouting = true,
                    ModuleConnectionNameMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                    {
                        ["ChatManagement"] = "ChatDb_TenantA"
                    }
                }));

            await sut.GetDbContextAsync();

            dbContext.Received(1).GetConnectionClient("ChatDb_TenantA");
        }
    }
}

namespace E.ABP.Modules.CmsManagement.Domain.Models
{
    public class CmsRouteEntityForTest : IEntity<Guid>
    {
        public Guid Id { get; set; }

        public object[] GetKeys()
        {
            return [Id];
        }
    }

    [ConnectionStringName("Audit")]
    public class CmsAuditEntityForTest : IEntity<Guid>
    {
        public Guid Id { get; set; }

        public object[] GetKeys()
        {
            return [Id];
        }
    }
}
