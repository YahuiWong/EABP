using System.Reflection;
using NSubstitute;
using Shouldly;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Modules.AdminManagement.SqlSugarCore.DataSeeds;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.Admin.Domain.Shared.Authorization;
using Volo.Abp.Guids;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class AdminPermissionMenuSeedAlignmentTests
{
    [Fact]
    public void MenuSeed_Should_Contain_All_AdminPermissionCodes()
    {
        var repository = Substitute.For<ISqlSugarRepository<SysMenuAggregateRoot>>();
        var guidGenerator = Substitute.For<IGuidGenerator>();
        guidGenerator.Create().Returns(_ => Guid.NewGuid());

        var seed = new MenuPureDataSeed(repository, guidGenerator);
        var data = seed.GetSeedData();
        var seededPermissionCodes = data
            .Where(x => !string.IsNullOrWhiteSpace(x.PermissionCode))
            .Select(x => x.PermissionCode!)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        var expectedPermissionCodes = GetAdminPermissionCodes();
        var missing = expectedPermissionCodes
            .Where(code => !seededPermissionCodes.Contains(code))
            .OrderBy(x => x, StringComparer.OrdinalIgnoreCase)
            .ToList();

        missing.ShouldBeEmpty();
    }

    private static IReadOnlyCollection<string> GetAdminPermissionCodes()
    {
        var output = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var nestedType in typeof(AdminPermissionCodes).GetNestedTypes(BindingFlags.Public))
        {
            foreach (var field in nestedType.GetFields(BindingFlags.Public | BindingFlags.Static))
            {
                if (!field.IsLiteral || field.IsInitOnly || field.FieldType != typeof(string))
                {
                    continue;
                }

                if (field.GetRawConstantValue() is string code && !string.IsNullOrWhiteSpace(code))
                {
                    output.Add(code);
                }
            }
        }

        return output;
    }
}
