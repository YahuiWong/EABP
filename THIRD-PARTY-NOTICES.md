# 第三方组件声明

本文件列出 E.ABP 直接引用的第三方组件及其许可证。

> **关于本文件的准确性口径（重要）**
>
> 下面的依赖清单**由 [`tools/testing/generate-notices-table.py`](tools/testing/generate-notices-table.py)
> 生成**，不手写。它从各 `.csproj` 的 `<PackageReference>` 解析包名与版本，再从本地
> NuGet 缓存的 `.nuspec` 读许可证声明。这样做的目的是让声明可核验、可复现：
> 任何人都能 `dotnet restore` 后重跑同一个脚本比对。
>
> nuspec 声明许可证有**两种互斥的写法**，脚本两种都认：
>
> - `<license>` —— SPDX 表达式，例如 `<license>MIT</license>`
> - `<licenseUrl>` —— 许可证正文或标识的 URL，例如 `https://licenses.nuget.org/MIT`
>
> 本仓库的 72 个直接依赖**全部使用 `<licenseUrl>`，没有一个使用 `<license>`**。
> 这一点值得写明：早先本文件只查了 `<license>`，于是把 69 个已声明的包误判成
> 「未声明」，还把一个只存在于 XML 注释行里的包当成了真实依赖。脚本现在会剥掉
> XML 注释再解析，避免同一类错误复发。
>
> 由此带来一个如实的结果：**仍有 4 个包两种写法都没有**（见下文「未声明许可证的包」
> 一节）。本文件不会替它们「补」一个看起来合理的许可证 —— 那正是开源项目最容易
> 埋雷的地方。若你打算二次分发，请自行向上游确认。

---

## 本项目

E.ABP 整体采用 **[Apache License 2.0](LICENSE)**。

需要特别注意：本项目**依赖** LGPL-3.0 授权的 [ABP Framework](https://abp.io)。
本项目仅通过 NuGet **引用** ABP，未复制、修改或静态链接其源码。LGPL-3.0 全文见
[`LICENSES/LGPL-3.0.txt`](LICENSES/LGPL-3.0.txt)。

---

## 前端派生作品声明

`vue3-element-admin-ts/` 派生自以下两个上游项目，均按 MIT 授权，其版权声明保留在
[`vue3-element-admin-ts/LICENSE`](vue3-element-admin-ts/LICENSE)：

| 上游 | 许可证 | 版权人 |
|---|---|---|
| [vue3-element-admin](https://gitee.com/youlaiorg/vue3-element-admin) | MIT | 有来开源组织（youlaiorg） |
| [vue-element-admin](https://github.com/PanJiaChen/vue-element-admin) | MIT | PanJiaChen |

---

## 核心框架：ABP Framework

下列 **24 个** `Volo.Abp.*` 包均为 **LGPL-3.0-only**（版本 9.3.7）。
完整包名见下方依赖清单。

LGPL-3.0 第 4 条允许「组合作品」在满足相应条件下分发；本项目的许可证中**不包含任何
禁止逆向工程的条款** —— 那会与 LGPL-3.0 第 4 条冲突，因此特意避免。

---

## 源码级引用（非 NuGet）

`framework/E.ABP.Framework.AspNetCore/UnifyResult/` 目录下共 10 个文件，其中 **8 个**
保留了上游 **MIT** 版权头，版权人为 **百小僧 / 百签科技（广东）有限公司**（SqlSugar 生态）：

```
ExceptionMetadata.cs
Fiters/FriendlyExceptionFilter.cs
IUnifyResultProvider.cs
NonUnifyAttribute.cs
Providers/RESTfulResultProvider.cs
RESTfulResult.cs
UnifyResultSettingsOptions.cs
ValidationMetadata.cs
```

另外 2 个文件（`UnifyResultExtensions.cs`、`Fiters/SucceededUnifyResultFilter.cs`）为项目
自行编写，不含上游版权头。

---

## 未声明许可证的包

判据：`.nuspec` 里**既没有 `<license>` 也没有可用的 `<licenseUrl>`**，包内也没有
许可证文件。（`<licenseUrl>` 若指向 NuGet 的弃用占位符 `aka.ms/deprecateLicenseUrl`，
等同于没声明 —— `Microsoft.VisualStudio.Azure.Containers.Tools.Targets` 就是这种情况。）

共 **4 个包**，其中只有 2 个会随产品分发：

| 包 | 版本 | 被谁引用 | 是否随产品分发 |
|---|---|---|---|
| `AlibabaCloud.SDK.Dysmsapi20170525` | 2.0.24 | `IdentityManagement.Domain`（阿里云短信） | **是** |
| `FreeRedis.DistributedCache` | 1.5.2 | `E.ABP.Framework.Caching.FreeRedis` | **是** |
| `Microsoft.VisualStudio.Azure.Containers.Tools.Targets` | 1.23.0 | `Admin.Web`（Docker 容器工具） | 否，构建期 targets |
| `NetArchTest.Rules` | 1.3.2 | `Framework.Architecture.Test` | 否，仅测试 |

> 若你打算二次分发本仓库，上表前两行需要向上游确认授权方式 —— 它们是**会进产品**
> 却没有许可证声明的依赖。后两行只在构建期与测试期使用，不随产品分发。
>
> 本文件不会替这 4 个包「补」一个许可证。

---

## 许可证列非 SPDX 标识的包

有 5 个包的 `<licenseUrl>` 不是 SPDX 标识 —— 要么指向上游仓库的 LICENSE 正文，
要么是 NuGet 的弃用占位符。机械解析只能给出 URL 或文件名，给不出许可证名称。

下表的许可证名称是**逐个读过上游许可证正文**后人工判定的，不是推断，判定依据
一并列出。这些条目固化在 `generate-notices-table.py` 的 `VERIFIED_LICENSES` 里；
**升级这些包的版本时脚本会把它们重新列进「需人工判读」**，不会因为这里写了就永远沉默。

| 包 | 版本 | 许可证 | 判定依据 |
|---|---|---|---|
| `Hangfire.Core` | 1.8.18 | LGPL-3.0-or-later（或商业订阅许可，双许可） | 包内 `LICENSE.md`：multi-licensed under LGPL v3 或商业许可；另附 `COPYING`(GPL-3.0)、`COPYING.LESSER`(LGPL-3.0)、`LICENSE_STANDARD`、`LICENSE_ROYALTYFREE` |
| `IPTools.China` | 1.6.0 | MIT | `<licenseUrl>` 指向上游 LICENSE，正文首行 MIT License (c) 2018 Zhiqiang Li |
| `NSubstitute.Analyzers.CSharp` | 1.0.17 | MIT | 包内 `LICENSE.md` 首行：MIT License, (c) 2018 Tomasz Podolak |
| `SixLabors.ImageSharp` | 3.1.12 | Six Labors Split License 1.0 | 包内 `LICENSE` 首行：Six Labors Split License, Version 1.0, June 2022 |
| `TencentCloudSDK` | 3.0.1381 | Apache-2.0 | `<licenseUrl>` 指向上游 LICENSE，正文为 Apache License Version 2.0 |

> `SixLabors.ImageSharp` 的 Split License 不是 OSI 批准的许可证。按包内 `LICENSE`
> 第 33–41 行，满足下列**任一**条件即按 Apache-2.0 授权，否则落入 Six Labors 商业许可：
>
> 1. 为开源或 source-available 许可的软件消费该成果；
> 2. 作为**传递**包依赖消费；
> 3. 作为**直接**包依赖消费，且消费方是年营收低于 100 万美元的营利性公司/个人；
> 4. 作为直接包依赖消费，且消费方是非营利组织或注册慈善机构。
>
> 本仓库以 Apache-2.0 发布，ImageSharp 是直接包依赖，因此符合条件 1。
> **但这只约束本仓库自身的使用方式** —— 你的项目若以闭源方式分发，需要自行核对
> 是否落入条件 2–4，否则要取得 Six Labors 商业许可。
>
> 这一点与下文的安全公告要分开看：许可证问题已澄清，advisory 问题仍待处理。

---

## 已知安全公告（advisory）

如实公示，未隐瞒：

| 组件 | 版本 | 状况 |
|---|---|---|
| `SixLabors.ImageSharp` | 3.1.12 | 存在 **6 条已知 advisory（4 高危 + 2 中危）** |

未升级到 3.2.0+ 的原因是：该版本在构建期强制校验 Six Labors 许可证，缺失许可证文件时
`Release` 构建直接失败。**这是当前最该修的一项**，而非可长期接受的状态。

---

## 依赖清单

下表**由 [`tools/testing/generate-notices-table.py`](tools/testing/generate-notices-table.py)
生成，请勿手工编辑标记之间的内容** —— 手改会在下一次生成时被覆盖。

```bash
# 需要本地 NuGet 缓存；用 NUGET_PACKAGES 指定，默认 ~/.nuget/packages
NUGET_PACKAGES=/path/to/nuget/packages ./tools/testing/generate-notices-table.py
```

脚本做三件事：

1. 从 `git ls-files '*.csproj'` 提取 `<PackageReference>`，**先剥掉 XML 注释** ——
   被注释掉的引用不是依赖；
2. 展开 `$(变量)`（取自各 `*.props`），版本解析不出来就直接报错退出，不输出半成品；
3. 从缓存里的 `.nuspec` 读许可证，`<license>` 与 `<licenseUrl>` 都认。

缓存里找不到的包会让脚本**整体失败**，而不是留一个空单元格 —— 半张表比没有表更危险。

<!-- DEPENDENCY_TABLE_START -->

| 包 | 版本 | 许可证 |
|---|---|---|
| `AlibabaCloud.SDK.Dysmsapi20170525` | 2.0.24 | (未声明) |
| `Casbin.NET` | 2.19.2 | Apache-2.0 |
| `coverlet.collector` | 8.0.0 | MIT |
| `Dapr.AspNetCore` | 1.17.3 | Apache-2.0 |
| `Dapr.Client` | 1.17.3 | Apache-2.0 |
| `DistributedLock.Redis` | 1.1.1 | MIT |
| `FreeRedis` | 1.5.5 | MIT |
| `FreeRedis.DistributedCache` | 1.5.2 | (未声明) |
| `Google.Protobuf` | 3.31.1 | BSD-3-Clause |
| `Grpc.AspNetCore` | 2.71.0 | Apache-2.0 |
| `Grpc.AspNetCore.Web` | 2.71.0 | Apache-2.0 |
| `Grpc.Core.Api` | 2.71.0 | Apache-2.0 |
| `Grpc.Net.Client` | 2.71.0 | Apache-2.0 |
| `Grpc.Net.Client.Web` | 2.71.0 | Apache-2.0 |
| `Grpc.Net.ClientFactory` | 2.71.0 | Apache-2.0 |
| `Hangfire.Core` | 1.8.18 | LGPL-3.0-or-later（或商业订阅许可，双许可） |
| `Hangfire.MemoryStorage` | 1.8.1.2 | Apache-2.0 |
| `Hangfire.Redis.StackExchange` | 1.12.0 | LGPL-3.0-or-later |
| `IPTools.China` | 1.6.0 | MIT |
| `Lazy.Captcha.Core` | 2.2.2 | MIT |
| `Mapster` | 7.4.0 | MIT |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | 9.3.7 | MIT |
| `Microsoft.AspNetCore.OpenApi` | 9.0.3 | MIT |
| `Microsoft.NET.Test.Sdk` | 18.3.0 | MIT |
| `Microsoft.OpenApi` | 1.6.23 | MIT |
| `Microsoft.VisualStudio.Azure.Containers.Tools.Targets` | 1.23.0 | (未声明) |
| `MiniExcel` | 1.42.0 | Apache-2.0 |
| `MySqlBackup.NET.MySqlConnector` | 2.6.5 | Unlicense |
| `MySqlConnector` | 2.6.1 | MIT |
| `NetArchTest.Rules` | 1.3.2 | (未声明) |
| `Newtonsoft.Json` | 13.0.4 | MIT |
| `NSubstitute` | 5.3.0 / 5.1.0 | BSD-3-Clause |
| `NSubstitute.Analyzers.CSharp` | 1.0.17 | MIT |
| `Scalar.AspNetCore` | 2.13.2 | MIT |
| `Serilog.AspNetCore` | 10.0.0 | Apache-2.0 |
| `Serilog.Sinks.Async` | 2.1.0 | Apache-2.0 |
| `Shouldly` | 4.3.0 | BSD-3-Clause |
| `SixLabors.ImageSharp` | 3.1.12 | Six Labors Split License 1.0 |
| `SkiaSharp.NativeAssets.Linux.NoDependencies` | 2.88.9 | MIT |
| `SQLitePCLRaw.lib.e_sqlite3` | 2.1.14 | Apache-2.0 |
| `SqlSugarCore` | 5.1.4.214 | Apache-2.0 |
| `System.Security.Cryptography.Pkcs` | 8.0.2 | MIT |
| `TencentCloudSDK` | 3.0.1381 | Apache-2.0 |
| `UAParser` | 3.1.47 | Apache-2.0 |
| `Volo.Abp.AspNetCore.Authentication.JwtBearer` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.AspNetCore.MultiTenancy` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.AspNetCore.Mvc` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.AspNetCore.Serilog` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.Autofac` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.BackgroundJobs` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.BackgroundJobs.Hangfire` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.BackgroundWorkers.Hangfire` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.Caching` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.Core` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.Data` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.Ddd.Application` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.Ddd.Application.Contracts` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.Ddd.Domain` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.Ddd.Domain.Shared` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.DistributedLocking` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.EventBus` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.EventBus.Abstractions` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.EventBus.RabbitMQ` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.Imaging.ImageSharp` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.Json` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.ObjectMapping` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.Swashbuckle` | 9.3.7 | LGPL-3.0-only |
| `Volo.Abp.TestBase` | 9.3.7 | LGPL-3.0-only |
| `xunit` | 2.9.3 | Apache-2.0 |
| `xunit.extensibility.execution` | 2.9.3 | Apache-2.0 |
| `xunit.runner.visualstudio` | 2.8.2 | Apache-2.0 |
| `Yarp.ReverseProxy` | 2.3.0 | MIT |

<!-- DEPENDENCY_TABLE_END -->