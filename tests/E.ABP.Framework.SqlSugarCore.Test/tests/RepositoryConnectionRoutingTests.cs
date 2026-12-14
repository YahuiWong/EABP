using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Framework.SqlSugarCore.Repositories;
using NSubstitute;
using Shouldly;
using Volo.Abp.Data;
using Volo.Abp.Domain.Entities;

namespace E.ABP.Framework.SqlSugarCore.Test.Tests;

public class RepositoryConnectionRoutingTests
{
    [Fact]
    public async Task Repository_Should_Use_Entity_ConnectionStringName_Attribute()
    {
        var dbContext = Substitute.For<ISqlSugarDbContext>();
        var provider = Substitute.For<ISugarDbContextProvider<ISqlSugarDbContext>>();
        provider.GetDbContextAsync().Returns(dbContext);

        var sut = new SqlSugarRepository<AuditEntity>(provider);
        await sut.GetDbContextAsync();

        dbContext.Received(1).GetConnectionClient("Audit");
    }

    [Fact]
    public async Task Repository_Should_Use_Default_Routing_When_Entity_Has_No_Connection_Attribute()
    {
        var dbContext = Substitute.For<ISqlSugarDbContext>();
        var provider = Substitute.For<ISugarDbContextProvider<ISqlSugarDbContext>>();
        provider.GetDbContextAsync().Returns(dbContext);

        var sut = new SqlSugarRepository<DefaultEntity>(provider);
        await sut.GetDbContextAsync();

        dbContext.Received(1).GetConnectionClient(Arg.Is<string?>(x => x == null));
    }

    [Fact]
    public void Snapshot_Should_Fallback_To_Default_When_Named_Connection_Missing()
    {
        var snapshot = new TenantRuntimeConfigSnapshot
        {
            TenantId = Guid.NewGuid(),
            TenantName = "tenant-a",
            Connections = new Dictionary<string, TenantRuntimeConnectionInfo>(StringComparer.OrdinalIgnoreCase)
            {
                [ConnectionStrings.DefaultConnectionStringName] = new TenantRuntimeConnectionInfo
                {
                    Name = ConnectionStrings.DefaultConnectionStringName,
                    ConnectionString = "Data Source=default.db"
                }
            }
        };

        var resolved = snapshot.GetConnectionOrDefault("UnknownConnection");

        resolved.Name.ShouldBe(ConnectionStrings.DefaultConnectionStringName);
        resolved.ConnectionString.ShouldBe("Data Source=default.db");
    }

    private class DefaultEntity : IEntity<Guid>
    {
        public Guid Id { get; set; }

        public object[] GetKeys()
        {
            return [Id];
        }
    }

    [ConnectionStringName("Audit")]
    private class AuditEntity : IEntity<Guid>
    {
        public Guid Id { get; set; }

        public object[] GetKeys()
        {
            return [Id];
        }
    }
}
