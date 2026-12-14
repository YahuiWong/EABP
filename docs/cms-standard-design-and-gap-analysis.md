# EABP CMS 模块标准设计清单与现状缺口审计

## 1. 目标定位
EABP 的 CMS 模块不应仅停留在“几个表的通用 CRUD”，而应至少达到可运营 CMS 的最低能力：

- 可维护的分类体系
- 可编辑的内容正文
- 可执行的发布流程
- 可管理的标签、媒体、评论与导航
- 可支持租户隔离与后续扩展

当前代码已经具备 `Page`、`Blog`、`BlogPost`、`MenuItem`、`Comment`、`Tag`、`Media` 的基础 CRUD，但整体仍偏向“内容资源登记”而非“成熟 CMS”。

## 2. EABP CMS 标准设计清单

### 2.1 领域模型
建议最少具备以下聚合或实体：

- `CmsCategory`
- `CmsPage`
- `CmsBlog`
- `CmsBlogPost`
- `CmsTag`
- `CmsMedia`
- `CmsComment`
- `CmsMenuItem`

建议扩展实体：

- `CmsContentVersion`
- `CmsSite`
- `CmsSeoMetadata`
- `CmsContentCategory`
- `CmsContentTag`
- `CmsContentMedia`

### 2.2 分类能力
分类应支持：

- CRUD
- 父子层级
- 排序
- `slug/code` 唯一约束
- 启用/禁用
- SEO 信息
- 分类路径缓存刷新
- 分类内容统计
- 租户隔离

### 2.3 内容能力
内容实体至少应支持：

- 标题
- 摘要
- 封面图
- 正文富文本
- `slug`
- SEO 信息
- 作者/来源
- 分类
- 标签
- 发布时间
- 置顶/推荐
- 草稿状态

正文建议采用双存储：

- `ContentHtml`
- `ContentJson`

其中：

- `ContentHtml` 用于前台直接渲染
- `ContentJson` 用于保留编辑器结构，避免未来更换编辑器时丢失语义信息

### 2.4 发布流程
成熟 CMS 至少应有：

- 草稿
- 已发布
- 已下线
- 定时发布
- 预览
- 首次发布时间
- 最近发布时间
- 发布人
- 审核流接口扩展点
- 历史版本

### 2.5 富文本与媒体
正文编辑至少应支持：

- 标题层级
- 列表
- 图片
- 附件
- 引用
- 超链接
- 代码块
- 表格
- 视频嵌入

媒体管理至少应支持：

- 上传
- 元数据维护
- MIME 校验
- 引用关系
- 文件大小限制
- 预览 URL
- 租户隔离

### 2.6 后台管理体验
后台 CMS 页至少应支持：

- 分类树
- 富文本编辑器
- 内容预览
- 按分类筛选
- 按状态筛选
- 发布/下线按钮
- 草稿自动保存
- 标签选择器
- 媒体选择器
- 批量操作

### 2.7 API 设计
建议提供独立接口，而不是只有通用 CRUD：

- `POST /categories`
- `PUT /categories/{id}`
- `DELETE /categories/{id}`
- `GET /categories/tree`
- `POST /posts/{id}/publish`
- `POST /posts/{id}/unpublish`
- `POST /posts/{id}/preview`
- `POST /posts/{id}/schedule`
- `GET /posts/{id}/versions`
- `POST /media/upload`

### 2.8 测试要求
CMS 至少应有：

- 后端应用层测试
- 分类层级与唯一性测试
- 发布流转测试
- 媒体上传与引用测试
- 前端组件测试
- E2E 用例：分类 CRUD、文章富文本保存、发布/下线、预览

## 3. 当前实现审计

### 3.1 分类：已建模，且具备完整 CRUD

> 修订（2026-12-14）：本节原写为「未建模，因此谈不上 CRUD」，与代码不符，已按实际实现改写。

当前领域实体文件包含 14 个实体：

- `CmsCategory`（含 `ParentId` 层级、`Slug`、`EntityType`、`Sort`、`IsEnabled`、`TenantId`）
- `CmsPage`、`CmsBlog`、`CmsBlogPost`
- `CmsContentTagRef`、`CmsContentMediaRef`
- `CmsTemplate`、`CmsDataset`
- `CmsMenuItem`、`CmsMember`、`CmsComment`、`CmsRating`
- `CmsTag`、`CmsMediaDescriptor`

代码位置：[`module/cms-management/E.ABP.Modules.CmsManagement.Domain/Models/CmsEntities.cs`](../module/cms-management/E.ABP.Modules.CmsManagement.Domain/Models/CmsEntities.cs)

分类 API（[`ICmsManagementService.cs`](../module/cms-management/E.ABP.Modules.CmsManagement.Application.Contracts/IServices/ICmsManagementService.cs)）：

- 查询：`GetCategoryListAsync`（分页）、`GetCategoryAsync`
- 写入：`CreateCategoryAsync`、`UpdateCategoryAsync`、`DeleteCategoryAsync`
- 契约：`CmsCategoryDto`、`CmsCategoryUpsertInput`

内容与分类的关联已建立：

- `CmsPage.CategoryId`
- `CmsBlogPost.CategoryId`

结论：

- 分类体系已落地，支持层级、排序与启停
- 本节原列的「没有分类树 / 没有关联 / 没有 API」均不成立

### 3.2 内容正文：有富文本字段与编辑器，但仍是简版

> 修订（2026-12-14）：本节原写为「是字符串，不是富文本体系 / 没有富文本编辑器组件」，与代码不符，已按实际实现改写。

当前正文模型（`CmsPage` 与 `CmsBlogPost` 相同）：

- `Content`：字符串
- `ContentJson`：可空字符串（结构化内容）
- `Excerpt`、`CoverImageUrl`：均已存在

代码位置：[`module/cms-management/E.ABP.Modules.CmsManagement.Domain/Models/CmsEntities.cs`](../module/cms-management/E.ABP.Modules.CmsManagement.Domain/Models/CmsEntities.cs)

契约层对应字段：`Content`、`ContentJson`、`Excerpt`、`CoverImageUrl`
（[`CmsDtos.cs`](../module/cms-management/E.ABP.Modules.CmsManagement.Application.Contracts/Dtos/CmsDtos.cs)）

前端编辑器：

- 表单字段类型为 `richtext` 时渲染 `<simple-rich-text-editor>`
- 组件位于 `vue3-element-admin-ts/src/components/Cms/SimpleRichTextEditor.vue`，约 129 行

代码位置：[`vue3-element-admin-ts/src/views/system/cms/index.vue`](../vue3-element-admin-ts/src/views/system/cms/index.vue)

结论：

- 已具备「富文本字段 + 专用编辑器」的基本形态，原文「没有富文本编辑器组件」不成立
- 但编辑器为简版实现，尚不构成成熟富文本体系
- 仍缺 `ContentHtml` 双存结构（当前只有 `Content` 与 `ContentJson`）

### 3.3 发布流程：已有状态枚举与发布/下线命令，但缺计划发布与版本历史

> 修订（2026-12-14）：本节原写为「只有布尔值 / 没有独立发布命令 / 没有下线命令」，与代码不符，已按实际实现改写。

状态模型（`CmsPage` 与 `CmsBlogPost` 共用）：

- `Status`：`CmsPublishStatus` 枚举 —— `Draft = 0`、`Published = 1`、`Archived = 2`
- `IsPublished`、`PublishedTime`：由 `ApplyStatus` 从 `Status` 派生，保持向后兼容

代码位置：

- 枚举：[`CmsPublishStatus.cs`](../module/cms-management/E.ABP.Modules.CmsManagement.Domain.Shared/Enums/CmsPublishStatus.cs)
- 派生逻辑：`CmsManagementService.ApplyStatus`

专用发布命令（HTTP 端点）：

- `POST cms-management/pages/{id}/publish` → `PublishPageAsync`
- `POST cms-management/pages/{id}/unpublish` → `UnpublishPageAsync`

代码位置：[`CmsManagementService.cs`](../module/cms-management/E.ABP.Modules.CmsManagement.Application/Services/CmsManagementService.cs)

结论：

- 已具备状态枚举 + 独立发布/下线命令，原文「只有布尔值 / 没有发布命令」不成立
- 仍缺：定时（计划）发布、版本历史、页面级预览
  （现有的 `PreviewDatasetAsync` 面向数据集，不是页面预览）

### 3.4 内容关系：分类、标签、媒体关联均已建立

> 修订（2026-12-14）：原文称「缺少分类、标签、媒体的真正关联模型」，与实际不符，已按实际改写。

`CmsBlogPost` 当前持有：

- `BlogId`、`CategoryId`（主分类）
- `Title`、`Slug`
- `Content`、`ContentJson`
- `Excerpt`（摘要）、`CoverImageUrl`（封面）
- `Status`（`CmsPublishStatus`）、`IsPublished`、`PublishedTime`

关联实体：

- `CmsContentTagRef` —— 内容 ↔ 标签
- `CmsContentMediaRef` —— 内容 ↔ 媒体

仍缺：

- SEO 元数据（无 `MetaDescription` / `MetaKeyword` 一类字段）
- 内容的多分类关系（当前只有单个 `CategoryId`）

### 3.5 后台页面：单页多 tab，但能力已远超「资源总表」

> 修订（2026-12-14）：原文列了六条「没有」，实际多数已具备，已按实际改写。

前端当前是一个合并页：

- [`vue3-element-admin-ts/src/views/system/cms/index.vue`](../vue3-element-admin-ts/src/views/system/cms/index.vue)

已具备：

- 12 类资源的 tab：pages / blogs / blog-posts / categories / tags / media / templates / datasets / menu-items / comments / members / ratings
- 发布与下线按钮（`handlePublish` → `publishPage` / `unpublishPage` / `publishBlogPost` / `unpublishBlogPost`）
- 状态筛选（`statusOptions`，含「已发布」）与状态列渲染
- 模板渲染预览与数据集预览弹窗
- `richtext` 字段类型走 `SimpleRichTextEditor`

仍缺：

- 仍是单页承载全部资源，不是分模块的专业 CMS 管理台
- 编辑器为简版，缺媒体嵌入与正文联动

### 3.6 API 能力：已远超 CRUD

> 修订（2026-12-14）：原文称「只有 CRUD，缺少分类树 / 发布 / 下线 / 预览」，与事实不符，已按实际改写。

当前契约接口文件：[`ICmsManagementService.cs`](../module/cms-management/E.ABP.Modules.CmsManagement.Application.Contracts/IServices/ICmsManagementService.cs)

后端共有 **74 个** `cms-management/*` 端点，除 CRUD 外还包含：

- 分类：`GetCategoryListAsync` / `GetCategoryAsync` / `CreateCategoryAsync` / `UpdateCategoryAsync` / `DeleteCategoryAsync`
- 发布：`PublishPageAsync` / `UnpublishPageAsync`（页面与文章各一套）
- 预览与渲染：`PreviewDatasetAsync`、模板渲染、按 Slug 取已发布页面、已发布路由
- 站点互动：成员、评论审核、评分

仍缺：版本历史查询。

### 3.7 测试：已有独立 CMS 应用测试与前端用例

> 修订（2026-12-14）：本节原写为「当前没有独立 CMS 应用测试覆盖」，与事实不符，已按实际改写。

后端：[`CmsManagementServiceTests.cs`](../tests/E.ABP.Modules.CmsManagement.Application.Test/CmsManagementServiceTests.cs)，16 条用例，覆盖：

- 分类与状态：`CreatePageAsync` 同步分类/状态/关联、`UpdatePageAsync` 替换关联并保留归档态
- 发布：`Publish_And_Unpublish_Should_Toggle_Page_State`
- 分类约束：`DeleteCategoryAsync` 在分类被引用时应拒绝
- 站点侧：评论提交/审批/驳回、评分 upsert、互动汇总、成员创建/重复邮箱/停用拦截
- 渲染：模板渲染（含缓存）、按 Slug 取已发布页面、已发布路由

前端：

- 单元：`src/api/system/cms.api.spec.ts`
- E2E：`tests/e2e/cms-site.spec.ts`、`tests/e2e/user-journey/cms-page-publish.spec.ts`

结论：

- CMS 已有专门测试门禁，原文「没有形成专门测试门禁」不成立
- 仍可按 §2.8 的标准清单补充边界用例

## 4. 差距结论

### 4.1 关于“分类是否应该 CRUD”
结论：

- 应该
- **已实现** —— `CmsCategory` 聚合、完整 CRUD、`Page`/`BlogPost` 分类关联

### 4.2 关于“内容是否应该是富文本”
结论：

- 应该至少支持富文本
- **部分实现** —— 已有 `richtext` 字段类型与 `SimpleRichTextEditor`（简版），以及 `ContentJson` 字段；仍缺 `ContentHtml` 双存与成熟编辑器能力

### 4.3 关于“发布流程是否成熟”
结论：

- 目前不成熟
- **已具备** `CmsPublishStatus`（Draft / Published / Archived）与独立的发布、下线端点
- **仍缺** 定时发布、版本历史、页面级预览

## 5. 建议的实施优先级

> 修订（2026-12-14）：原清单基于过时的现状判断，已按实际实现重新标注。

### 已完成
- `CmsCategory` 聚合与分类 CRUD
- 前端分类管理页（「分类」tab）与分类选择器
- `Page` / `BlogPost` 的分类关联
- 前端 `richtext` 字段类型与 `SimpleRichTextEditor`
- `ContentJson` 字段
- `CmsPublishStatus` 状态枚举与发布 / 下线端点
- CMS 应用层单元测试（16 条）与 Playwright E2E（`cms-site.spec.ts`）
- 摘要（`Excerpt`）与封面（`CoverImageUrl`）字段

### 仍待做

**P1 — 富文本增强**
- 后端增加 `ContentHtml`（与 `ContentJson` 双存）
- 媒体选择器与正文嵌图联动
- 富文本编辑器从简版升级为成熟实现

**P2 — 发布流程补全**
- 定时（计划）发布
- 版本历史
- 页面级预览

**P3 — 运营能力**
- SEO 字段、推荐位
- 内容查询筛选与统计

## 6. 最直接的判断

> 修订（2026-12-14）：原判断列出的三块短板中，分类体系已补齐、发布工作流已部分补齐，已按实际改写。

如果目标是“企业可运营 CMS”，当前 CMS 模块的三块短板现状：

1. ~~分类体系~~ —— **已补齐**：`CmsCategory` + 完整 CRUD + 内容关联 + 前端分类管理
2. 富文本体系 —— **仍是短板**：仅简版编辑器，缺 `ContentHtml` 双存
3. 发布工作流 —— **部分补齐**：有状态枚举与发布/下线端点，缺定时发布、版本历史、页面级预览

因此当前模块更适合被定义为：

- **具备分类体系与基础发布能力的 CMS 原型**

而不是：

- 成熟 CMS 模块
