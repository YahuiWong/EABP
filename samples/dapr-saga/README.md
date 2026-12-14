# E.ABP + Go + Dapr Saga Demo

这个示例演示了一个最小可运行的跨语言 Saga：

- E.ABP 发起订单 Saga（`saga.order.created`）。
- Go 库存服务消费事件并回写结果：
  - 成功：`saga.inventory.reserved`
  - 失败：`saga.inventory.rejected`
- E.ABP 收到拒绝后发出补偿：`saga.inventory.release`
- Go 收到补偿后回写：`saga.inventory.compensated`

## 目录

- `go-inventory-service/`: Go 示例服务（含单元测试）
- `components/`: Dapr 组件（Redis pubsub + state store）
- `scripts/`: 本地启动脚本

## 前置条件

- .NET SDK 9
- Go 1.25+
- Dapr CLI + Runtime
- Docker

## 1. 启动 Redis

```bash
./samples/dapr-saga/scripts/start-redis.sh
```

## 2. 启动 E.ABP（带 Dapr sidecar）

```bash
./samples/dapr-saga/scripts/run-eabp-with-dapr.sh
```

## 3. 启动 Go 库存服务（带 Dapr sidecar）

```bash
./samples/dapr-saga/scripts/run-go-inventory-with-dapr.sh
```

## 4. 发起 Saga

成功链路：

```bash
curl -s -X POST 'http://127.0.0.1:19001/api/app/saga-demo/start' \
  -H 'Content-Type: application/json' \
  -d '{"orderNumber":"SO-9001","productCode":"SKU-1","quantity":2,"forceReject":false}'
```

补偿链路：

```bash
curl -s -X POST 'http://127.0.0.1:19001/api/app/saga-demo/start' \
  -H 'Content-Type: application/json' \
  -d '{"orderNumber":"SO-9002","productCode":"REJECT-SKU","quantity":1,"forceReject":true}'
```

查询状态：

```bash
curl -s 'http://127.0.0.1:19001/api/app/saga-demo/latest?maxResultCount=10'
```

## 5. 运行单元测试

后端：

```bash
dotnet test tests/E.ABP.Modules.SagaManagement.Application.Test/E.ABP.Modules.SagaManagement.Application.Test.csproj
```

Go：

```bash
cd samples/dapr-saga/go-inventory-service && go test ./...
```

## 说明

- 该示例重点展示 Saga 事件流和补偿，不依赖 SignalR。
- E.ABP 端状态默认使用内存 Store，适合演示。生产建议接入持久化状态（数据库或 Dapr state store）。
- Dapr 订阅端点通过 `MapSubscribeHandler()` 自动暴露给 sidecar。
