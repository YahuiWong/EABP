import request from "@/utils/request";

const CMS_BASE_URL = "/api/cms/cms-management";

const CmsAPI = {
  getCategoryList(params: CmsQuery) {
    return request<any, PageResult<CmsCategoryVO[]>>({ url: `${CMS_BASE_URL}/categories`, method: "get", params });
  },
  getCategory(id: string) {
    return request<any, CmsCategoryVO>({ url: `${CMS_BASE_URL}/categories/${id}`, method: "get" });
  },
  createCategory(data: CmsCategoryForm) {
    return request<any, CmsCategoryVO>({ url: `${CMS_BASE_URL}/categories`, method: "post", data });
  },
  updateCategory(id: string, data: CmsCategoryForm) {
    return request<any, CmsCategoryVO>({ url: `${CMS_BASE_URL}/categories/${id}`, method: "put", data });
  },
  deleteCategory(id: string) {
    return request({ url: `${CMS_BASE_URL}/categories/${id}`, method: "delete" });
  },

  getPageList(params: CmsQuery) {
    return request<any, PageResult<CmsPageVO[]>>({ url: `${CMS_BASE_URL}/pages`, method: "get", params });
  },
  getPage(id: string) {
    return request<any, CmsPageVO>({ url: `${CMS_BASE_URL}/pages/${id}`, method: "get" });
  },
  createPage(data: CmsPageForm) {
    return request<any, CmsPageVO>({ url: `${CMS_BASE_URL}/pages`, method: "post", data });
  },
  updatePage(id: string, data: CmsPageForm) {
    return request<any, CmsPageVO>({ url: `${CMS_BASE_URL}/pages/${id}`, method: "put", data });
  },
  publishPage(id: string) {
    return request<any, CmsPageVO>({ url: `${CMS_BASE_URL}/pages/${id}/publish`, method: "post" });
  },
  unpublishPage(id: string) {
    return request<any, CmsPageVO>({ url: `${CMS_BASE_URL}/pages/${id}/unpublish`, method: "post" });
  },
  deletePage(id: string) {
    return request({ url: `${CMS_BASE_URL}/pages/${id}`, method: "delete" });
  },

  getBlogList(params: CmsQuery) {
    return request<any, PageResult<CmsBlogVO[]>>({ url: `${CMS_BASE_URL}/blogs`, method: "get", params });
  },
  getBlog(id: string) {
    return request<any, CmsBlogVO>({ url: `${CMS_BASE_URL}/blogs/${id}`, method: "get" });
  },
  createBlog(data: CmsBlogForm) {
    return request<any, CmsBlogVO>({ url: `${CMS_BASE_URL}/blogs`, method: "post", data });
  },
  updateBlog(id: string, data: CmsBlogForm) {
    return request<any, CmsBlogVO>({ url: `${CMS_BASE_URL}/blogs/${id}`, method: "put", data });
  },
  deleteBlog(id: string) {
    return request({ url: `${CMS_BASE_URL}/blogs/${id}`, method: "delete" });
  },

  getBlogPostList(params: CmsQuery) {
    return request<any, PageResult<CmsBlogPostVO[]>>({ url: `${CMS_BASE_URL}/blog-posts`, method: "get", params });
  },
  getBlogPost(id: string) {
    return request<any, CmsBlogPostVO>({ url: `${CMS_BASE_URL}/blog-posts/${id}`, method: "get" });
  },
  createBlogPost(data: CmsBlogPostForm) {
    return request<any, CmsBlogPostVO>({ url: `${CMS_BASE_URL}/blog-posts`, method: "post", data });
  },
  updateBlogPost(id: string, data: CmsBlogPostForm) {
    return request<any, CmsBlogPostVO>({ url: `${CMS_BASE_URL}/blog-posts/${id}`, method: "put", data });
  },
  publishBlogPost(id: string) {
    return request<any, CmsBlogPostVO>({ url: `${CMS_BASE_URL}/blog-posts/${id}/publish`, method: "post" });
  },
  unpublishBlogPost(id: string) {
    return request<any, CmsBlogPostVO>({ url: `${CMS_BASE_URL}/blog-posts/${id}/unpublish`, method: "post" });
  },
  deleteBlogPost(id: string) {
    return request({ url: `${CMS_BASE_URL}/blog-posts/${id}`, method: "delete" });
  },

  getTemplateList(params: CmsQuery) {
    return request<any, PageResult<CmsTemplateVO[]>>({ url: `${CMS_BASE_URL}/templates`, method: "get", params });
  },
  getTemplate(id: string) {
    return request<any, CmsTemplateVO>({ url: `${CMS_BASE_URL}/templates/${id}`, method: "get" });
  },
  createTemplate(data: CmsTemplateForm) {
    return request<any, CmsTemplateVO>({ url: `${CMS_BASE_URL}/templates`, method: "post", data });
  },
  updateTemplate(id: string, data: CmsTemplateForm) {
    return request<any, CmsTemplateVO>({ url: `${CMS_BASE_URL}/templates/${id}`, method: "put", data });
  },
  renderTemplate(id: string) {
    return request<any, CmsTemplateRenderVO>({ url: `${CMS_BASE_URL}/templates/${id}/render`, method: "post" });
  },
  deleteTemplate(id: string) {
    return request({ url: `${CMS_BASE_URL}/templates/${id}`, method: "delete" });
  },

  getDatasetList(params: CmsQuery) {
    return request<any, PageResult<CmsDatasetVO[]>>({ url: `${CMS_BASE_URL}/datasets`, method: "get", params });
  },
  getDataset(id: string) {
    return request<any, CmsDatasetVO>({ url: `${CMS_BASE_URL}/datasets/${id}`, method: "get" });
  },
  createDataset(data: CmsDatasetForm) {
    return request<any, CmsDatasetVO>({ url: `${CMS_BASE_URL}/datasets`, method: "post", data });
  },
  updateDataset(id: string, data: CmsDatasetForm) {
    return request<any, CmsDatasetVO>({ url: `${CMS_BASE_URL}/datasets/${id}`, method: "put", data });
  },
  previewDataset(id: string) {
    return request<any, CmsDatasetPreviewVO>({ url: `${CMS_BASE_URL}/datasets/${id}/preview`, method: "post" });
  },
  deleteDataset(id: string) {
    return request({ url: `${CMS_BASE_URL}/datasets/${id}`, method: "delete" });
  },

  getMenuItemList(params: CmsQuery) {
    return request<any, PageResult<CmsMenuItemVO[]>>({ url: `${CMS_BASE_URL}/menu-items`, method: "get", params });
  },
  getMenuItem(id: string) {
    return request<any, CmsMenuItemVO>({ url: `${CMS_BASE_URL}/menu-items/${id}`, method: "get" });
  },
  createMenuItem(data: CmsMenuItemForm) {
    return request<any, CmsMenuItemVO>({ url: `${CMS_BASE_URL}/menu-items`, method: "post", data });
  },
  updateMenuItem(id: string, data: CmsMenuItemForm) {
    return request<any, CmsMenuItemVO>({ url: `${CMS_BASE_URL}/menu-items/${id}`, method: "put", data });
  },
  deleteMenuItem(id: string) {
    return request({ url: `${CMS_BASE_URL}/menu-items/${id}`, method: "delete" });
  },

  getCommentList(params: CmsQuery) {
    return request<any, PageResult<CmsCommentVO[]>>({ url: `${CMS_BASE_URL}/comments`, method: "get", params });
  },
  getComment(id: string) {
    return request<any, CmsCommentVO>({ url: `${CMS_BASE_URL}/comments/${id}`, method: "get" });
  },
  createComment(data: CmsCommentForm) {
    return request<any, CmsCommentVO>({ url: `${CMS_BASE_URL}/comments`, method: "post", data });
  },
  updateComment(id: string, data: CmsCommentForm) {
    return request<any, CmsCommentVO>({ url: `${CMS_BASE_URL}/comments/${id}`, method: "put", data });
  },
  approveComment(id: string) {
    return request<any, CmsCommentVO>({ url: `${CMS_BASE_URL}/comments/${id}/approve`, method: "post" });
  },
  rejectComment(id: string) {
    return request<any, CmsCommentVO>({ url: `${CMS_BASE_URL}/comments/${id}/reject`, method: "post" });
  },
  deleteComment(id: string) {
    return request({ url: `${CMS_BASE_URL}/comments/${id}`, method: "delete" });
  },

  getRatingList(params: CmsQuery) {
    return request<any, PageResult<CmsRatingVO[]>>({ url: `${CMS_BASE_URL}/ratings`, method: "get", params });
  },
  getRating(id: string) {
    return request<any, CmsRatingVO>({ url: `${CMS_BASE_URL}/ratings/${id}`, method: "get" });
  },
  updateRating(id: string, data: CmsRatingForm) {
    return request<any, CmsRatingVO>({ url: `${CMS_BASE_URL}/ratings/${id}`, method: "put", data });
  },
  deleteRating(id: string) {
    return request({ url: `${CMS_BASE_URL}/ratings/${id}`, method: "delete" });
  },

  getMemberList(params: CmsQuery) {
    return request<any, PageResult<CmsMemberVO[]>>({ url: `${CMS_BASE_URL}/members`, method: "get", params });
  },
  getMember(id: string) {
    return request<any, CmsMemberVO>({ url: `${CMS_BASE_URL}/members/${id}`, method: "get" });
  },
  createMember(data: CmsMemberForm) {
    return request<any, CmsMemberVO>({ url: `${CMS_BASE_URL}/members`, method: "post", data });
  },
  updateMember(id: string, data: CmsMemberForm) {
    return request<any, CmsMemberVO>({ url: `${CMS_BASE_URL}/members/${id}`, method: "put", data });
  },
  deleteMember(id: string) {
    return request({ url: `${CMS_BASE_URL}/members/${id}`, method: "delete" });
  },

  getTagList(params: CmsQuery) {
    return request<any, PageResult<CmsTagVO[]>>({ url: `${CMS_BASE_URL}/tags`, method: "get", params });
  },
  getTag(id: string) {
    return request<any, CmsTagVO>({ url: `${CMS_BASE_URL}/tags/${id}`, method: "get" });
  },
  createTag(data: CmsTagForm) {
    return request<any, CmsTagVO>({ url: `${CMS_BASE_URL}/tags`, method: "post", data });
  },
  updateTag(id: string, data: CmsTagForm) {
    return request<any, CmsTagVO>({ url: `${CMS_BASE_URL}/tags/${id}`, method: "put", data });
  },
  deleteTag(id: string) {
    return request({ url: `${CMS_BASE_URL}/tags/${id}`, method: "delete" });
  },

  getMediaList(params: CmsQuery) {
    return request<any, PageResult<CmsMediaVO[]>>({ url: `${CMS_BASE_URL}/media`, method: "get", params });
  },
  getMedia(id: string) {
    return request<any, CmsMediaVO>({ url: `${CMS_BASE_URL}/media/${id}`, method: "get" });
  },
  createMedia(data: CmsMediaForm) {
    return request<any, CmsMediaVO>({ url: `${CMS_BASE_URL}/media`, method: "post", data });
  },
  updateMedia(id: string, data: CmsMediaForm) {
    return request<any, CmsMediaVO>({ url: `${CMS_BASE_URL}/media/${id}`, method: "put", data });
  },
  deleteMedia(id: string) {
    return request({ url: `${CMS_BASE_URL}/media/${id}`, method: "delete" });
  },
};

export default CmsAPI;

export interface CmsQuery extends PageQuery {
  keyword?: string;
  entityType?: string;
  status?: number;
}

export interface CmsCategoryVO {
  id: string;
  parentId?: string;
  name: string;
  slug: string;
  entityType: string;
  description?: string;
  sort: number;
  isEnabled: boolean;
  creationTime: string;
  lastModificationTime?: string;
}

export interface CmsCategoryForm {
  parentId?: string;
  name: string;
  slug: string;
  entityType: string;
  description?: string;
  sort: number;
  isEnabled: boolean;
}

export interface CmsContentVO {
  id: string;
  categoryId?: string;
  categoryName?: string;
  title: string;
  slug: string;
  content: string;
  contentJson?: string;
  excerpt?: string;
  coverImageUrl?: string;
  status: number;
  isPublished: boolean;
  publishedTime?: string;
  creationTime: string;
  lastModificationTime?: string;
  tagIds: string[];
  mediaIds: string[];
}

export interface CmsContentForm {
  categoryId?: string;
  title: string;
  slug: string;
  content: string;
  contentJson?: string;
  excerpt?: string;
  coverImageUrl?: string;
  status?: number;
  isPublished: boolean;
  tagIds: string[];
  mediaIds: string[];
}

export interface CmsPageVO extends CmsContentVO {}
export interface CmsPageForm extends CmsContentForm {}

export interface CmsBlogVO {
  id: string;
  name: string;
  slug: string;
  description?: string;
  isActive: boolean;
  creationTime: string;
  lastModificationTime?: string;
}

export interface CmsBlogForm {
  name: string;
  slug: string;
  description?: string;
  isActive: boolean;
}

export interface CmsBlogPostVO extends CmsContentVO {
  blogId: string;
  blogName?: string;
}

export interface CmsBlogPostForm extends CmsContentForm {
  blogId: string;
}

export interface CmsTemplateVO {
  id: string;
  name: string;
  key: string;
  templateType: string;
  engine: string;
  content: string;
  description?: string;
  layoutKey?: string;
  cacheSeconds: number;
  isEnabled: boolean;
  isDefault: boolean;
  sampleModelJson?: string;
  datasetKeys: string[];
  allowedVariables: string[];
  creationTime: string;
  lastModificationTime?: string;
}

export interface CmsTemplateForm {
  name: string;
  key: string;
  templateType: string;
  engine: string;
  content: string;
  description?: string;
  layoutKey?: string;
  cacheSeconds: number;
  isEnabled: boolean;
  isDefault: boolean;
  sampleModelJson?: string;
  datasetKeys: string[];
  allowedVariables: string[];
}

export interface CmsTemplateRenderVO {
  templateKey: string;
  content: string;
  usedCache: boolean;
  datasetKeys: string[];
}

export interface CmsDatasetVO {
  id: string;
  name: string;
  key: string;
  sourceType: string;
  description?: string;
  maxResultCount: number;
  isEnabled: boolean;
  filtersJson?: string;
  fields: string[];
  creationTime: string;
  lastModificationTime?: string;
}

export interface CmsDatasetForm {
  name: string;
  key: string;
  sourceType: string;
  description?: string;
  maxResultCount: number;
  isEnabled: boolean;
  filtersJson?: string;
  fields: string[];
}

export interface CmsDatasetPreviewVO {
  datasetKey: string;
  sourceType: string;
  totalCount: number;
  columns: string[];
  items: Record<string, string | null>[];
}

export interface CmsMenuItemVO {
  id: string;
  parentId?: string;
  name: string;
  url: string;
  order: number;
  isEnabled: boolean;
  creationTime: string;
  lastModificationTime?: string;
}

export interface CmsMenuItemForm {
  parentId?: string;
  name: string;
  url: string;
  order: number;
  isEnabled: boolean;
}

export interface CmsCommentVO {
  id: string;
  memberId?: string;
  parentId?: string;
  entityType: string;
  entityId: string;
  author: string;
  email?: string;
  content: string;
  isApproved: boolean;
  creationTime: string;
  lastModificationTime?: string;
}

export interface CmsCommentForm {
  memberId?: string;
  parentId?: string;
  entityType: string;
  entityId: string;
  author: string;
  email?: string;
  content: string;
  isApproved: boolean;
}

export interface CmsRatingVO {
  id: string;
  memberId?: string;
  entityType: string;
  entityId: string;
  score: number;
  creationTime: string;
  lastModificationTime?: string;
}

export interface CmsRatingForm {
  memberId?: string;
  entityType: string;
  entityId: string;
  score: number;
}

export interface CmsMemberVO {
  id: string;
  displayName: string;
  email: string;
  isActive: boolean;
  creationTime: string;
  lastInteractionTime?: string;
  lastModificationTime?: string;
}

export interface CmsMemberForm {
  displayName: string;
  email: string;
  isActive: boolean;
}

export interface CmsTagVO {
  id: string;
  name: string;
  slug: string;
  creationTime: string;
  lastModificationTime?: string;
}

export interface CmsTagForm {
  name: string;
  slug: string;
}

export interface CmsMediaVO {
  id: string;
  fileName: string;
  blobName: string;
  mimeType: string;
  size: number;
  creationTime: string;
  lastModificationTime?: string;
}

export interface CmsMediaForm {
  fileName: string;
  blobName: string;
  mimeType: string;
  size: number;
}
