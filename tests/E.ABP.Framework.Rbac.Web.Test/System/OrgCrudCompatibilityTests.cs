using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Dept;
using E.ABP.Framework.Rbac.Application.Contracts.Dtos.Post;
using E.ABP.Framework.Rbac.Application.Contracts.IServices;
using E.ABP.Framework.Rbac.Domain.Entities;
using E.ABP.Framework.Rbac.Domain.Repositories;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using Shouldly;
using Xunit;

namespace E.ABP.Framework.Rbac.Test.System;

public class OrgCrudCompatibilityTests : EABPrameworkRbacTestWebBase
{
    private readonly IPostService _postService;
    private readonly IDeptService _deptService;
    private readonly ISqlSugarRepository<SysPostAggregateRoot, Guid> _postRepository;
    private readonly IDeptRepository _deptRepository;

    public OrgCrudCompatibilityTests()
    {
        _postService = GetRequiredService<IPostService>();
        _deptService = GetRequiredService<IDeptService>();
        _postRepository = GetRequiredService<ISqlSugarRepository<SysPostAggregateRoot, Guid>>();
        _deptRepository = GetRequiredService<IDeptRepository>();
    }

    [Fact]
    public async Task Post_Delete_Should_Mark_SoftDeleted_And_Disappear_From_List()
    {
        var name = $"Post-{Guid.NewGuid():N}";
        var created = await _postService.CreateAsync(new PostCreateInputVo
        {
            PostName = name,
            PostCode = name,
            State = true,
            Remark = "crud"
        });

        var beforeDelete = await _postService.GetListAsync(new PostGetListInputVo
        {
            PostName = name,
            SkipCount = 0,
            MaxResultCount = 20
        });
        beforeDelete.Items.Any(x => x.Id == created.Id).ShouldBeTrue();

        await _postService.DeleteAsync(new List<Guid> { created.Id });

        var deleted = await _postRepository._DbQueryable.FirstAsync(x => x.Id == created.Id);
        deleted.ShouldNotBeNull();
        deleted.IsDeleted.ShouldBeTrue();

        var afterDelete = await _postService.GetListAsync(new PostGetListInputVo
        {
            PostName = name,
            SkipCount = 0,
            MaxResultCount = 20
        });
        afterDelete.Items.Any(x => x.Id == created.Id).ShouldBeFalse();
    }

    [Fact]
    public async Task Dept_Delete_Should_Mark_SoftDeleted_And_Disappear_From_List()
    {
        var code = $"Dept-{Guid.NewGuid():N}";
        var created = await _deptService.CreateAsync(new DeptCreateInputVo
        {
            DeptName = code,
            DeptCode = code,
            ParentId = Guid.Empty,
            State = true
        });

        var beforeDelete = await _deptService.GetListAsync(new DeptGetListInputVo
        {
            DeptName = code,
            SkipCount = 0,
            MaxResultCount = 20
        });
        beforeDelete.Items.Any(x => x.Id == created.Id).ShouldBeTrue();

        await _deptService.DeleteAsync(new List<Guid> { created.Id });

        var deleted = await _deptRepository._DbQueryable.FirstAsync(x => x.Id == created.Id);
        deleted.ShouldNotBeNull();
        deleted.IsDeleted.ShouldBeTrue();

        var afterDelete = await _deptService.GetListAsync(new DeptGetListInputVo
        {
            DeptName = code,
            SkipCount = 0,
            MaxResultCount = 20
        });
        afterDelete.Items.Any(x => x.Id == created.Id).ShouldBeFalse();
    }
}
