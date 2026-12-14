# EABP CMS 整体模块拆分说明

## 1. 文档目的
本文用于说明 EABP 当前 CMS 系统的实际模块拆分现状，以及后续建议演进为怎样的模块结构。

阅读目标：

- 快速看清当前 CMS 已有哪些模块
- 理解哪些模块是“内容管理”，哪些模块是“服务 Host”，哪些模块未来应是“前台展示站点”
- 为后续分类、富文本、模板、数据集、应用端用户、评论、评分等能力建设提供统一边界

## 2. 当前实际结构

### 2.1 当前已存在模块
当前仓库中，CMS 相关目录主要有两块：

- `module/cms-management`
- `module/cms`

对应含义如下。

### 2.2 `module/cms-management`
这是当前 CMS 的核心业务模块，承载的是“CMS 内容管理”能力。

当前已有分层：

- `E.ABP.Modules.CmsManagement.Domain.Shared`
- `E.ABP.Modules.CmsManagement.Domain`
- `E.ABP.Modules.CmsManagement.Application.Contracts`
- `E.ABP.Modules.CmsManagement.Application`
- `E.ABP.Modules.CmsManagement.SqlSugarCore`
- `E.ABP.Modules.CmsManagement.Grpc.Contracts`

当前它已经承担的职责主要是：

- 页面管理 `CmsPage`
- 博客管理 `CmsBlog`
- 文章管理 `CmsBlogPost`
- 菜单项管理 `CmsMenuItem`
- 评论资源登记 `CmsComment`
- 标签管理 `CmsTag`
- 媒体描述管理 `CmsMediaDescriptor`

但它当前仍属于“基础内容资源 CRUD 模块”，还不是成熟 CMS。

### 2.3 `module/cms`
这是当前 CMS 的服务承载层，不是内容管理模块本身。

当前已有：

- `E.ABP.Modules.Cms.Web`
- `E.ABP.Modules.Cms.DbMigrator.Host`

它现在的职责是：

- 运行 CMS 微服务 Host
- 暴露 `CmsManagement` 应用服务 API
- 暴露 gRPC 查询服务
- 承载 CMS 领域数据库迁移

这里一个关键事实需要明确：

当前的 `E.ABP.Modules.Cms.Web` 不是“前台展示网站”，而是“CMS 服务 Host”。

也就是说，它当前更接近：

- CMS API Host
- CMS Service Web Host

而不是：

- CMS Site Web
- CMS 前台门户站点
- 模板渲染展示端

### 2.4 当前前端管理端
当前后台管理端中已有一个 CMS 管理页面：

- `vue3-element-admin-ts/src/views/system/cms/index.vue`

当前它的职责是：

- 对页面、博客、文章、菜单项、评论、标签、媒体做统一 tab 式 CRUD 管理

当前它并不是成熟 CMS 运营后台。

> 修订（2026-12-14）：原文在此列了六条「没有」，其中多数已不成立，已按实际实现改写。

已具备：

- 分类树（`CmsCategory.ParentId`）与「分类」管理 tab
- 富文本编辑器（`SimpleRichTextEditor`，简版实现）
- 模板管理（`CmsTemplate` + 页面 / 布局 / 区块 / 片段四类模板）
- 数据集管理（`CmsDataset` + `PreviewDatasetAsync`）
- 前台用户互动（成员、评论审核、评分 —— `CmsManagementService.Interactions.cs`）

仍缺：

- 成熟富文本能力（缺 `ContentHtml` 双存）
- 定时发布与版本历史
- 真正的前台渲染站点 —— `module/cms/E.ABP.Modules.Cms.Web` 存在，但项目内没有任何 `.cshtml` 视图

## 3. 当前结构的问题

### 3.1 `Cms.Web` 命名容易误导
现在名为 `Cms.Web` 的项目，实际上不是“前台展示站点”，而是“CMS 服务 Host”。

这会在后续演进时产生认知冲突：

- 你一说“加一个 cms.web 展示前台内容”，但这个名字已经被占用了
- 容易把 API Host 和模板渲染站点混成一个项目

### 3.2 `CmsManagement` 职责会继续膨胀
如果继续把以下能力都放进 `cms-management`：

- 分类
- 模板
- 数据集
- 前台用户
- 评论审核
- 评分
- 点赞收藏

那它会变成一个过大的“超级模块”，后续很难 NuGet 化，也很难微服务化。

### 3.3 前台展示域仍不完整

> 修订（2026-12-14）：原文称三个域都缺失，实际其中两个已具备，已按实际改写。

现在系统里已有：

- 内容管理域
- CMS 服务 Host
- 模板渲染能力（`RenderTemplateAsync`、`RenderPublishedPageBySlugAsync`、`GetPublishedRoutesAsync`）
- 前台用户互动域（成员、评论审核、评分）

仍缺：

- 站点域 —— 没有真正的前台渲染站点（项目内没有任何 `.cshtml` 视图）

这意味着：

- 目前 CMS 是「管理后台中的内容模块 + 服务端渲染能力」
- 还不是「完整内容平台」，缺的是前台站点本身

## 4. 建议的目标结构
建议未来把 CMS 演进为“三层两类模块”：

- 内容管理类模块
- 前台互动类模块
- 服务承载/站点承载类 Host

### 4.1 推荐的核心模块结构

#### A. 内容管理域
- `E.ABP.Modules.CmsManagement`
- `E.ABP.Modules.CmsCategorying` 或直接并入 `CmsManagement` 的内容组织子域
- `E.ABP.Modules.CmsTemplateManagement`
- `E.ABP.Modules.CmsDatasetManagement`
- `E.ABP.Modules.CmsSiteManagement`

#### B. 前台互动域
- `E.ABP.Modules.CmsMembership`
- `E.ABP.Modules.CmsCommenting`
- `E.ABP.Modules.CmsRating`
- 可选：`E.ABP.Modules.CmsEngagement`

#### C. 服务/站点 Host
- `E.ABP.Modules.Cms.Web`
  - 保留为 CMS 服务 Host
- `E.ABP.Modules.Cms.DbMigrator.Host`
  - 保留为 CMS 服务数据库迁移 Host
- 新增：`E.ABP.Modules.Cms.Site.Web`
  - 作为前台展示站点

## 5. 建议的职责边界

### 5.1 `CmsManagement`
负责：

- 页面
- 博客
- 文章
- 内容发布基础能力
- 标签
- 媒体资源描述
- 内容查询基础契约

不建议继续直接承载：

- 前台用户体系
- 评论审核完整域
- 评分域
- 点赞收藏等互动域

### 5.2 `CmsCategory`
如果分类能力较轻，可以并入 `CmsManagement`。
如果后续分类能力会扩展到：

- 树结构
- SEO
- 模板绑定
- 权限控制
- 多站点复用

则建议独立为内容组织子模块。

负责：

- 分类 CRUD
- 分类树
- 分类排序
- 分类 slug/code
- 内容与分类关系

### 5.3 `CmsTemplateManagement`
负责：

- 模板定义
- 布局模板
- 页面模板
- 区块模板
- 模板版本
- 模板启用状态

建议技术路线：

- 系统布局可偏 `Razor`
- 后台可编辑模板建议使用 `Fluid` 或 `Scriban`

### 5.4 `CmsDatasetManagement`
负责：

- 数据集定义
- 数据集参数
- 数据集缓存策略
- 模板上下文数据绑定

它不是“随意执行 SQL”，而是“受控内容查询定义层”。

典型场景：

- 最新文章
- 某分类前 10 条文章
- 推荐内容
- 标签云
- 公告列表

### 5.5 `CmsSiteManagement`
负责：

- 站点定义
- 域名绑定
- 主题绑定
- 路由规则
- 租户级站点配置
- SEO 全局配置

如果未来你要支持：

- 一个租户多个站点
- 多域名
- 多主题

这个模块基本是必须的。

### 5.6 `CmsMembership`
负责：

- 前台应用端用户资料
- 前台用户状态
- 第三方登录绑定
- 用户头像昵称签名
- 用户禁言/限制状态

这里建议：

- 底层账号认证能力可复用现有账号体系
- 前台领域资料单独建模，不直接等同后台管理员资料

### 5.7 `CmsCommenting`
负责：

- 评论
- 回复
- 评论审核
- 举报
- 反垃圾
- 评论计数

建议不要继续沿用当前非常简化的评论模型，而是升级为真正的评论域模型。

### 5.8 `CmsRating`
负责：

- 用户评分记录
- 平均分聚合
- 评分人数统计
- 防重复评分
- 评分规则

### 5.9 `CmsEngagement`
可选，用于承载：

- 点赞
- 收藏
- 浏览历史
- 分享统计
- 关注作者
- 举报扩展

如果后期互动能力继续增多，这个模块会很有价值。

## 6. 推荐的 Host 结构

### 6.1 保留 `Cms.Web` 作为服务 Host
建议继续保留当前：

- `module/cms/E.ABP.Modules.Cms.Web`

它的职责明确为：

- CMS 应用服务 API
- 前台查询 API
- gRPC
- 事件订阅
- 服务端缓存失效逻辑

不要把它直接做成模板渲染站点。

### 6.2 新增 `Cms.Site.Web` 作为展示站点
建议新增：

- `module/cms-site/E.ABP.Modules.Cms.Site.Web`

职责：

- 前台站点路由解析
- 模板渲染
- 页面输出
- SEO
- 页面缓存
- 预览模式
- 静态化/半静态化出口

这才是“用于具体展示后台管理内容”的真正项目。

## 7. 推荐依赖关系

建议依赖方向如下：

- `CmsManagement`
  - 不依赖评论、评分、互动域
- `CmsTemplateManagement`
  - 依赖 `CmsManagement.Contracts`
- `CmsDatasetManagement`
  - 依赖 `CmsManagement.Contracts`
- `CmsSiteManagement`
  - 依赖 `CmsManagement.Contracts`
  - 依赖 `CmsTemplateManagement.Contracts`
  - 依赖 `CmsDatasetManagement.Contracts`
- `CmsMembership`
  - 依赖基础账号认证抽象
- `CmsCommenting`
  - 依赖 `CmsMembership.Contracts`
  - 依赖 `CmsManagement.Contracts`
- `CmsRating`
  - 依赖 `CmsMembership.Contracts`
  - 依赖 `CmsManagement.Contracts`
- `Cms.Site.Web`
  - 依赖查询契约、模板契约、站点契约
  - 不直接依赖后台管理 UI

这条依赖方向的核心原则是：

- 内容域是核心被依赖方
- 互动域依赖内容域
- 展示站点依赖查询和模板契约
- 后台管理不侵入前台站点

## 8. 推荐的项目目录结构
建议未来演进为：

```text
module/
  cms-management/
    E.ABP.Modules.CmsManagement.Domain.Shared/
    E.ABP.Modules.CmsManagement.Domain/
    E.ABP.Modules.CmsManagement.Application.Contracts/
    E.ABP.Modules.CmsManagement.Application/
    E.ABP.Modules.CmsManagement.SqlSugarCore/

  cms-template-management/
    E.ABP.Modules.CmsTemplateManagement.Domain.Shared/
    E.ABP.Modules.CmsTemplateManagement.Domain/
    E.ABP.Modules.CmsTemplateManagement.Application.Contracts/
    E.ABP.Modules.CmsTemplateManagement.Application/
    E.ABP.Modules.CmsTemplateManagement.SqlSugarCore/

  cms-dataset-management/
    E.ABP.Modules.CmsDatasetManagement.Domain.Shared/
    E.ABP.Modules.CmsDatasetManagement.Domain/
    E.ABP.Modules.CmsDatasetManagement.Application.Contracts/
    E.ABP.Modules.CmsDatasetManagement.Application/
    E.ABP.Modules.CmsDatasetManagement.SqlSugarCore/

  cms-site-management/
    E.ABP.Modules.CmsSiteManagement.Domain.Shared/
    E.ABP.Modules.CmsSiteManagement.Domain/
    E.ABP.Modules.CmsSiteManagement.Application.Contracts/
    E.ABP.Modules.CmsSiteManagement.Application/
    E.ABP.Modules.CmsSiteManagement.SqlSugarCore/

  cms-membership/
    E.ABP.Modules.CmsMembership.Domain.Shared/
    E.ABP.Modules.CmsMembership.Domain/
    E.ABP.Modules.CmsMembership.Application.Contracts/
    E.ABP.Modules.CmsMembership.Application/
    E.ABP.Modules.CmsMembership.SqlSugarCore/

  cms-commenting/
    E.ABP.Modules.CmsCommenting.Domain.Shared/
    E.ABP.Modules.CmsCommenting.Domain/
    E.ABP.Modules.CmsCommenting.Application.Contracts/
    E.ABP.Modules.CmsCommenting.Application/
    E.ABP.Modules.CmsCommenting.SqlSugarCore/

  cms-rating/
    E.ABP.Modules.CmsRating.Domain.Shared/
    E.ABP.Modules.CmsRating.Domain/
    E.ABP.Modules.CmsRating.Application.Contracts/
    E.ABP.Modules.CmsRating.Application/
    E.ABP.Modules.CmsRating.SqlSugarCore/

  cms/
    E.ABP.Modules.Cms.Web/
    E.ABP.Modules.Cms.DbMigrator.Host/

  cms-site/
    E.ABP.Modules.Cms.Site.Web/
    E.ABP.Modules.Cms.Site.DbMigrator.Host/
```

## 9. 建议的实施顺序

### Phase 1
先把当前 CMS 从“资源 CRUD 原型”提升到“可运营内容管理”：

- 分类模块
- 富文本正文
- 发布流升级
- 标签/媒体关联

### Phase 2
引入展示层基础设施：

- `CmsTemplateManagement`
- `CmsDatasetManagement`
- `Cms.Site.Web`
- 基础模板渲染
- 前台页面路由

### Phase 3
引入互动域：

- `CmsMembership`
- `CmsCommenting`
- `CmsRating`

### Phase 4
引入更强站点能力：

- `CmsSiteManagement`
- 多站点
- 多域名
- 主题切换
- 静态化
- SEO 完整化

## 10. 最终建议
如果用一句话概括：

当前 CMS 的结构是：

- 一个内容管理模块 `CmsManagement`
- 一个 CMS 服务 Host `Cms.Web`
- 一个 CMS DbMigrator Host
- 一个后台管理页

建议未来的结构是：

- 一个内容核心域
- 一个模板域
- 一个数据集域
- 一个站点域
- 一个前台用户域
- 一个评论域
- 一个评分域
- 一个 CMS 服务 Host
- 一个前台展示站点 Host

也就是从“CMS 管理模块”演进为“CMS 平台”。
