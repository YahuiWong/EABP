using E.ABP.Modules.CmsManagement.Application.Contracts.Dtos;
using Volo.Abp.Application.Dtos;
using Volo.Abp.Application.Services;

namespace E.ABP.Modules.CmsManagement.Application.Contracts.IServices;

public interface ICmsManagementService : IApplicationService, IRemoteService
{
    Task<PagedResultDto<CmsCategoryDto>> GetCategoryListAsync(CmsQueryInput input);

    Task<CmsCategoryDto?> GetCategoryAsync(Guid id);

    Task<CmsCategoryDto> CreateCategoryAsync(CmsCategoryUpsertInput input);

    Task<CmsCategoryDto> UpdateCategoryAsync(Guid id, CmsCategoryUpsertInput input);

    Task DeleteCategoryAsync(Guid id);

    Task<PagedResultDto<CmsPageDto>> GetPageListAsync(CmsQueryInput input);

    Task<CmsPageDto?> GetPageAsync(Guid id);

    Task<CmsPageDto> CreatePageAsync(CmsPageUpsertInput input);

    Task<CmsPageDto> UpdatePageAsync(Guid id, CmsPageUpsertInput input);

    Task<CmsPageDto> PublishPageAsync(Guid id);

    Task<CmsPageDto> UnpublishPageAsync(Guid id);

    Task DeletePageAsync(Guid id);

    Task<PagedResultDto<CmsBlogDto>> GetBlogListAsync(CmsQueryInput input);

    Task<CmsBlogDto?> GetBlogAsync(Guid id);

    Task<CmsBlogDto> CreateBlogAsync(CmsBlogUpsertInput input);

    Task<CmsBlogDto> UpdateBlogAsync(Guid id, CmsBlogUpsertInput input);

    Task DeleteBlogAsync(Guid id);

    Task<PagedResultDto<CmsBlogPostDto>> GetBlogPostListAsync(CmsQueryInput input);

    Task<CmsBlogPostDto?> GetBlogPostAsync(Guid id);

    Task<CmsBlogPostDto> CreateBlogPostAsync(CmsBlogPostUpsertInput input);

    Task<CmsBlogPostDto> UpdateBlogPostAsync(Guid id, CmsBlogPostUpsertInput input);

    Task<CmsBlogPostDto> PublishBlogPostAsync(Guid id);

    Task<CmsBlogPostDto> UnpublishBlogPostAsync(Guid id);

    Task DeleteBlogPostAsync(Guid id);

    Task<PagedResultDto<CmsTemplateDto>> GetTemplateListAsync(CmsQueryInput input);

    Task<CmsTemplateDto?> GetTemplateAsync(Guid id);

    Task<CmsTemplateDto> CreateTemplateAsync(CmsTemplateUpsertInput input);

    Task<CmsTemplateDto> UpdateTemplateAsync(Guid id, CmsTemplateUpsertInput input);

    Task<CmsTemplateRenderResultDto> RenderTemplateAsync(Guid id);

    Task<CmsSitePageRenderDto?> RenderPublishedPageBySlugAsync(string slug);

    Task<CmsSitePageRenderDto?> RenderPublishedBlogPostBySlugAsync(string slug);

    Task<List<CmsSiteRouteDto>> GetPublishedRoutesAsync();

    Task DeleteTemplateAsync(Guid id);

    Task<PagedResultDto<CmsDatasetDto>> GetDatasetListAsync(CmsQueryInput input);

    Task<CmsDatasetDto?> GetDatasetAsync(Guid id);

    Task<CmsDatasetDto> CreateDatasetAsync(CmsDatasetUpsertInput input);

    Task<CmsDatasetDto> UpdateDatasetAsync(Guid id, CmsDatasetUpsertInput input);

    Task<CmsDatasetPreviewResultDto> PreviewDatasetAsync(Guid id);

    Task DeleteDatasetAsync(Guid id);

    Task<PagedResultDto<CmsMenuItemDto>> GetMenuItemListAsync(CmsQueryInput input);

    Task<CmsMenuItemDto?> GetMenuItemAsync(Guid id);

    Task<CmsMenuItemDto> CreateMenuItemAsync(CmsMenuItemUpsertInput input);

    Task<CmsMenuItemDto> UpdateMenuItemAsync(Guid id, CmsMenuItemUpsertInput input);

    Task DeleteMenuItemAsync(Guid id);

    Task<PagedResultDto<CmsCommentDto>> GetCommentListAsync(CmsQueryInput input);

    Task<CmsCommentDto?> GetCommentAsync(Guid id);

    Task<CmsCommentDto> CreateCommentAsync(CmsCommentUpsertInput input);

    Task<CmsCommentDto> UpdateCommentAsync(Guid id, CmsCommentUpsertInput input);

    Task<CmsCommentDto> ApproveCommentAsync(Guid id);

    Task<CmsCommentDto> RejectCommentAsync(Guid id);

    Task DeleteCommentAsync(Guid id);

    Task<PagedResultDto<CmsRatingDto>> GetRatingListAsync(CmsQueryInput input);

    Task<CmsRatingDto?> GetRatingAsync(Guid id);

    Task<CmsRatingDto> UpdateRatingAsync(Guid id, CmsRatingUpsertInput input);

    Task DeleteRatingAsync(Guid id);

    Task<PagedResultDto<CmsMemberDto>> GetMemberListAsync(CmsQueryInput input);

    Task<CmsMemberDto?> GetMemberAsync(Guid id);

    Task<CmsMemberDto> CreateMemberAsync(CmsMemberUpsertInput input);

    Task<CmsMemberDto> UpdateMemberAsync(Guid id, CmsMemberUpsertInput input);

    Task DeleteMemberAsync(Guid id);

    Task<CmsSiteMemberDto> IdentifySiteMemberAsync(CmsSiteMemberIdentifyInput input);

    Task<CmsCommentDto> SubmitSiteCommentAsync(CmsSiteCommentCreateInput input);

    Task<CmsRatingDto> SubmitSiteRatingAsync(CmsSiteRatingUpsertInput input);

    Task<CmsSiteInteractionSummaryDto> GetSiteInteractionSummaryAsync(string entityType, string slug);

    Task<PagedResultDto<CmsTagDto>> GetTagListAsync(CmsQueryInput input);

    Task<CmsTagDto?> GetTagAsync(Guid id);

    Task<CmsTagDto> CreateTagAsync(CmsTagUpsertInput input);

    Task<CmsTagDto> UpdateTagAsync(Guid id, CmsTagUpsertInput input);

    Task DeleteTagAsync(Guid id);

    Task<PagedResultDto<CmsMediaDescriptorDto>> GetMediaListAsync(CmsQueryInput input);

    Task<CmsMediaDescriptorDto?> GetMediaAsync(Guid id);

    Task<CmsMediaDescriptorDto> CreateMediaAsync(CmsMediaDescriptorUpsertInput input);

    Task<CmsMediaDescriptorDto> UpdateMediaAsync(Guid id, CmsMediaDescriptorUpsertInput input);

    Task DeleteMediaAsync(Guid id);
}
