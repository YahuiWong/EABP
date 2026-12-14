# E.ABP

基于 [ABP Framework](https://abp.io) 与 [SqlSugar](https://github.com/donet5/SqlSugar) 的多租户模块化单体（Modular Monolith），采用 DDD 分层与模块化架构，前端为 Vue 3 + Element Plus 管理后台。

仓库包含 **26 个业务模块**、**20 个框架层组件**、**33 个后端测试项目**，以及一套 Vue 3 管理后台。

> **这是一个个人作品集性质的项目**，用于展示 DDD 分层、ABP 模块化、SqlSugar 多库路由与 Casbin 授权等工程实践。
> 成熟度为 **Early MVP**：核心模块扎实，但模块完成度参差。CI 已建立绿色基线 —— `.NET` 与
> `Quality Gate` 两个 workflow 在 `main` 上均为 success（35 个 job）。下文「[模块完成度](#模块完成度)」
> 与「[当前已知状态](#当前已知状态)」两节如实列出了缺口，请先读这两节再评估。

---

## 技术栈

| 层 | 选型 |
|---|---|
| 运行时 | .NET 10（`global.json` 锁定 SDK `10.0.100`，`TargetFramework=net10.0`） |
| 应用框架 | ABP Framework 9.3.7（LGPL-3.0-only） |
| ORM | SqlSugar 5.1.4.214 |
| 授权 | Casbin（策略）+ ABP 权限体系（原生），双轨并存 |
| 认证 | JWT Bearer、OpenIddict、LDAP/AD、OAuth（GitHub 等） |
| 消息 | RabbitMQ（可降级 `InMemory`） |
| 后台任务 | Hangfire |
| 缓存 | FreeRedis |
| 数据库 | PostgreSQL（生产）/ SQLite（本地测试） |
| 前端 | Vue 3.5 + TypeScript 5.6 + Vite 6 + Element Plus 2.9 + Pinia |
| 编排 | Docker Compose（18 个服务 + 3 个数据卷） |

---

## 架构

### 分层

```mermaid
graph TD
    subgraph Host["宿主应用（可执行入口）"]
        ADMIN["admin<br/>主后台 :19001"]
        GW["gateway<br/>网关 :19000"]
        CMS["cms<br/>CMS 后台 :19002"]
        CMSSITE["cms-site<br/>CMS 前台"]
    end

    subgraph Modules["业务模块（26 个）"]
        M1["identity<br/>账户 / 组织 / 授权"]
        M2["tenant / saas<br/>多租户"]
        M3["setting / feature<br/>配置与特性"]
        M4["cms / chat / gdpr<br/>内容类"]
        M5["bpm / report / workflow<br/>示例骨架"]
    end

    subgraph Framework["框架层（20 个组件）"]
        FW1["Framework.Core<br/>Ddd / AspNetCore"]
        FW2["SqlSugarCore<br/>+ Abstractions"]
        FW3["EventBus / Grpc<br/>WebSocket / Email"]
        FW4["Caching / Hangfire<br/>IdGenerator"]
        FW5["BlobStoring<br/>Abstractions + Qiniu"]
    end

    subgraph Infra["基础设施"]
        PG[("PostgreSQL")]
        MQ[["RabbitMQ"]]
        RD[("Redis")]
        QN["七牛云对象存储"]
    end

    Host --> Modules
    Modules --> Framework
    FW2 --> PG
    FW3 --> MQ
    FW4 --> RD
    FW5 --> QN
    GW -.路由转发.-> ADMIN
```

### 业务模块的五层结构

每个业务模块统一拆为五个项目，依赖方向自上而下，`Domain` 不依赖任何基础设施：

```
E.ABP.Modules.<Name>.Domain.Shared        枚举、常量、领域共享契约
E.ABP.Modules.<Name>.Domain              实体、聚合、领域服务、仓储接口
E.ABP.Modules.<Name>.Application.Contracts  应用服务接口与 DTO（对外契约）
E.ABP.Modules.<Name>.Application         应用服务实现
E.ABP.Modules.<Name>.SqlSugarCore        仓储实现、DbContext、数据种子
```

持久化采用 **接口抽象 + 实现替换** 的模式：`Application` 层只依赖仓储接口，`SqlSugarCore` 层提供实现，模块注册时用 ABP 的 `Replace` 机制替换默认实现。这让领域层与应用层不感知 ORM。

### 宿主与网关

`module/admin` 是主启动入口，其 `[DependsOn]`（`EABPModulesAdminWebModule.cs:96-150`）显式声明 **50 条生效的模块依赖** —— 37 条 E.ABP 业务模块、6 条 E.ABP 框架组件、7 条 ABP 原生模块（另有 1 条 OAuth 模块被注释掉）。这是理解"这个单体到底装了什么"最直接的入口文件。

`module/gateway` 是独立的反向代理宿主，`Program.cs` 仅 34 行 —— 它刻意保持薄，路由与转发逻辑都在 `EABPModulesAdmin.Web` 之外的模块里装配。

---

## 仓库结构

```
E.Abp/
├── module/          26 个业务模块（每个模块 5~6 个项目）+ 4 个宿主
├── framework/       20 个框架层组件
├── tests/           33 个后端测试项目
├── vue3-element-admin-ts/   Vue 3 管理后台（88 个 .vue / 133 个 .ts，约 3.1 万行）
├── tools/           本地开发脚本、compose 初始化、git hooks
├── docs/            设计与运维文档
├── E.ABP.slnx       解决方案（新式 slnx 格式）
├── compose.yaml     Docker Compose 编排（18 个服务）
└── version.props    集中版本管理（AbpVersion / SqlSugarVersion）
```

---

## 模块完成度

**这一节是本 README 最重要的一节。** 26 个模块的完成度差异极大，把骨架说成完整功能是开源项目最容易翻车的地方。以下分档依据三条可核查的标准：是否有完整五层、是否有前端页面、是否有后端测试覆盖。

### 宿主入口（4）

| 模块 | 行数 | 说明 |
|---|---:|---|
| `admin` | 1,347 | 主后台宿主，挂载 50 条生效模块依赖 |
| `gateway` | 106 | 网关宿主 |
| `cms` | 220 | CMS 后台宿主 |
| `cms-site` | 353 | CMS 前台宿主 |

### 身份与账户（2）

| 模块 | 行数 | 后端测试 | 说明 |
|---|---:|---:|---|
| `identity-management` | 12,598 | — | **最大模块**。Casbin + 原生双授权、LDAP/AD、组织单元均为真实实现；缺口是**没有专属测试项目**，仅被 `E.ABP.Framework.Rbac.Web.Test`（109 条）间接覆盖 |
| `account-management` | 1,715 | — | **仅有 `Application` 一层**，无 Domain、无 SqlSugarCore；注册/登录/OAuth 绑定逻辑挂在此层，测试见 `Rbac.Web.Test/System/AccountFrameworkRbacTest.cs` |

### 功能完整（12）

五层齐全、有前端页面、有测试覆盖。

| 模块 | 行数 | 后端测试 | 前端 |
|---|---:|---:|---|
| `tenant-management` | 2,218 | 19 | ✅ |
| `admin-management` | 2,359 | — | ✅ |
| `setting-management` | 2,172 | 12 | ✅ |
| `notification-management` | 1,189 | 9 | ✅ |
| `saas-management` | 1,086 | 8 | ✅ |
| `feature-management` | 928 | 6 | ✅ |
| `text-template-management` | 983 | 5 | ✅ |
| `payment-management` | 1,272 | 5 | ✅ |
| `audit-logging` | 454 | 5 | ✅ |
| `file-management` | 480 | 5 | ✅ |
| `language-management` | 422 | 5 | ✅ |
| `openiddict-management` | 919 | 4 | ✅ |

### 实验性（4）

主体功能可用，但有明确缺口，不建议直接用于生产。

| 模块 | 行数 | 后端测试 | 缺口 |
|---|---:|---:|---|
| `cms-management` | 4,984 | 16 | **最大业务模块**。分类/发布流程/标签媒体引用已实现；富文本仅 `contenteditable` 简版，无版本历史、无 SEO |
| `chat-management` | 1,707 | 89 + 14 | 测试量最大（Application 89 + Web 14），但功能面未铺完 |
| `gdpr-management` | 1,337 | 30 + 11 | 导出流式下载仍是 TODO |
| `email-management` | 598 | 4 | SqlSugarCore 层无 Repository，**无前端页面** |

### 示例骨架（4）

⚠️ **这四个模块是骨架，不是功能。** `BpmProcessDefinition` / `WorkflowDefinition` / `ReportDefinition` 三个实体各只有 6 个属性（`Id`/`Key`/`Name`/`Description`/`IsEnabled`/`LastModificationTime`），互为同构拷贝；**没有 BPMN 语义**（无节点、无边、无流程定义），**没有报表能力**。对应前端页面各约 137 行，互为复制粘贴。保留它们是为了展示模块脚手架的一致性，不代表能力。

| 模块 | 行数 | 后端测试 |
|---|---:|---:|
| `saga-management` | 660 | 6 |
| `bpm-management` | 305 | 4 |
| `report-management` | 305 | 4 |
| `workflow-management` | 305 | 4 |

---

## 快速开始

前置：.NET SDK 10.0.100+、Node 20+、pnpm、Docker（可选，用于跑基础设施）。

### 方式一：Compose（推荐）

```bash
# 1. 启动基础设施（PostgreSQL / RabbitMQ / OpenLDAP 等）
docker compose up -d postgres rabbitmq openldap

# 2. 执行数据库迁移与种子数据
docker compose --profile init up admin-db-migrator

# 3. 启动后端服务
docker compose up -d admin-web gateway-web

# 4. 启动前端
pnpm --dir vue3-element-admin-ts install
pnpm --dir vue3-element-admin-ts dev --host 127.0.0.1 --port 3010
```

全部服务的完整编排见 `compose.yaml`（18 个服务，含 Loki/Promtail/Grafana 日志链路与 E2E 测试容器）。

### 方式二：本地脚本（无需 Docker 跑应用）

```bash
./tools/testing/start-local-ui-stack.sh   # 启动，日志输出到 .tmp/local-run/*.log
./tools/testing/stop-local-ui-stack.sh    # 停止
```

脚本会强制设置 `EventBus__Mode=InMemory` 与 `RbacOptions__EnableCaptcha=false`，因此**不依赖 RabbitMQ**。各服务端口：

| 服务 | 端口 |
|---|---|
| `admin-web` | 19001 |
| `cms-web` | 19002 |
| `cms-site-web` | 19005 |
| `gateway-web` | 19000 |
| `vue3-admin` | 3010 |
| RabbitMQ 管理台 | 15672 |
| Grafana | 3001 |

更多手动启动命令与各宿主说明见 [`docs/local-development.md`](docs/local-development.md)。

### 必需配置

部分功能需要外部凭据，通过环境变量注入（**不要写进 `appsettings.json`**）：

```bash
# GitHub OAuth（留空时 GitHub 登录会在调用时报「GitHub OAuth 配置不完整」）
OAuth__Github__ClientId / OAuth__Github__ClientSecret

# JWT 签名密钥（仓库内不再有任何硬编码默认值）
JwtOptions__SecurityKey
RefreshJwtOptions__SecurityKey
```

生成一个 JWT 签名密钥：

```bash
openssl rand -base64 64
```

密钥缺失时的行为由 `JwtSigningKeyGuard` 决定：

| 环境 | 行为 |
|---|---|
| `ASPNETCORE_ENVIRONMENT=Development` | 自动生成一次性临时密钥并记录告警。**重启后此前签发的 JWT 全部失效**，开发环境可接受 |
| 其它（含生产） | 启动即抛异常终止 —— 宁可起不来，也不要带着无人知晓的密钥对外服务 |

因此本地开发**不配密钥也能启动**；部署到生产前必须显式注入。

`compose.yaml` 的凭据同样支持覆盖，见 [`.env.example`](.env.example)。

---

## 测试

```bash
dotnet restore E.ABP.slnx
dotnet test E.ABP.slnx
```

`E.ABP.slnx` 收录全部 **33 个测试项目**，与磁盘上的 csproj 数量一致（168 = 168）。

**测试条数不在本文档中作为断言维护** —— 它随每次改动变化，写死必然过期。唯一权威的
数字来自实际运行：

```bash
dotnet test E.ABP.slnx -c Release
```

下面这行只是**带日期的快照**，用于判断量级，不构成承诺；它与实际输出不一致时，
以实际输出为准：

> 2026-12-14，Release：**33 个项目 / 447 条通过 / 0 失败 / 0 跳过**。

前端测试位于 `vue3-element-admin-ts/tests/`（E2E 基于 Playwright）。

测试矩阵说明见 [`docs/testing-matrix.md`](docs/testing-matrix.md)。

⚠️ **覆盖面仍不均匀，如实说明：** 框架层多个测试项目只有 1 条用例（`Core`、`Mapster`、`Caching.FreeRedis`、`BackgroundWorkers.Hangfire`），`identity-management`（12,598 行，最大模块）没有专属测试项目，仅被 `Rbac.Web.Test` 间接覆盖。

---

## 当前已知状态

开源初期如实公示，避免"看起来比实际好"：

| 项 | 状态 |
|---|---|
| **CI** | 已在 `main` 上跑绿（`.NET` 1 个 job、`Quality Gate` 35 个 job 全部 success）。此前修掉的确定性错误共五处：引用不存在的 `E.ABP.sln`、SDK 装 9.0.x 与 `global.json` 冲突的 10.0.100、每次 push 都向公开 nuget.org 推包、`vue-unit` 的 `pnpm/action-setup` 排在 `setup-node` 之后导致 `cache: pnpm` 找不到可执行文件、以及 `FreeRedis` 测试真连 `127.0.0.1:6379` 而 workflow 没有服务容器 |
| **`SixLabors.ImageSharp` 3.1.12** | 有 **6 条已知 advisory（4 高危 + 2 中危）**。未升级是因为 3.2.0 在构建期强制校验 Six Labors 许可证，缺失时 `Release` 构建直接失败。**这是当前最该修的一项** |
| **可观测性** | 无 OpenTelemetry、无健康检查端点、无 Prometheus 指标。`compose.yaml` 中有 Loki/Grafana，但应用未接入 |
| **`chat-web` 健康检查** | 已修：改为与其余 7 个宿主一致的 `/dev/tcp` 端口探针。此前用 `dotnet --version`，只验证 dll 能加载，服务没起来也会被判为健康 |
| **命名遗留** | **313 个文件**仍使用 `namespace E.ABP.Framework.Rbac.*`（`module/` 下 261 个，`tests/` 下 52 个），源自已删除的 rbac 模块；`Rbac.Web.Test` 项目名同理。类名正常，不影响功能 |
| **文档** | 设计与运维文档集中在 `docs/`，但覆盖不全，部分模块无独立文档 |

作者主动记录的未完成项（路线图性质，非缺陷）：审计日志报表/导出、2FA、邮箱确认、社交登录、密码策略、表单构建器、验证码、CMS 版本历史与 SEO。

---

## 文档索引

| 文档 | 内容 |
|---|---|
| [`CONTRIBUTING.md`](CONTRIBUTING.md) | 贡献指南：环境、提交规范、改代码时必须同步的地方 |
| [`SECURITY.md`](SECURITY.md) | 安全策略与密钥约定 |
| [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md) | 全部第三方依赖及其许可证（含未声明的包） |
| [`docs/local-development.md`](docs/local-development.md) | 本地开发与服务启动 |
| [`docs/testing-matrix.md`](docs/testing-matrix.md) | 测试矩阵 |
| [`docs/cms-module-architecture.md`](docs/cms-module-architecture.md) | CMS 模块架构 |
| [`docs/cms-standard-design-and-gap-analysis.md`](docs/cms-standard-design-and-gap-analysis.md) | CMS 标准设计与差距分析 |
| [`docs/tenant-migration-retry-runbook.md`](docs/tenant-migration-retry-runbook.md) | 租户迁移重试运维手册 |

---

## 许可

本项目采用 **[Apache License 2.0](LICENSE)**。

完整清单（72 个直接依赖，逐个标注许可证）见 [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md)。
该表由 [`tools/testing/generate-notices-table.py`](tools/testing/generate-notices-table.py)
从 `.csproj` 与本地 NuGet 缓存的 `.nuspec` 生成，不手写。其中需要特别注意的：

- **ABP Framework**（全部 24 个 `Volo.Abp.*` 包）采用 **LGPL-3.0-only**。本项目仅通过 NuGet
  引用，未复制其源码。LGPL-3.0 全文见 [`LICENSES/LGPL-3.0.txt`](LICENSES/LGPL-3.0.txt)。
- **Hangfire.Core** 是 **LGPL-3.0 与商业许可的双许可**（不是 MIT）；
  **Hangfire.Redis.StackExchange** 采用 **LGPL-3.0-or-later**。
- **SixLabors.ImageSharp** 采用 **Six Labors Split License 1.0**（非 OSI 批准）。按其条款，
  满足「为开源/源码可见软件消费」「作为传递依赖消费」「作为直接依赖且消费方年营收低于
  100 万美元」「作为直接依赖且消费方为非营利组织」四者之一即按 Apache-2.0 授权。
  本仓库以 Apache-2.0 发布，命中第一条；**闭源分发者需自行核对**是否命中其余三条。
- **Vue 3 管理后台**（`vue3-element-admin-ts/`）派生自 [vue3-element-admin](https://gitee.com/youlaiorg/vue3-element-admin)（MIT，有来开源组织）与 [vue-element-admin](https://github.com/PanJiaChen/vue-element-admin)（MIT，PanJiaChen），其许可证声明见 [`vue3-element-admin-ts/LICENSE`](vue3-element-admin-ts/LICENSE)。
- `framework/E.ABP.Framework.AspNetCore/UnifyResult/` 下 10 个文件中有 **8 个**来自
  SqlSugar 生态（百小僧 / 百签科技），保留了上游 MIT 版权头。
- ⚠️ **有 4 个包的 `.nuspec` 未声明许可证**（既无 `<license>` 也无 `<licenseUrl>`），
  其中只有 2 个会随产品分发（阿里云短信 SDK、`FreeRedis.DistributedCache`）。
  `THIRD-PARTY-NOTICES.md` 如实列出而非代为推断 —— 二次分发前请自行向上游确认。
  本项目的 ORM **`SqlSugarCore` 不在其列**：它经 `<licenseUrl>` 声明为 Apache-2.0。

## 贡献

见 [`CONTRIBUTING.md`](CONTRIBUTING.md)。提交前建议先启用 git 钩子：

```bash
./tools/testing/install-git-hooks.sh   # git config core.hooksPath .githooks
```

仓库带了 `.githooks/`（提交信息格式校验 + 前端 lint-staged），但 **git 默认不会使用它**，
需要显式指定一次。不启用也能提交，只是少了这层校验。

安全相关问题请走私密报告，见 [`SECURITY.md`](SECURITY.md)。