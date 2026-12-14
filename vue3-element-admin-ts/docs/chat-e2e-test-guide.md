# Chat 模块 Playwright E2E 测试指南

## 前置条件

1. Docker 已安装并运行
2. 确保 8082 端口未被占用

## 启动服务

```bash
# 启动所有服务（包括 chat-web）
docker compose up -d chat-db-migrator chat-web gateway-web vue3-admin

# 等待服务就绪
sleep 60
```

## 运行 Playwright 测试

### 方式一：在本地运行（需要前端服务）

```bash
cd vue3-element-admin-ts

# 安装依赖（如果尚未安装）
pnpm install

# 运行所有 chat 相关测试
npm run test:e2e -- --grep "chat"

# 或者只运行特定测试
npx playwright test tests/e2e/chat.spec.ts

# 带 UI 模式运行
npx playwright test tests/e2e/chat.spec.ts --ui
```

### 方式二：在 Docker 中运行

```bash
# 构建并运行测试容器
docker compose --profile chat-test up

# 或者使用 docker run
docker run --rm \
  -e PLAYWRIGHT_LOGIN_EMAIL=admin@example.com \
  -e PLAYWRIGHT_LOGIN_PASSWORD=123456 \
  -e BASE_URL=http://localhost:8082 \
  eabp/chat-test-runner:local
```

## 测试用例说明

### 1. 私聊消息发送/接收流程
- 访问聊天页面
- 创建私聊会话
- 发送消息并验证持久化
- 验证回复消息功能

### 2. 消息历史分页
- 发送多条消息（25+）
- 验证只显示最近的消息
- 实现滚动加载更多

### 3. 标记消息为已读
- 发送消息
- 进入聊天页面
- 验证未读数更新
- 点击会话后验证未读数清零

### 4. WebSocket 新消息通知
- 访问聊天页面
- 等待 WebSocket 连接
- 发送消息触发通知
- 验证通知显示

### 5. 未读消息计数更新
- 发送多条消息（3条）
- 验证会话列表显示未读数
- 点击会话后验证未读数清零

## 故障排除

### 连接被拒绝 (ECONNREFUSED)
- 检查前端服务是否运行：`docker ps | grep vue3-admin`
- 检查端口占用：`lsof -i :8082`
- 重启服务：`docker compose restart vue3-admin`

### WebSocket 连接失败
- 检查 chat-web 服务日志：`docker logs eabp-chat-web`
- 验证 WebSocket 端点配置

### 测试超时
- 增加超时时间：`npx playwright test --timeout=60000`
- 检查网络连接

## 查看测试报告

```bash
# 生成 HTML 报告
npx playwright show-report

# 查看视频记录
ls tests/e2e/test-results/
```
