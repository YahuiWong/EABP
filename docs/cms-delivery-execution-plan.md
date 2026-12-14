# EABP CMS 平台化执行计划

## 1. 本轮工作目标
本轮 CMS 交付不是局部修补，而是以平台化视角完成以下能力落地：

- 内容核心增强：分类、富文本、发布流
- 模板与数据集能力
- 前台展示站点 `Cms.Site.Web`
- 前台应用端用户、评论、评分
- 后台管理端与前台展示端联调
- 单元测试与 Compose 自动化测试门禁

## 2. Git 与交付规范
- 工作分支：`feat/cms-platform-modularization`
- 提交要求：按主题提交，采用标准 commit message，例如：
  - `feat(cms): add category aggregate and CRUD api`
  - `feat(cms-site): add template rendering host`
  - `test(cms): add publish workflow unit tests`
  - `test(e2e): add compose cms site regression`
- 禁止把不相关改动混进 CMS 主题提交。

## 3. 阶段拆分
### Phase 1：内容核心
- `CmsCategory`
- 页面/文章分类关联
- 富文本正文模型
- 发布状态机
- 标签/媒体绑定

### Phase 2：模板与数据集
- `CmsTemplateManagement`
- `CmsDatasetManagement`
- 模板缓存
- 数据集执行与受控查询定义

### Phase 3：站点展示层
- `Cms.Site.Web`
- 前台页面路由解析
- 模板渲染
- SEO
- Preview
- Compose 接入

### Phase 4：前台互动域
- `CmsMembership`
- `CmsCommenting`
- `CmsRating`
- 事件驱动回写统计与通知

### Phase 5：联调与质量门禁
- Admin CMS 管理页升级
- Site 前台展示端联调
- 后端单元测试
- Playwright 端到端回归
- Compose 全链路验证

## 4. 测试门禁
### 后端
每个新增模块至少包含：
- 应用服务测试
- 领域规则测试
- 关键状态流转测试
- 租户隔离测试

### 前端
每个新增前端能力至少包含：
- 管理端表单/页面自动化测试
- 前台站点核心渲染路径测试
- 评论/评分/预览等关键用户路径测试

### Compose 集成
目标是支持一键验证：

```bash
docker compose up -d --build
pnpm --dir vue3-element-admin-ts test:e2e:compose
```

如果新增 `Cms.Site.Web` 独立前端或独立页面入口，则补充对应 Playwright 脚本，例如：

- `test:e2e:compose:cms-admin`
- `test:e2e:compose:cms-site`
- `test:e2e:compose:cms-full`

## 5. 当前开工顺序
建议立即开始：

1. 内容核心：分类、富文本、发布流
2. 模板与数据集骨架
3. `Cms.Site.Web` 骨架与 Compose 接入
4. 前台互动域模块骨架
5. 前后端联调与测试补齐
