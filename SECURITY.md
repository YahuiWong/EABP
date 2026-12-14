# 安全策略

## 报告漏洞

**请不要在公开的 Issue 里披露安全漏洞。**

请通过 GitHub 的私下报告通道提交：打开本仓库的 **Security** 标签页 →
**Report a vulnerability**（即 GitHub Security Advisories 的私密报告）。这样只有
仓库维护者能看到内容，不会在修复前公开。

本文件刻意不写任何邮箱地址 —— 公开仓库里的邮箱会被采集脚本收走，那不是有效的
联系方式，只是一个垃圾邮件靶子。

---

## 支持版本

本项目处于 Early MVP 阶段，**只有 `main` 分支受支持**。不提供针对历史版本的
安全维护。

---

## 已知的安全相关状况

如实公示，不隐瞒：

| 项 | 状况 |
|---|---|
| **`SixLabors.ImageSharp` 3.1.12** | 存在 **6 条已知 advisory（4 高危 + 2 中危）**。未升级是因为 3.2.0 在构建期强制校验 Six Labors 许可证，缺失时 `Release` 构建直接失败。**这是当前最该修的一项** |
| **JWT 签名密钥** | 仓库内**不存在任何硬编码默认密钥**。缺失时行为分环境：`Development` 下自动生成一次性临时密钥并告警；其它环境**启动即失败**。详见下文 |
| **可观测性** | 无 OpenTelemetry、无健康检查端点、无 Prometheus 指标。`compose.yaml` 中有 Loki/Grafana，但应用未接入 |
| **`chat-web` 健康检查** | 已修：改为 `/dev/tcp` 端口探针，与其余宿主一致。此前用 `dotnet --version`，只验证 dll 能加载 |

---

## 密钥与凭据约定

本项目对凭据的处理方式，贡献者需要知道：

### JWT 签名密钥

由 `framework/E.ABP.Framework.AspNetCore/Security/JwtSigningKeyGuard.cs` 统一处理：

| 环境 | 行为 |
|---|---|
| `ASPNETCORE_ENVIRONMENT=Development` | 自动生成 512 位一次性密钥并记录告警。**重启后此前签发的 JWT 全部失效**，开发环境可接受 |
| 其它（含生产） | **抛异常终止启动** —— 宁可起不来，也不要带着无人知晓的密钥对外服务 |

生成密钥：

```bash
openssl rand -base64 64
```

通过环境变量注入，**不要写进 `appsettings.json`**：

```
JwtOptions__SecurityKey
RefreshJwtOptions__SecurityKey
```

### 其它凭据

`compose.yaml` 中的数据库、LDAP、Grafana 等凭据均支持通过环境变量覆盖，模板见
[`.env.example`](.env.example)。默认值仅供本地开发，**生产部署必须覆盖**。

---

## 绝对不要提交的内容

以下几项一旦入库就等于泄露，且 `.gitignore` 已覆盖 —— 但请用 `git status` 自己确认，
不要假设：

| 路径 | 是什么 |
|---|---|
| `.docker-runtime/dpkeys/*/key-*.xml` | ASP.NET Core DataProtection 密钥环（当前 6 个）。泄露后可伪造会话与 antiforgery token |
| `.docker-runtime/openldap/config/` | OpenLDAP 配置 |
| `.docker-runtime/grafana/grafana.db` | Grafana 数据库，含已配置的告警联系人与数据源凭据 |
| `yi-abp-dev.db`、`api.log` | 本地运行产物 |
| `.claude/settings.local.json` | 本地工具配置 |
| `sixlabors.lic` | Six Labors 个人许可证凭据 |
| `.env` | 本地环境覆盖（`.env.example` 才入库） |
| 任何 `appsettings*.json` 里的真实密钥 | 仓库内的 JWT 密钥已全部置空；测试配置里保留的是 `eabp-test-only-…-not-for-production-…` 这类**合成值**，请保持这一约定 |

---

## 分发提醒

**如果你要 fork 或重新分发本仓库，请用 `git clone` / `git push`，不要用 ZIP 归档。**

工作目录里存在若干**未被 git 跟踪、但确实存在于磁盘上**的敏感文件
（DataProtection 密钥环、OpenLDAP 配置、`grafana.db`、`api.log` 等）。
它们被 `.gitignore` 排除，因此不会进入 git 历史；但**打包成 ZIP/tar 时会一并带走**。

---

## 第三方组件许可

见 [`THIRD-PARTY-NOTICES.md`](THIRD-PARTY-NOTICES.md)。其中若干包的 `.nuspec`
**未声明许可证**（包括本项目的 ORM `SqlSugarCore`），已如实列出而非代为推断。
二次分发前请自行向上游确认。