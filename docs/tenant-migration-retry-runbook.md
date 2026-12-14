# 租户迁移失败重试操作手册

## 场景
当租户为某服务配置了新的数据库连接字符串后，Admin 会发布迁移请求，目标服务的 `DbMigrator.Host` 消费消息并执行数据库结构初始化与数据种子。若连接错误或目标数据库不可达，迁移记录会进入失败状态。

## 操作步骤
1. 进入 `#/system/tenant`。
2. 选择目标租户，切换到 `DbMigrator` 页签。
3. 在同步记录表中定位 `Failed` 记录。
4. 查看 `最后错误` 字段，确认是连接错误、权限错误还是迁移脚本错误。
5. 切换到 `连接配置` 页签，修正对应服务和连接名的连接字符串。
6. 回到 `DbMigrator` 页签执行 `重试` 或 `强制重试`。
7. 观察同步记录状态是否流转为 `Running` -> `Succeeded`。

## 判定标准
- `currentVersion` 被刷新
- `completedAt` 有值
- `lastError` 为空或已清除
- 目标服务库中出现对应模块表

## 排查顺序
1. `docker compose logs -f admin-db-migrator cms-db-migrator`
2. `docker compose logs -f admin-web cms-web gateway-web`
3. RabbitMQ 队列堆积、重复消费、死信情况
4. PostgreSQL 数据库是否实际创建并可连通
