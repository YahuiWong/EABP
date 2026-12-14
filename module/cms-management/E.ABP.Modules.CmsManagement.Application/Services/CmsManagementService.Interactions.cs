using System.Text.RegularExpressions;
using E.ABP.Modules.CmsManagement.Application.Contracts.Dtos;
using E.ABP.Modules.CmsManagement.Domain.Models;
using E.ABP.Modules.CmsManagement.Domain.Shared.Cms;
using Microsoft.AspNetCore.Mvc;
using Volo.Abp;
using Volo.Abp.Application.Dtos;

namespace E.ABP.Modules.CmsManagement.Application.Services;

public partial class CmsManagementService
{
    [HttpGet]
    [Route("cms-management/members")]
    public async Task<PagedResultDto<CmsMemberDto>> GetMemberListAsync(CmsQueryInput input)
    {
        var query = CurrentTenantQuery<CmsMember>()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), x => x.DisplayName.Contains(input.Keyword!) || x.Email.Contains(input.Keyword!));

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.LastInteractionTime)
            .OrderByDescending(x => x.CreationTime)
            .Skip(GetSkip(input.SkipCount, input.MaxResultCount))
            .Take(GetTake(input.MaxResultCount))
            .ToListAsync();

        return new PagedResultDto<CmsMemberDto>(total, items.Select(MapToDto).ToList());
    }

    [HttpGet]
    [Route("cms-management/members/{id}")]
    public async Task<CmsMemberDto?> GetMemberAsync(Guid id)
    {
        var entity = await FindEntityAsync<CmsMember>(id);
        return entity is null ? null : MapToDto(entity);
    }

    [HttpPost]
    [Route("cms-management/members")]
    public async Task<CmsMemberDto> CreateMemberAsync(CmsMemberUpsertInput input)
    {
        var normalizedEmail = NormalizeEmail(input.Email);
        await EnsureMemberEmailUniqueAsync(null, normalizedEmail);

        var entity = new CmsMember
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.Id,
            DisplayName = RequireText(input.DisplayName, "显示名称"),
            Email = normalizedEmail,
            IsActive = input.IsActive,
            CreationTime = DateTime.UtcNow
        };

        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        return MapToDto(entity);
    }

    [HttpPut]
    [Route("cms-management/members/{id}")]
    public async Task<CmsMemberDto> UpdateMemberAsync(Guid id, CmsMemberUpsertInput input)
    {
        var entity = await RequireEntityAsync<CmsMember>(id);
        var normalizedEmail = NormalizeEmail(input.Email);
        await EnsureMemberEmailUniqueAsync(id, normalizedEmail);

        entity.DisplayName = RequireText(input.DisplayName, "显示名称");
        entity.Email = normalizedEmail;
        entity.IsActive = input.IsActive;
        entity.LastModificationTime = DateTime.UtcNow;

        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return MapToDto(entity);
    }

    [HttpDelete]
    [Route("cms-management/members/{id}")]
    public Task DeleteMemberAsync(Guid id) => DeleteEntityAsync<CmsMember>(id);

    [HttpGet]
    [Route("cms-management/ratings")]
    public async Task<PagedResultDto<CmsRatingDto>> GetRatingListAsync(CmsQueryInput input)
    {
        var query = CurrentTenantQuery<CmsRating>()
            .WhereIF(!string.IsNullOrWhiteSpace(input.Keyword), x => x.EntityType.Contains(input.Keyword!));

        var total = await query.CountAsync();
        var items = await query
            .OrderByDescending(x => x.CreationTime)
            .Skip(GetSkip(input.SkipCount, input.MaxResultCount))
            .Take(GetTake(input.MaxResultCount))
            .ToListAsync();

        return new PagedResultDto<CmsRatingDto>(total, items.Select(MapToDto).ToList());
    }

    [HttpGet]
    [Route("cms-management/ratings/{id}")]
    public async Task<CmsRatingDto?> GetRatingAsync(Guid id)
    {
        var entity = await FindEntityAsync<CmsRating>(id);
        return entity is null ? null : MapToDto(entity);
    }

    [HttpPut]
    [Route("cms-management/ratings/{id}")]
    public async Task<CmsRatingDto> UpdateRatingAsync(Guid id, CmsRatingUpsertInput input)
    {
        var entity = await RequireEntityAsync<CmsRating>(id);
        entity.MemberId = input.MemberId;
        entity.EntityType = NormalizeEntityType(input.EntityType);
        entity.EntityId = input.EntityId;
        entity.Score = NormalizeRatingScore(input.Score);
        entity.LastModificationTime = DateTime.UtcNow;

        await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        return MapToDto(entity);
    }

    [HttpDelete]
    [Route("cms-management/ratings/{id}")]
    public Task DeleteRatingAsync(Guid id) => DeleteEntityAsync<CmsRating>(id);

    [HttpPost]
    [Route("cms-management/site/members/identify")]
    public async Task<CmsSiteMemberDto> IdentifySiteMemberAsync(CmsSiteMemberIdentifyInput input)
    {
        var member = await IdentifyOrCreateSiteMemberAsync(input.DisplayName, input.Email);
        return MapToSiteDto(member);
    }

    [HttpPost]
    [Route("cms-management/site/comments")]
    public async Task<CmsCommentDto> SubmitSiteCommentAsync(CmsSiteCommentCreateInput input)
    {
        var normalizedEntityType = NormalizeEntityType(input.EntityType);
        var normalizedSlug = NormalizeSlug(input.Slug);
        var member = await IdentifyOrCreateSiteMemberAsync(input.DisplayName, input.Email);
        var (entityId, _, _, _, _, _) = await ResolvePublishedTargetAsync(normalizedEntityType, normalizedSlug);

        var entity = new CmsComment
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.Id,
            MemberId = member.Id,
            EntityType = normalizedEntityType,
            EntityId = entityId,
            Author = member.DisplayName,
            Email = member.Email,
            Content = RequireText(input.Content, "评论内容"),
            IsApproved = false,
            CreationTime = DateTime.UtcNow
        };

        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        await TouchMemberAsync(member, entity.CreationTime);
        return MapToDto(entity);
    }

    [HttpPost]
    [Route("cms-management/site/ratings")]
    public async Task<CmsRatingDto> SubmitSiteRatingAsync(CmsSiteRatingUpsertInput input)
    {
        var normalizedEntityType = NormalizeEntityType(input.EntityType);
        var normalizedSlug = NormalizeSlug(input.Slug);
        var member = await IdentifyOrCreateSiteMemberAsync(input.DisplayName, input.Email);
        var (entityId, _, _, _, _, _) = await ResolvePublishedTargetAsync(normalizedEntityType, normalizedSlug);
        var normalizedScore = NormalizeRatingScore(input.Score);

        var entity = await CurrentTenantQuery<CmsRating>()
            .FirstAsync(x => x.MemberId == member.Id && x.EntityType == normalizedEntityType && x.EntityId == entityId);
        if (entity is null)
        {
            entity = new CmsRating
            {
                Id = Guid.NewGuid(),
                TenantId = _currentTenant.Id,
                MemberId = member.Id,
                EntityType = normalizedEntityType,
                EntityId = entityId,
                Score = normalizedScore,
                CreationTime = DateTime.UtcNow
            };
            await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        }
        else
        {
            entity.Score = normalizedScore;
            entity.LastModificationTime = DateTime.UtcNow;
            await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
        }

        await TouchMemberAsync(member, DateTime.UtcNow);
        return MapToDto(entity);
    }

    [HttpGet]
    [Route("cms-management/site/interactions/{entityType}/by-slug/{**slug}")]
    public async Task<CmsSiteInteractionSummaryDto> GetSiteInteractionSummaryAsync(string entityType, string slug)
    {
        var normalizedEntityType = NormalizeEntityType(entityType);
        var normalizedSlug = NormalizeSlug(slug);
        var (entityId, _, _, _, _, _) = await ResolvePublishedTargetAsync(normalizedEntityType, normalizedSlug);

        var comments = await CurrentTenantQuery<CmsComment>()
            .Where(x => x.EntityType == normalizedEntityType && x.EntityId == entityId && x.IsApproved)
            .OrderByDescending(x => x.CreationTime)
            .Take(20)
            .ToListAsync();
        var ratings = await CurrentTenantQuery<CmsRating>()
            .Where(x => x.EntityType == normalizedEntityType && x.EntityId == entityId)
            .ToListAsync();

        return new CmsSiteInteractionSummaryDto
        {
            EntityType = normalizedEntityType,
            Slug = normalizedSlug,
            CommentCount = comments.Count,
            Comments = comments
                .Select(x => new CmsSiteCommentItemDto
                {
                    Id = x.Id,
                    DisplayName = x.Author,
                    Content = x.Content,
                    CreationTime = x.CreationTime
                })
                .ToList(),
            Rating = new CmsSiteRatingSummaryDto
            {
                AverageScore = ratings.Count == 0 ? 0 : Math.Round(ratings.Average(x => x.Score), 1),
                TotalCount = ratings.Count
            }
        };
    }

    private async Task<CmsMember> IdentifyOrCreateSiteMemberAsync(string displayName, string email)
    {
        var normalizedEmail = NormalizeEmail(email);
        var normalizedDisplayName = RequireText(displayName, "显示名称");
        var entity = await CurrentTenantQuery<CmsMember>().FirstAsync(x => x.Email == normalizedEmail);
        if (entity is not null)
        {
            EnsureMemberIsActive(entity);
            if (!string.Equals(entity.DisplayName, normalizedDisplayName, StringComparison.Ordinal))
            {
                entity.DisplayName = normalizedDisplayName;
                entity.LastModificationTime = DateTime.UtcNow;
                await _dbContext.SqlSugarClient.Updateable(entity).ExecuteCommandAsync();
            }

            return entity;
        }

        entity = new CmsMember
        {
            Id = Guid.NewGuid(),
            TenantId = _currentTenant.Id,
            DisplayName = normalizedDisplayName,
            Email = normalizedEmail,
            IsActive = true,
            CreationTime = DateTime.UtcNow,
            LastInteractionTime = DateTime.UtcNow
        };
        await _dbContext.SqlSugarClient.Insertable(entity).ExecuteCommandAsync();
        return entity;
    }

    private async Task TouchMemberAsync(CmsMember member, DateTime time)
    {
        EnsureMemberIsActive(member);
        member.LastInteractionTime = time;
        member.LastModificationTime = time;
        await _dbContext.SqlSugarClient.Updateable(member).ExecuteCommandAsync();
    }

    private async Task EnsureMemberEmailUniqueAsync(Guid? id, string email)
    {
        var query = CurrentTenantQuery<CmsMember>()
            .Where(x => x.Email == email);
        if (id.HasValue)
        {
            query = query.Where(x => x.Id != id.Value);
        }

        var exists = await query.AnyAsync();
        if (exists)
        {
            throw new UserFriendlyException("会员邮箱已存在。");
        }
    }

    private static void EnsureMemberIsActive(CmsMember member)
    {
        if (!member.IsActive)
        {
            throw new UserFriendlyException("当前会员已被禁用，无法继续站点互动。");
        }
    }

    private async Task<(Guid EntityId, string Title, string Content, string? Excerpt, string? CoverImageUrl, DateTime? PublishedTime)> ResolvePublishedTargetAsync(string entityType, string slug)
    {
        if (string.Equals(entityType, CmsContentTypes.Page, StringComparison.OrdinalIgnoreCase))
        {
            var page = await CurrentTenantQuery<CmsPage>()
                .FirstAsync(x => x.Slug == slug && x.IsPublished);
            if (page is null)
            {
                throw new UserFriendlyException("页面不存在或未发布。");
            }

            return (page.Id, page.Title, page.Content, page.Excerpt, page.CoverImageUrl, page.PublishedTime);
        }

        var post = await CurrentTenantQuery<CmsBlogPost>()
            .FirstAsync(x => x.Slug == slug && x.IsPublished);
        if (post is null)
        {
            throw new UserFriendlyException("文章不存在或未发布。");
        }

        return (post.Id, post.Title, post.Content, post.Excerpt, post.CoverImageUrl, post.PublishedTime);
    }

    private static string NormalizeEmail(string value)
    {
        var normalized = RequireText(value, "邮箱").ToLowerInvariant();
        if (!Regex.IsMatch(normalized, "^[^\\s@]+@[^\\s@]+\\.[^\\s@]+$", RegexOptions.CultureInvariant))
        {
            throw new UserFriendlyException("邮箱格式不正确。");
        }

        return normalized;
    }

    private static int NormalizeRatingScore(int score)
    {
        if (score < 1 || score > 5)
        {
            throw new UserFriendlyException("评分必须在 1 到 5 之间。");
        }

        return score;
    }

    private static CmsMemberDto MapToDto(CmsMember entity)
    {
        return new CmsMemberDto
        {
            Id = entity.Id,
            DisplayName = entity.DisplayName,
            Email = entity.Email,
            IsActive = entity.IsActive,
            CreationTime = entity.CreationTime,
            LastInteractionTime = entity.LastInteractionTime,
            LastModificationTime = entity.LastModificationTime
        };
    }

    private static CmsSiteMemberDto MapToSiteDto(CmsMember entity)
    {
        return new CmsSiteMemberDto
        {
            Id = entity.Id,
            DisplayName = entity.DisplayName,
            Email = entity.Email
        };
    }

    private static CmsRatingDto MapToDto(CmsRating entity)
    {
        return new CmsRatingDto
        {
            Id = entity.Id,
            MemberId = entity.MemberId,
            EntityType = entity.EntityType,
            EntityId = entity.EntityId,
            Score = entity.Score,
            CreationTime = entity.CreationTime,
            LastModificationTime = entity.LastModificationTime
        };
    }
}
