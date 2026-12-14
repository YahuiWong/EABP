# EABP 本地联调指南

## 推荐方式
```bash
./tools/testing/start-local-ui-stack.sh
```

该脚本会按顺序启动以下本地源码服务，并写入 `.tmp/local-run/*.log`：
- `admin-web` `:19001`
- `cms-web` `:19002`
- `cms-site-web` `:19005`
- `gateway-web` `:19000`
- `vue3-admin` `:3010`

脚本内已固化本地联调所需关键参数：
- `EventBus__Mode=InMemory`
- `EventBus__FallbackToInMemoryWhenMqUnavailable=true`
- `RbacOptions__EnableCaptcha=false`

停止本地联调栈：
```bash
./tools/testing/stop-local-ui-stack.sh
```

## 手工启动
```bash
ASPNETCORE_ENVIRONMENT=Development \
EventBus__Mode=InMemory \
EventBus__FallbackToInMemoryWhenMqUnavailable=true \
RbacOptions__EnableCaptcha=false \
  dotnet run --project module/admin/E.ABP.Modules.Admin.Web/E.ABP.Modules.Admin.Web.csproj

ASPNETCORE_ENVIRONMENT=Development \
EventBus__Mode=InMemory \
EventBus__FallbackToInMemoryWhenMqUnavailable=true \
  dotnet run --project module/cms/E.ABP.Modules.Cms.Web/E.ABP.Modules.Cms.Web.csproj

ASPNETCORE_ENVIRONMENT=Development \
EventBus__Mode=InMemory \
EventBus__FallbackToInMemoryWhenMqUnavailable=true \
  dotnet run --project module/cms-site/E.ABP.Modules.Cms.Site.Web/E.ABP.Modules.Cms.Site.Web.csproj

ASPNETCORE_ENVIRONMENT=Development \
  dotnet run --project module/gateway/E.ABP.Modules.Gateway.Web/E.ABP.Modules.Gateway.Web.csproj

pnpm --dir vue3-element-admin-ts dev --host 127.0.0.1 --port 3010
```

## 本地回归
- API-assisted 本地回归：`pnpm --dir vue3-element-admin-ts test:e2e:api-assisted:local`
- 用户旅程本地回归：`pnpm --dir vue3-element-admin-ts test:e2e:user:local`
- 分层本地回归：`pnpm --dir vue3-element-admin-ts test:e2e:local:layered`

## Compose 一键联调
```bash
docker compose up -d --build
docker compose --profile init up dev-init
```

## 常用地址
- Admin: `http://127.0.0.1:19001`
- CMS: `http://127.0.0.1:19002`
- CMS Site: `http://127.0.0.1:19005`
- Gateway: `http://127.0.0.1:19000`
- Vue Admin: `http://127.0.0.1:3010`（本地源码） / `http://127.0.0.1:8082`（compose）
- RabbitMQ 管理台: `http://127.0.0.1:15672`
- Grafana: `http://127.0.0.1:3001`

## 常见问题
- 登录接口 404/500：优先检查前端代理地址、`gateway` 是否启动，以及 `admin-web` 是否关闭了本地验证码要求。
- WebSocket 预连接告警：确认 `module/admin/.../appsettings.Development.json` 与 `module/gateway/.../appsettings.json` 已包含 `3010` 和 `127.0.0.1:3010` 的 CORS 白名单。
- 租户迁移失败：检查对应服务连接字符串、DbMigrator.Host 日志、RabbitMQ 消息是否已投递。
- CMS 跨服务接口失败：检查 Gateway 路由和 CMS/CMS Site Host 健康状态。
- Docker Desktop `input/output error`：优先切换到上述本地源码联调链路，待宿主磁盘和 Docker content store 恢复后再回到 compose 验证。

## 相关文档
- 测试项目与覆盖分布：`docs/testing-matrix.md`
- 租户迁移重试运维手册：`docs/tenant-migration-retry-runbook.md`
- 项目总览与快速开始：[`../README.md`](../README.md)
