using System.Text.Json;
using E.ABP.Framework.SqlSugarCore.Abstractions;
using E.ABP.Modules.CmsManagement.Application.Contracts.Dtos;
using E.ABP.Modules.CmsManagement.Application.Contracts.IServices;
using E.ABP.Modules.CmsManagement.Domain.Models;
using E.ABP.Modules.CmsManagement.Domain.Shared.Cms;
using E.ABP.Modules.CmsManagement.Domain.Shared.Enums;
using Microsoft.AspNetCore.Mvc;
using SqlSugar;
using Volo.Abp;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;
using Volo.Abp.Caching;
using Volo.Abp.MultiTenancy;

namespace E.ABP.Modules.CmsManagement.Application.Services;

public partial class CmsManagementService : ApplicationService, ICmsManagementService
{
    private readonly ISqlSugarDbContext _dbContext;
    private readonly ICurrentTenant _currentTenant;
    private readonly IDistributedCache<E.ABP.Modules.CmsManagement.Domain.Shared.Caches.CmsTemplateCacheItem, E.ABP.Modules.CmsManagement.Domain.Shared.Caches.CmsTemplateCacheKey> _templateCache;

    public CmsManagementService(
        ISqlSugarDbContext dbContext,
        ICurrentTenant currentTenant,
        IDistributedCache<E.ABP.Modules.CmsManagement.Domain.Shared.Caches.CmsTemplateCacheItem, E.ABP.Modules.CmsManagement.Domain.Shared.Caches.CmsTemplateCacheKey> templateCache)
    {
        _dbContext = dbContext;
        _currentTenant = currentTenant;
        _templateCache = templateCache;
    }

    [HttpGet]
    [Route("cms-management/categories")]
    public async Task<PagedResultDto<CmsCategoryDto>> GetCategoryListAsync(CmsQueryInput input)
    {
        var query = CurrentTenantQuery<CmsCategory>()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), x => x.Name.Contains(input.Keyword!) || x.Slug.Contains(input.Keyword!))
            .WhereIF(!string.IsNullOrWhiteSpace(input.EntityType), x => x.EntityType == input.EntityType);

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(x => x.Sort)
            .OrderBy(x => x.CreationTime)
            .Skip(GetSkip(input.SkipCount, input.MaxResultCount))
            .Take(GetTake(input.MaxResultCount))
            .ToListAsync();

        return new PagedResultDto<CmsCategoryDto>(total, items.Select(MapToDto).ToList());
    }

    [HttpGet]
    [Route("cms-management/categories/{id}")]
    public async Task<CmsCategoryDto?> GetCategoryAsync(Guid id)
    {
        var entity = await FindEntityAsync<CmsCategory>(id);
        return entity is null ? null : MapToDto(entity);
    }

    [HttpPost]
    [Route("cms-management/categories")]
    public async Task<CmsCategoryDto> CreateCategoryAsync(CmsCategoryUpsertInput input)
    {
        var normalizedEntityType = NormalizeEntityType(input.EntityType);
        await ValidateCategoryAsync(null, normalizedEntityType, input.ParentId, input.Slug);

        var entity = new CmsCategory
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.Id,
            ParentId = input.ParentId,
            Name = RequireText(input.Name, "分类名称"),
            Slug = NormalizeSlug(input.Slug),
            EntityType = normalizedEntityType,
            Description = NormalizeNullable(input.Description),
            Sort = input.Sort,
            IsEnabled = input.IsEnabled,
            CreationTime = DateTime.UtcNow
        };

        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        return MapToDto(entity);
    }

    [HttpPut]
    [Route("cms-management/categories/{id}")]
    public async Task<CmsCategoryDto> UpdateCategoryAsync(Guid id, CmsCategoryUpsertInput input)
    {
        var entity = await RequireEntityAsync<CmsCategory>(id);
        var normalizedEntityType = NormalizeEntityType(input.EntityType);
        await ValidateCategoryAsync(id, normalizedEntityType, input.ParentId, input.Slug);

        entity.ParentId = input.ParentId;
        entity.Name = RequireText(input.Name, "分类名称");
        entity.Slug = NormalizeSlug(input.Slug);
        entity.EntityType = normalizedEntityType;
        entity.Description = NormalizeNullable(input.Description);
        entity.Sort = input.Sort;
        entity.IsEnabled = input.IsEnabled;
        entity.LastModificationTime = DateTime.UtcNow;

        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return MapToDto(entity);
    }

    [HttpDelete]
    [Route("cms-management/categories/{id}")]
    public async Task DeleteCategoryAsync(Guid id)
    {
        var entity = await RequireEntityAsync<CmsCategory>(id);
        var hasChildren = await CurrentTenantQuery<CmsCategory>().AnyAsync(x => x.ParentId == id);
        if (hasChildren)
        {
            throw new UserFriendlyException("当前分类存在子分类，无法删除。");
        }

        var inUse = entity.EntityType switch
        {
            CmsContentTypes.Page => await CurrentTenantQuery<CmsPage>().AnyAsync(x => x.CategoryId == id),
            CmsContentTypes.BlogPost => await CurrentTenantQuery<CmsBlogPost>().AnyAsync(x => x.CategoryId == id),
            _ => false
        };

        if (inUse)
        {
            throw new UserFriendlyException("当前分类已被内容引用，无法删除。");
        }

        await DeleteEntityAsync<CmsCategory>(id);
    }

    [HttpGet]
    [Route("cms-management/pages")]
    public async Task<PagedResultDto<CmsPageDto>> GetPageListAsync(CmsQueryInput input)
    {
        var query = CurrentTenantQuery<CmsPage>()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), x => x.Title.Contains(input.Keyword!) || x.Slug.Contains(input.Keyword!));
        if (input.Status is { } pageStatus)
        {
            query = query.Where(x => x.Status == pageStatus);
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.CreationTime)
            .Skip(GetSkip(input.SkipCount, input.MaxResultCount))
            .Take(GetTake(input.MaxResultCount))
            .ToListAsync();

        return new PagedResultDto<CmsPageDto>(total, await BuildPageDtosAsync(items));
    }

    [HttpGet]
    [Route("cms-management/pages/{id}")]
    public async Task<CmsPageDto?> GetPageAsync(Guid id)
    {
        var entity = await FindEntityAsync<CmsPage>(id);
        if (entity is null)
        {
            return null;
        }

        return (await BuildPageDtosAsync([entity])).Single();
    }

    [HttpPost]
    [Route("cms-management/pages")]
    public async Task<CmsPageDto> CreatePageAsync(CmsPageUpsertInput input)
    {
        await ValidateContentAsync<CmsPage>(null, input, CmsContentTypes.Page);

        var entity = new CmsPage
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.Id,
            CategoryId = input.CategoryId,
            Title = RequireText(input.Title, "页面标题"),
            Slug = NormalizeSlug(input.Slug),
            Content = input.Content.Trim(),
            ContentJson = NormalizeContentJson(input.Content, input.ContentJson),
            Excerpt = NormalizeNullable(input.Excerpt),
            CoverImageUrl = NormalizeNullable(input.CoverImageUrl),
            CreationTime = DateTime.UtcNow
        };

        ApplyStatus(entity, NormalizeStatus(input.Status, input.IsPublished));
        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        await SyncContentRelationsAsync(CmsContentTypes.Page, entity.Id, input.TagIds, input.MediaIds);

        return (await BuildPageDtosAsync([entity])).Single();
    }

    [HttpPut]
    [Route("cms-management/pages/{id}")]
    public async Task<CmsPageDto> UpdatePageAsync(Guid id, CmsPageUpsertInput input)
    {
        var entity = await RequireEntityAsync<CmsPage>(id);
        await ValidateContentAsync<CmsPage>(id, input, CmsContentTypes.Page);

        entity.CategoryId = input.CategoryId;
        entity.Title = RequireText(input.Title, "页面标题");
        entity.Slug = NormalizeSlug(input.Slug);
        entity.Content = input.Content.Trim();
        entity.ContentJson = NormalizeContentJson(input.Content, input.ContentJson);
        entity.Excerpt = NormalizeNullable(input.Excerpt);
        entity.CoverImageUrl = NormalizeNullable(input.CoverImageUrl);
        entity.LastModificationTime = DateTime.UtcNow;
        ApplyStatus(entity, NormalizeStatus(input.Status, input.IsPublished));

        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        await SyncContentRelationsAsync(CmsContentTypes.Page, entity.Id, input.TagIds, input.MediaIds);

        return (await BuildPageDtosAsync([entity])).Single();
    }

    [HttpPost]
    [Route("cms-management/pages/{id}/publish")]
    public async Task<CmsPageDto> PublishPageAsync(Guid id)
    {
        var entity = await RequireEntityAsync<CmsPage>(id);
        ApplyStatus(entity, CmsPublishStatus.Published);
        entity.LastModificationTime = DateTime.UtcNow;
        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return (await BuildPageDtosAsync([entity])).Single();
    }

    [HttpPost]
    [Route("cms-management/pages/{id}/unpublish")]
    public async Task<CmsPageDto> UnpublishPageAsync(Guid id)
    {
        var entity = await RequireEntityAsync<CmsPage>(id);
        ApplyStatus(entity, CmsPublishStatus.Draft);
        entity.LastModificationTime = DateTime.UtcNow;
        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return (await BuildPageDtosAsync([entity])).Single();
    }

    [HttpDelete]
    [Route("cms-management/pages/{id}")]
    public async Task DeletePageAsync(Guid id)
    {
        await DeleteContentRelationsAsync(CmsContentTypes.Page, id);
        await DeleteEntityAsync<CmsPage>(id);
    }

    [HttpGet]
    [Route("cms-management/blogs")]
    public async Task<PagedResultDto<CmsBlogDto>> GetBlogListAsync(CmsQueryInput input)
    {
        var query = CurrentTenantQuery<CmsBlog>()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), x => x.Name.Contains(input.Keyword!) || x.Slug.Contains(input.Keyword!));

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.CreationTime)
            .Skip(GetSkip(input.SkipCount, input.MaxResultCount))
            .Take(GetTake(input.MaxResultCount))
            .ToListAsync();

        return new PagedResultDto<CmsBlogDto>(total, items.Select(MapToDto).ToList());
    }

    [HttpGet]
    [Route("cms-management/blogs/{id}")]
    public async Task<CmsBlogDto?> GetBlogAsync(Guid id)
    {
        var entity = await FindEntityAsync<CmsBlog>(id);
        return entity is null ? null : MapToDto(entity);
    }

    [HttpPost]
    [Route("cms-management/blogs")]
    public async Task<CmsBlogDto> CreateBlogAsync(CmsBlogUpsertInput input)
    {
        await EnsureSlugUniqueAsync<CmsBlog>(null, input.Slug, "博客 Slug");

        var entity = new CmsBlog
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.Id,
            Name = RequireText(input.Name, "博客名称"),
            Slug = NormalizeSlug(input.Slug),
            Description = NormalizeNullable(input.Description),
            IsActive = input.IsActive,
            CreationTime = DateTime.UtcNow
        };

        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        return MapToDto(entity);
    }

    [HttpPut]
    [Route("cms-management/blogs/{id}")]
    public async Task<CmsBlogDto> UpdateBlogAsync(Guid id, CmsBlogUpsertInput input)
    {
        var entity = await RequireEntityAsync<CmsBlog>(id);
        await EnsureSlugUniqueAsync<CmsBlog>(id, input.Slug, "博客 Slug");

        entity.Name = RequireText(input.Name, "博客名称");
        entity.Slug = NormalizeSlug(input.Slug);
        entity.Description = NormalizeNullable(input.Description);
        entity.IsActive = input.IsActive;
        entity.LastModificationTime = DateTime.UtcNow;

        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return MapToDto(entity);
    }

    [HttpDelete]
    [Route("cms-management/blogs/{id}")]
    public async Task DeleteBlogAsync(Guid id)
    {
        var hasPosts = await CurrentTenantQuery<CmsBlogPost>().AnyAsync(x => x.BlogId == id);
        if (hasPosts)
        {
            throw new UserFriendlyException("当前博客下仍存在文章，无法删除。");
        }

        await DeleteEntityAsync<CmsBlog>(id);
    }

    [HttpGet]
    [Route("cms-management/blog-posts")]
    public async Task<PagedResultDto<CmsBlogPostDto>> GetBlogPostListAsync(CmsQueryInput input)
    {
        var query = CurrentTenantQuery<CmsBlogPost>()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), x => x.Title.Contains(input.Keyword!) || x.Slug.Contains(input.Keyword!));
        if (input.Status is { } postStatus)
        {
            query = query.Where(x => x.Status == postStatus);
        }

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.CreationTime)
            .Skip(GetSkip(input.SkipCount, input.MaxResultCount))
            .Take(GetTake(input.MaxResultCount))
            .ToListAsync();

        return new PagedResultDto<CmsBlogPostDto>(total, await BuildBlogPostDtosAsync(items));
    }

    [HttpGet]
    [Route("cms-management/blog-posts/{id}")]
    public async Task<CmsBlogPostDto?> GetBlogPostAsync(Guid id)
    {
        var entity = await FindEntityAsync<CmsBlogPost>(id);
        if (entity is null)
        {
            return null;
        }

        return (await BuildBlogPostDtosAsync([entity])).Single();
    }

    [HttpPost]
    [Route("cms-management/blog-posts")]
    public async Task<CmsBlogPostDto> CreateBlogPostAsync(CmsBlogPostUpsertInput input)
    {
        await ValidateContentAsync<CmsBlogPost>(null, input, CmsContentTypes.BlogPost);
        await EnsureCurrentTenantBlogAsync(input.BlogId);

        var entity = new CmsBlogPost
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.Id,
            BlogId = input.BlogId,
            CategoryId = input.CategoryId,
            Title = RequireText(input.Title, "文章标题"),
            Slug = NormalizeSlug(input.Slug),
            Content = input.Content.Trim(),
            ContentJson = NormalizeContentJson(input.Content, input.ContentJson),
            Excerpt = NormalizeNullable(input.Excerpt),
            CoverImageUrl = NormalizeNullable(input.CoverImageUrl),
            CreationTime = DateTime.UtcNow
        };

        ApplyStatus(entity, NormalizeStatus(input.Status, input.IsPublished));
        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        await SyncContentRelationsAsync(CmsContentTypes.BlogPost, entity.Id, input.TagIds, input.MediaIds);

        return (await BuildBlogPostDtosAsync([entity])).Single();
    }

    [HttpPut]
    [Route("cms-management/blog-posts/{id}")]
    public async Task<CmsBlogPostDto> UpdateBlogPostAsync(Guid id, CmsBlogPostUpsertInput input)
    {
        var entity = await RequireEntityAsync<CmsBlogPost>(id);
        await ValidateContentAsync<CmsBlogPost>(id, input, CmsContentTypes.BlogPost);
        await EnsureCurrentTenantBlogAsync(input.BlogId);

        entity.BlogId = input.BlogId;
        entity.CategoryId = input.CategoryId;
        entity.Title = RequireText(input.Title, "文章标题");
        entity.Slug = NormalizeSlug(input.Slug);
        entity.Content = input.Content.Trim();
        entity.ContentJson = NormalizeContentJson(input.Content, input.ContentJson);
        entity.Excerpt = NormalizeNullable(input.Excerpt);
        entity.CoverImageUrl = NormalizeNullable(input.CoverImageUrl);
        entity.LastModificationTime = DateTime.UtcNow;
        ApplyStatus(entity, NormalizeStatus(input.Status, input.IsPublished));

        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        await SyncContentRelationsAsync(CmsContentTypes.BlogPost, entity.Id, input.TagIds, input.MediaIds);

        return (await BuildBlogPostDtosAsync([entity])).Single();
    }

    [HttpPost]
    [Route("cms-management/blog-posts/{id}/publish")]
    public async Task<CmsBlogPostDto> PublishBlogPostAsync(Guid id)
    {
        var entity = await RequireEntityAsync<CmsBlogPost>(id);
        ApplyStatus(entity, CmsPublishStatus.Published);
        entity.LastModificationTime = DateTime.UtcNow;
        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return (await BuildBlogPostDtosAsync([entity])).Single();
    }

    [HttpPost]
    [Route("cms-management/blog-posts/{id}/unpublish")]
    public async Task<CmsBlogPostDto> UnpublishBlogPostAsync(Guid id)
    {
        var entity = await RequireEntityAsync<CmsBlogPost>(id);
        ApplyStatus(entity, CmsPublishStatus.Draft);
        entity.LastModificationTime = DateTime.UtcNow;
        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return (await BuildBlogPostDtosAsync([entity])).Single();
    }

    [HttpDelete]
    [Route("cms-management/blog-posts/{id}")]
    public async Task DeleteBlogPostAsync(Guid id)
    {
        await DeleteContentRelationsAsync(CmsContentTypes.BlogPost, id);
        await DeleteEntityAsync<CmsBlogPost>(id);
    }

    [HttpGet]
    [Route("cms-management/menu-items")]
    public async Task<PagedResultDto<CmsMenuItemDto>> GetMenuItemListAsync(CmsQueryInput input)
    {
        var query = CurrentTenantQuery<CmsMenuItem>()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), x => x.Name.Contains(input.Keyword!) || x.Url.Contains(input.Keyword!));

        var total = await query.CountAsync();
        var items = await query
            .OrderBy(x => x.Order)
            .OrderBy(x => x.CreationTime)
            .Skip(GetSkip(input.SkipCount, input.MaxResultCount))
            .Take(GetTake(input.MaxResultCount))
            .ToListAsync();

        return new PagedResultDto<CmsMenuItemDto>(total, items.Select(MapToDto).ToList());
    }

    [HttpGet]
    [Route("cms-management/menu-items/{id}")]
    public async Task<CmsMenuItemDto?> GetMenuItemAsync(Guid id)
    {
        var entity = await FindEntityAsync<CmsMenuItem>(id);
        return entity is null ? null : MapToDto(entity);
    }

    [HttpPost]
    [Route("cms-management/menu-items")]
    public async Task<CmsMenuItemDto> CreateMenuItemAsync(CmsMenuItemUpsertInput input)
    {
        var entity = new CmsMenuItem
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.Id,
            ParentId = input.ParentId,
            Name = RequireText(input.Name, "菜单名称"),
            Url = RequireText(input.Url, "菜单地址"),
            Order = input.Order,
            IsEnabled = input.IsEnabled,
            CreationTime = DateTime.UtcNow
        };

        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        return MapToDto(entity);
    }

    [HttpPut]
    [Route("cms-management/menu-items/{id}")]
    public async Task<CmsMenuItemDto> UpdateMenuItemAsync(Guid id, CmsMenuItemUpsertInput input)
    {
        var entity = await RequireEntityAsync<CmsMenuItem>(id);
        entity.ParentId = input.ParentId;
        entity.Name = RequireText(input.Name, "菜单名称");
        entity.Url = RequireText(input.Url, "菜单地址");
        entity.Order = input.Order;
        entity.IsEnabled = input.IsEnabled;
        entity.LastModificationTime = DateTime.UtcNow;

        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return MapToDto(entity);
    }

    [HttpDelete]
    [Route("cms-management/menu-items/{id}")]
    public Task DeleteMenuItemAsync(Guid id) => DeleteEntityAsync<CmsMenuItem>(id);

    [HttpGet]
    [Route("cms-management/comments")]
    public async Task<PagedResultDto<CmsCommentDto>> GetCommentListAsync(CmsQueryInput input)
    {
        var query = CurrentTenantQuery<CmsComment>()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), x => x.Author.Contains(input.Keyword!) || x.Content.Contains(input.Keyword!));

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.CreationTime)
            .Skip(GetSkip(input.SkipCount, input.MaxResultCount))
            .Take(GetTake(input.MaxResultCount))
            .ToListAsync();

        return new PagedResultDto<CmsCommentDto>(total, items.Select(MapToDto).ToList());
    }

    [HttpGet]
    [Route("cms-management/comments/{id}")]
    public async Task<CmsCommentDto?> GetCommentAsync(Guid id)
    {
        var entity = await FindEntityAsync<CmsComment>(id);
        return entity is null ? null : MapToDto(entity);
    }

    [HttpPost]
    [Route("cms-management/comments")]
    public async Task<CmsCommentDto> CreateCommentAsync(CmsCommentUpsertInput input)
    {
        var entity = new CmsComment
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.Id,
            MemberId = input.MemberId,
            ParentId = input.ParentId,
            EntityType = RequireText(input.EntityType, "实体类型"),
            EntityId = input.EntityId,
            Author = RequireText(input.Author, "作者"),
            Email = string.IsNullOrWhiteSpace(input.Email) ? null : input.Email.Trim(),
            Content = RequireText(input.Content, "评论内容"),
            IsApproved = input.IsApproved,
            CreationTime = DateTime.UtcNow
        };

        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        return MapToDto(entity);
    }

    [HttpPut]
    [Route("cms-management/comments/{id}")]
    public async Task<CmsCommentDto> UpdateCommentAsync(Guid id, CmsCommentUpsertInput input)
    {
        var entity = await RequireEntityAsync<CmsComment>(id);
        entity.MemberId = input.MemberId;
        entity.ParentId = input.ParentId;
        entity.EntityType = RequireText(input.EntityType, "实体类型");
        entity.EntityId = input.EntityId;
        entity.Author = RequireText(input.Author, "作者");
        entity.Email = string.IsNullOrWhiteSpace(input.Email) ? null : input.Email.Trim();
        entity.Content = RequireText(input.Content, "评论内容");
        entity.IsApproved = input.IsApproved;
        entity.LastModificationTime = DateTime.UtcNow;

        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return MapToDto(entity);
    }

    [HttpPost]
    [Route("cms-management/comments/{id}/approve")]
    public Task<CmsCommentDto> ApproveCommentAsync(Guid id) => SetCommentApprovalAsync(id, true);

    [HttpPost]
    [Route("cms-management/comments/{id}/reject")]
    public Task<CmsCommentDto> RejectCommentAsync(Guid id) => SetCommentApprovalAsync(id, false);

    [HttpDelete]
    [Route("cms-management/comments/{id}")]
    public Task DeleteCommentAsync(Guid id) => DeleteEntityAsync<CmsComment>(id);

    [HttpGet]
    [Route("cms-management/tags")]
    public async Task<PagedResultDto<CmsTagDto>> GetTagListAsync(CmsQueryInput input)
    {
        var query = CurrentTenantQuery<CmsTag>()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), x => x.Name.Contains(input.Keyword!) || x.Slug.Contains(input.Keyword!));

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.CreationTime)
            .Skip(GetSkip(input.SkipCount, input.MaxResultCount))
            .Take(GetTake(input.MaxResultCount))
            .ToListAsync();

        return new PagedResultDto<CmsTagDto>(total, items.Select(MapToDto).ToList());
    }

    [HttpGet]
    [Route("cms-management/tags/{id}")]
    public async Task<CmsTagDto?> GetTagAsync(Guid id)
    {
        var entity = await FindEntityAsync<CmsTag>(id);
        return entity is null ? null : MapToDto(entity);
    }

    [HttpPost]
    [Route("cms-management/tags")]
    public async Task<CmsTagDto> CreateTagAsync(CmsTagUpsertInput input)
    {
        await EnsureSlugUniqueAsync<CmsTag>(null, input.Slug, "标签 Slug");

        var entity = new CmsTag
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.Id,
            Name = RequireText(input.Name, "标签名称"),
            Slug = NormalizeSlug(input.Slug),
            CreationTime = DateTime.UtcNow
        };

        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        return MapToDto(entity);
    }

    [HttpPut]
    [Route("cms-management/tags/{id}")]
    public async Task<CmsTagDto> UpdateTagAsync(Guid id, CmsTagUpsertInput input)
    {
        var entity = await RequireEntityAsync<CmsTag>(id);
        await EnsureSlugUniqueAsync<CmsTag>(id, input.Slug, "标签 Slug");

        entity.Name = RequireText(input.Name, "标签名称");
        entity.Slug = NormalizeSlug(input.Slug);
        entity.LastModificationTime = DateTime.UtcNow;

        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return MapToDto(entity);
    }

    [HttpDelete]
    [Route("cms-management/tags/{id}")]
    public async Task DeleteTagAsync(Guid id)
    {
        await DeleteRelationByForeignKeyAsync<CmsContentTagRef>("TagId", id);
        await DeleteEntityAsync<CmsTag>(id);
    }

    [HttpGet]
    [Route("cms-management/media")]
    public async Task<PagedResultDto<CmsMediaDescriptorDto>> GetMediaListAsync(CmsQueryInput input)
    {
        var query = CurrentTenantQuery<CmsMediaDescriptor>()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), x => x.FileName.Contains(input.Keyword!) || x.BlobName.Contains(input.Keyword!));

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.CreationTime)
            .Skip(GetSkip(input.SkipCount, input.MaxResultCount))
            .Take(GetTake(input.MaxResultCount))
            .ToListAsync();

        return new PagedResultDto<CmsMediaDescriptorDto>(total, items.Select(MapToDto).ToList());
    }

    [HttpGet]
    [Route("cms-management/media/{id}")]
    public async Task<CmsMediaDescriptorDto?> GetMediaAsync(Guid id)
    {
        var entity = await FindEntityAsync<CmsMediaDescriptor>(id);
        return entity is null ? null : MapToDto(entity);
    }

    [HttpPost]
    [Route("cms-management/media")]
    public async Task<CmsMediaDescriptorDto> CreateMediaAsync(CmsMediaDescriptorUpsertInput input)
    {
        var entity = new CmsMediaDescriptor
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.Id,
            FileName = RequireText(input.FileName, "文件名"),
            BlobName = RequireText(input.BlobName, "对象名"),
            MimeType = RequireText(input.MimeType, "文件类型"),
            Size = input.Size,
            CreationTime = DateTime.UtcNow
        };

        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        return MapToDto(entity);
    }

    [HttpPut]
    [Route("cms-management/media/{id}")]
    public async Task<CmsMediaDescriptorDto> UpdateMediaAsync(Guid id, CmsMediaDescriptorUpsertInput input)
    {
        var entity = await RequireEntityAsync<CmsMediaDescriptor>(id);
        entity.FileName = RequireText(input.FileName, "文件名");
        entity.BlobName = RequireText(input.BlobName, "对象名");
        entity.MimeType = RequireText(input.MimeType, "文件类型");
        entity.Size = input.Size;
        entity.LastModificationTime = DateTime.UtcNow;

        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return MapToDto(entity);
    }

    [HttpDelete]
    [Route("cms-management/media/{id}")]
    public async Task DeleteMediaAsync(Guid id)
    {
        await DeleteRelationByForeignKeyAsync<CmsContentMediaRef>("MediaId", id);
        await DeleteEntityAsync<CmsMediaDescriptor>(id);
    }

    private ISugarQueryable<TEntity> CurrentTenantQuery<TEntity>() where TEntity : class, new()
    {
        var query = _dbContext.SqlSugarClient.Queryable<TEntity>();
        return ApplyCurrentTenantFilter(query);
    }

    private ISugarQueryable<TEntity> ApplyCurrentTenantFilter<TEntity>(ISugarQueryable<TEntity> query)
        where TEntity : class, new()
    {
        return _currentTenant.Id.HasValue
            ? query.Where("TenantId=@tenantId", new { tenantId = _currentTenant.Id })
            : query.Where("TenantId is null");
    }

    private async Task<TEntity?> FindEntityAsync<TEntity>(Guid id) where TEntity : class, new()
    {
        return await ApplyCurrentTenantFilter(_dbContext.SqlSugarClient.Queryable<TEntity>().Where("Id=@id", new { id }))
            .FirstAsync();
    }

    private async Task<TEntity> RequireEntityAsync<TEntity>(Guid id) where TEntity : class, new()
    {
        var entity = await FindEntityAsync<TEntity>(id);
        if (entity is null)
        {
            throw new UserFriendlyException($"Cms entity not found: {typeof(TEntity).Name}:{id}");
        }

        return entity;
    }

    private Task DeleteEntityAsync<TEntity>(Guid id) where TEntity : class, new()
    {
        var delete = _dbContext.SqlSugarClient.Deleteable<TEntity>().Where("Id=@id", new { id });
        return (_currentTenant.Id.HasValue
            ? delete.Where("TenantId=@tenantId", new { tenantId = _currentTenant.Id })
            : delete.Where("TenantId is null")).ExecuteCommandAsync();
    }

    private async Task DeleteRelationByForeignKeyAsync<TEntity>(string foreignKeyColumn, Guid foreignId)
        where TEntity : class, new()
    {
        var delete = _dbContext.SqlSugarClient.Deleteable<TEntity>().Where($"{foreignKeyColumn}=@foreignId", new { foreignId });
        await (_currentTenant.Id.HasValue
            ? delete.Where("TenantId=@tenantId", new { tenantId = _currentTenant.Id })
            : delete.Where("TenantId is null")).ExecuteCommandAsync();
    }

    private async Task ValidateCategoryAsync(Guid? categoryId, string entityType, Guid? parentId, string slug)
    {
        if (parentId == categoryId && parentId.HasValue)
        {
            throw new UserFriendlyException("分类不能将自己设置为父分类。");
        }

        if (parentId.HasValue)
        {
            var parent = await RequireEntityAsync<CmsCategory>(parentId.Value);
            if (!string.Equals(parent.EntityType, entityType, StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException("父分类和当前分类的实体类型必须一致。");
            }
        }

        await EnsureSlugUniqueAsync<CmsCategory>(categoryId, slug, "分类 Slug");
    }

    private async Task ValidateContentAsync<TEntity>(Guid? id, CmsContentUpsertInput input, string contentType)
        where TEntity : class, new()
    {
        if (string.IsNullOrWhiteSpace(input.Content))
        {
            throw new UserFriendlyException("内容不能为空。");
        }

        await EnsureSlugUniqueAsync<TEntity>(id, input.Slug, "内容 Slug");

        if (input.CategoryId.HasValue)
        {
            var category = await RequireEntityAsync<CmsCategory>(input.CategoryId.Value);
            if (!string.Equals(category.EntityType, contentType, StringComparison.OrdinalIgnoreCase))
            {
                throw new UserFriendlyException("分类类型与内容类型不匹配。");
            }
        }

        await EnsureTagIdsAsync(input.TagIds);
        await EnsureMediaIdsAsync(input.MediaIds);
    }

    private async Task EnsureSlugUniqueAsync<TEntity>(Guid? ignoreId, string slug, string fieldName)
        where TEntity : class, new()
    {
        var normalizedSlug = NormalizeSlug(slug);
        var query = ApplyCurrentTenantFilter(_dbContext.SqlSugarClient.Queryable<TEntity>().Where("Slug=@slug", new { slug = normalizedSlug }));
        if (ignoreId.HasValue)
        {
            query = query.Where("Id<>@id", new { id = ignoreId.Value });
        }

        if (await query.AnyAsync())
        {
            throw new UserFriendlyException($"{fieldName} 已存在，请使用其它值。");
        }
    }

    private async Task EnsureCurrentTenantBlogAsync(Guid blogId)
    {
        var exists = await CurrentTenantQuery<CmsBlog>().AnyAsync(x => x.Id == blogId && x.IsActive);
        if (!exists)
        {
            throw new UserFriendlyException("博客不存在或未启用。");
        }
    }

    private async Task EnsureTagIdsAsync(IEnumerable<Guid>? tagIds)
    {
        var distinctIds = tagIds?.Where(x => x != Guid.Empty).Distinct().ToArray() ?? [];
        if (distinctIds.Length == 0)
        {
            return;
        }

        var count = await CurrentTenantQuery<CmsTag>().CountAsync(x => distinctIds.Contains(x.Id));
        if (count != distinctIds.Length)
        {
            throw new UserFriendlyException("存在无效的标签关联。");
        }
    }

    private async Task EnsureMediaIdsAsync(IEnumerable<Guid>? mediaIds)
    {
        var distinctIds = mediaIds?.Where(x => x != Guid.Empty).Distinct().ToArray() ?? [];
        if (distinctIds.Length == 0)
        {
            return;
        }

        var count = await CurrentTenantQuery<CmsMediaDescriptor>().CountAsync(x => distinctIds.Contains(x.Id));
        if (count != distinctIds.Length)
        {
            throw new UserFriendlyException("存在无效的媒体关联。");
        }
    }

    private async Task SyncContentRelationsAsync(string contentType, Guid contentId, IEnumerable<Guid>? tagIds, IEnumerable<Guid>? mediaIds)
    {
        var normalizedTagIds = tagIds?.Where(x => x != Guid.Empty).Distinct().ToArray() ?? [];
        var normalizedMediaIds = mediaIds?.Where(x => x != Guid.Empty).Distinct().ToArray() ?? [];

        await _dbContext.SqlSugarClient.Deleteable<CmsContentTagRef>()
            .Where(x => x.ContentType == contentType && x.ContentId == contentId && x.TenantId == _currentTenant.Id)
            .ExecuteCommandAsync();
        if (normalizedTagIds.Length > 0)
        {
            await _dbContext.SqlSugarClient.Insertable(normalizedTagIds.Select(tagId => new CmsContentTagRef
            {
                Id = Guid.NewGuid(),
                TenantId = _currentTenant.Id,
                ContentType = contentType,
                ContentId = contentId,
                TagId = tagId,
                CreationTime = DateTime.UtcNow
            }).ToList()).ExecuteCommandAsync();
        }

        await _dbContext.SqlSugarClient.Deleteable<CmsContentMediaRef>()
            .Where(x => x.ContentType == contentType && x.ContentId == contentId && x.TenantId == _currentTenant.Id)
            .ExecuteCommandAsync();
        if (normalizedMediaIds.Length > 0)
        {
            await _dbContext.SqlSugarClient.Insertable(normalizedMediaIds.Select((mediaId, index) => new CmsContentMediaRef
            {
                Id = Guid.NewGuid(),
                TenantId = _currentTenant.Id,
                ContentType = contentType,
                ContentId = contentId,
                MediaId = mediaId,
                Sort = index,
                CreationTime = DateTime.UtcNow
            }).ToList()).ExecuteCommandAsync();
        }
    }

    private async Task DeleteContentRelationsAsync(string contentType, Guid contentId)
    {
        await _dbContext.SqlSugarClient.Deleteable<CmsContentTagRef>()
            .Where(x => x.ContentType == contentType && x.ContentId == contentId && x.TenantId == _currentTenant.Id)
            .ExecuteCommandAsync();
        await _dbContext.SqlSugarClient.Deleteable<CmsContentMediaRef>()
            .Where(x => x.ContentType == contentType && x.ContentId == contentId && x.TenantId == _currentTenant.Id)
            .ExecuteCommandAsync();
    }

    private async Task<List<CmsPageDto>> BuildPageDtosAsync(IReadOnlyCollection<CmsPage> items)
    {
        if (items.Count == 0)
        {
            return [];
        }

        var categoryLookup = await GetCategoryLookupAsync(items.Select(x => x.CategoryId));
        var relationLookup = await GetRelationLookupAsync(CmsContentTypes.Page, items.Select(x => x.Id).ToArray());

        return items.Select(item => MapToDto(item, categoryLookup, relationLookup)).ToList();
    }

    private async Task<List<CmsBlogPostDto>> BuildBlogPostDtosAsync(IReadOnlyCollection<CmsBlogPost> items)
    {
        if (items.Count == 0)
        {
            return [];
        }

        var categoryLookup = await GetCategoryLookupAsync(items.Select(x => x.CategoryId));
        var relationLookup = await GetRelationLookupAsync(CmsContentTypes.BlogPost, items.Select(x => x.Id).ToArray());
        var blogIds = items.Select(x => x.BlogId).Distinct().ToArray();
        var blogs = await CurrentTenantQuery<CmsBlog>().Where(x => blogIds.Contains(x.Id)).ToListAsync();
        var blogLookup = blogs.ToDictionary(x => x.Id, x => x.Name);

        return items.Select(item => MapToDto(item, categoryLookup, relationLookup, blogLookup)).ToList();
    }

    private async Task<Dictionary<Guid, CmsCategory>> GetCategoryLookupAsync(IEnumerable<Guid?> categoryIds)
    {
        var ids = categoryIds.Where(x => x.HasValue).Select(x => x!.Value).Distinct().ToArray();
        if (ids.Length == 0)
        {
            return [];
        }

        var categories = await CurrentTenantQuery<CmsCategory>().Where(x => ids.Contains(x.Id)).ToListAsync();
        return categories.ToDictionary(x => x.Id, x => x);
    }

    private async Task<ContentRelationLookup> GetRelationLookupAsync(string contentType, IReadOnlyCollection<Guid> contentIds)
    {
        if (contentIds.Count == 0)
        {
            return new ContentRelationLookup();
        }

        var tagRefs = await CurrentTenantQuery<CmsContentTagRef>()
            .Where(x => x.ContentType == contentType && contentIds.Contains(x.ContentId))
            .ToListAsync();
        var mediaRefs = await CurrentTenantQuery<CmsContentMediaRef>()
            .Where(x => x.ContentType == contentType && contentIds.Contains(x.ContentId))
            .OrderBy(x => x.Sort)
            .ToListAsync();

        return new ContentRelationLookup
        {
            TagIdsByContent = tagRefs
                .GroupBy(x => x.ContentId)
                .ToDictionary(x => x.Key, x => x.Select(y => y.TagId).ToList()),
            MediaIdsByContent = mediaRefs
                .GroupBy(x => x.ContentId)
                .ToDictionary(x => x.Key, x => x.Select(y => y.MediaId).ToList())
        };
    }

    private static CmsCategoryDto MapToDto(CmsCategory entity)
    {
        return new CmsCategoryDto
        {
            Id = entity.Id,
            ParentId = entity.ParentId,
            Name = entity.Name,
            Slug = entity.Slug,
            EntityType = entity.EntityType,
            Description = entity.Description,
            Sort = entity.Sort,
            IsEnabled = entity.IsEnabled,
            CreationTime = entity.CreationTime,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private static CmsPageDto MapToDto(
        CmsPage entity,
        IReadOnlyDictionary<Guid, CmsCategory> categoryLookup,
        ContentRelationLookup relationLookup)
    {
        return new CmsPageDto
        {
            Id = entity.Id,
            CategoryId = entity.CategoryId,
            CategoryName = entity.CategoryId.HasValue && categoryLookup.TryGetValue(entity.CategoryId.Value, out var category)
                ? category.Name
                : null,
            Title = entity.Title,
            Slug = entity.Slug,
            Content = entity.Content,
            ContentJson = entity.ContentJson,
            Excerpt = entity.Excerpt,
            CoverImageUrl = entity.CoverImageUrl,
            Status = entity.Status,
            IsPublished = entity.IsPublished,
            PublishedTime = entity.PublishedTime,
            CreationTime = entity.CreationTime,
            LastModificationTime = entity.LastModificationTime,
            TagIds = relationLookup.TagIdsByContent.TryGetValue(entity.Id, out var tagIds) ? tagIds : [],
            MediaIds = relationLookup.MediaIdsByContent.TryGetValue(entity.Id, out var mediaIds) ? mediaIds : []
        };
    }

    private static CmsBlogDto MapToDto(CmsBlog entity)
    {
        return new CmsBlogDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Slug = entity.Slug,
            Description = entity.Description,
            IsActive = entity.IsActive,
            CreationTime = entity.CreationTime,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private static CmsBlogPostDto MapToDto(
        CmsBlogPost entity,
        IReadOnlyDictionary<Guid, CmsCategory> categoryLookup,
        ContentRelationLookup relationLookup,
        IReadOnlyDictionary<Guid, string> blogLookup)
    {
        return new CmsBlogPostDto
        {
            Id = entity.Id,
            BlogId = entity.BlogId,
            BlogName = blogLookup.TryGetValue(entity.BlogId, out var blogName) ? blogName : null,
            CategoryId = entity.CategoryId,
            CategoryName = entity.CategoryId.HasValue && categoryLookup.TryGetValue(entity.CategoryId.Value, out var category)
                ? category.Name
                : null,
            Title = entity.Title,
            Slug = entity.Slug,
            Content = entity.Content,
            ContentJson = entity.ContentJson,
            Excerpt = entity.Excerpt,
            CoverImageUrl = entity.CoverImageUrl,
            Status = entity.Status,
            IsPublished = entity.IsPublished,
            PublishedTime = entity.PublishedTime,
            CreationTime = entity.CreationTime,
            LastModificationTime = entity.LastModificationTime,
            TagIds = relationLookup.TagIdsByContent.TryGetValue(entity.Id, out var tagIds) ? tagIds : [],
            MediaIds = relationLookup.MediaIdsByContent.TryGetValue(entity.Id, out var mediaIds) ? mediaIds : []
        };
    }

    private static CmsMenuItemDto MapToDto(CmsMenuItem entity)
    {
        return new CmsMenuItemDto
        {
            Id = entity.Id,
            ParentId = entity.ParentId,
            Name = entity.Name,
            Url = entity.Url,
            Order = entity.Order,
            IsEnabled = entity.IsEnabled,
            CreationTime = entity.CreationTime,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private async Task<CmsCommentDto> SetCommentApprovalAsync(Guid id, bool isApproved)
    {
        var entity = await RequireEntityAsync<CmsComment>(id);
        entity.IsApproved = isApproved;
        entity.LastModificationTime = DateTime.UtcNow;
        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return MapToDto(entity);
    }

    private static CmsCommentDto MapToDto(CmsComment entity)
    {
        return new CmsCommentDto
        {
            Id = entity.Id,
            MemberId = entity.MemberId,
            ParentId = entity.ParentId,
            EntityType = entity.EntityType,
            EntityId = entity.EntityId,
            Author = entity.Author,
            Email = entity.Email,
            Content = entity.Content,
            IsApproved = entity.IsApproved,
            CreationTime = entity.CreationTime,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private static CmsTagDto MapToDto(CmsTag entity)
    {
        return new CmsTagDto
        {
            Id = entity.Id,
            Name = entity.Name,
            Slug = entity.Slug,
            CreationTime = entity.CreationTime,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private static CmsMediaDescriptorDto MapToDto(CmsMediaDescriptor entity)
    {
        return new CmsMediaDescriptorDto
        {
            Id = entity.Id,
            FileName = entity.FileName,
            BlobName = entity.BlobName,
            MimeType = entity.MimeType,
            Size = entity.Size,
            CreationTime = entity.CreationTime,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private static void ApplyStatus(CmsPage entity, CmsPublishStatus status)
    {
        entity.Status = status;
        entity.IsPublished = status == CmsPublishStatus.Published;
        entity.PublishedTime = status switch
        {
            CmsPublishStatus.Published => entity.PublishedTime ?? DateTime.UtcNow,
            CmsPublishStatus.Draft => null,
            _ => entity.PublishedTime
        };
    }

    private static void ApplyStatus(CmsBlogPost entity, CmsPublishStatus status)
    {
        entity.Status = status;
        entity.IsPublished = status == CmsPublishStatus.Published;
        entity.PublishedTime = status switch
        {
            CmsPublishStatus.Published => entity.PublishedTime ?? DateTime.UtcNow,
            CmsPublishStatus.Draft => null,
            _ => entity.PublishedTime
        };
    }

    private static CmsPublishStatus NormalizeStatus(CmsPublishStatus? status, bool isPublished)
    {
        return status ?? (isPublished ? CmsPublishStatus.Published : CmsPublishStatus.Draft);
    }

    private static string RequireText(string value, string fieldName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new UserFriendlyException($"{fieldName}不能为空。");
        }

        return value.Trim();
    }

    private static string NormalizeSlug(string value)
    {
        return RequireText(value, "Slug");
    }

    private static string NormalizeEntityType(string value)
    {
        var normalized = RequireText(value, "实体类型").ToLowerInvariant();
        if (!CmsContentTypes.All.Contains(normalized, StringComparer.Ordinal))
        {
            throw new UserFriendlyException("不支持的实体类型。");
        }

        return normalized;
    }

    private static string? NormalizeNullable(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static string NormalizeContentJson(string content, string? contentJson)
    {
        if (!string.IsNullOrWhiteSpace(contentJson))
        {
            return contentJson.Trim();
        }

        return JsonSerializer.Serialize(new
        {
            type = "html",
            html = content.Trim()
        });
    }

    private static int GetSkip(int skipCount, int maxResultCount)
    {
        if (skipCount <= 1)
        {
            return 0;
        }

        return (skipCount - 1) * GetTake(maxResultCount);
    }

    private static int GetTake(int maxResultCount)
    {
        return maxResultCount <= 0 ? 10 : Math.Min(maxResultCount, 200);
    }

    private sealed class ContentRelationLookup
    {
        public Dictionary<Guid, List<Guid>> TagIdsByContent { get; init; } = [];

        public Dictionary<Guid, List<Guid>> MediaIdsByContent { get; init; } = [];
    }
}
