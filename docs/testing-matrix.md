# EABP 测试执行矩阵

## 测试分层
- 后端单元测试：领域逻辑、仓储、迁移调度、事件处理
- 前端单元测试：API 封装、工具函数、轻量组件逻辑
- Playwright 本地源码联调：针对本地 `vite + source host` 拓扑
- Playwright Compose 集成联调：针对 `gateway + admin + cms + postgres + rabbitmq + vue3-admin`

## 命令
```bash
# 后端
DOTNET_CLI_TELEMETRY_OPTOUT=1 dotnet test

# 前端单元
pnpm --dir vue3-element-admin-ts test:unit

# 本地联调回归
pnpm --dir vue3-element-admin-ts test:e2e:local

# Compose 集成回归（常规 UI/跨服务）
pnpm --dir vue3-element-admin-ts test:e2e:compose

# Compose CMS 专项门禁
pnpm --dir vue3-element-admin-ts test:cms:compose
./tools/testing/run-cms-quality-gate.sh

# Compose 租户迁移闭环（会重启 DbMigrator）
pnpm --dir vue3-element-admin-ts test:e2e:compose:tenant

# Compose 全量
pnpm --dir vue3-element-admin-ts test:e2e:compose:full
```

## 拓扑
- `test:e2e:local`
  - 前端: `http://127.0.0.1:3010`
  - Admin Host: `http://127.0.0.1:19011`
- `test:e2e:compose`
  - 前端: `http://127.0.0.1:8082`
  - Gateway: `http://127.0.0.1:19000`
  - Admin: `http://127.0.0.1:19001`
  - CMS: `http://127.0.0.1:19002`
  - 租户迁移目标库连接: `Host=postgres;Port=5432;...`，因为迁移执行发生在容器内部
- `test:cms:compose` / `run-cms-quality-gate.sh`
  - 覆盖 CMS 后端应用测试、前端 API 单测、CMS 管理台 CRUD 回归、站点展示与互动回归
  - 依赖 Compose 中的 `cms-web`、`cms-site-web`、`gateway-web`、`vue3-admin` 已可访问

## 建议执行顺序
1. 后端单元测试
2. 前端单元测试
3. 若变更集中在 CMS，优先执行 `pnpm --dir vue3-element-admin-ts test:cms:compose` 或 `./tools/testing/run-cms-quality-gate.sh`
4. 目标领域 Playwright 回归
5. 租户迁移/DbMigrator 变更时，单独执行 `test:e2e:compose:tenant`
6. 需要时补充 Compose 初始化与手工抽查
