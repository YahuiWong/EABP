# 贡献指南

感谢你有兴趣参与。本仓库是个人作品集性质的项目，接受 Issue 与 Pull Request。
本文只写**实际会拦住你的规则**，不写客套话。

---

## 环境要求

| 项 | 版本 | 说明 |
|---|---|---|
| .NET SDK | `10.0.100` | `global.json` 锁定了 SDK，`rollForward: latestMinor`。**装 9.x 会被直接拒绝**，不是警告 |
| Node | 20+ | 前端 |
| 包管理器 | pnpm | 前端用 pnpm，不要用 npm/yarn |
| Docker | 可选 | 仅用于跑基础设施 |

构建与测试：

```bash
dotnet restore E.ABP.slnx
dotnet build   E.ABP.slnx -c Release
dotnet test    E.ABP.slnx -c Release
```

注意仓库只有 `E.ABP.slnx`（新式解决方案格式），**没有 `.sln`**。

---

## 提交前必须启用的钩子

仓库带了 `.githooks/`，但 **git 默认不会用它** —— 需要显式指定一次：

```bash
./tools/testing/install-git-hooks.sh      # 等价于 git config core.hooksPath .githooks
```

启用后：

- `commit-msg` 会用 `tools/testing/validate-commit-msg.mjs` 校验提交信息格式
- `pre-commit` 会对前端改动跑 `lint-staged`

不启用也能提交，只是少了这层校验。

---

## 提交信息格式

必须是 Conventional Commits：

```
<type>(<可选 scope>)?!: <描述，1~100 字符>
```

`type` 只能是：`feat` `fix` `refactor` `test` `docs` `chore` `build` `ci` `perf` `style` `revert`。

```
feat(compose): harden ui dataflow regression and runtime gates
fix(menu): handle existing menu form backfill
```

---

## 改动代码时，这几处必须跟着改

这是本仓库最容易腐烂的地方，且都有机械校验兜底：

### 1. 新增项目 → 加进 `E.ABP.slnx`

`slnx` 收录的项目数必须等于磁盘上的 csproj 数。不相等时
`tools/testing/verify-doc-claims.sh` 会失败。

### 2. 新增/移除依赖 → 更新 `THIRD-PARTY-NOTICES.md`

依赖清单在 `<!-- DEPENDENCY_TABLE_START -->` 与 `<!-- DEPENDENCY_TABLE_END -->`
两个标记之间。校验脚本会**双向**比对：

- 有 `.csproj` 引用却没登记进声明表 → 失败
- 声明表里有、但已无人引用 → 失败

### 3. 改了 README 里的数字 → 跑校验脚本

```bash
./tools/testing/verify-doc-claims.sh
```

README 里有大量「26 个模块」「50 条依赖」「88 个 .vue」这类断言。这个脚本从代码
实时重算并逐条比对，不符就非零退出。

> 为什么这么较真：这个项目真实发生过 —— 一次加守卫代码的改动，让 5 处模块行数
> 和 1 处测试条数集体过期，而当时没有任何东西能发现。**文档里的数字如果没有
> 机械校验守着，就一定会漂。**

唯一不校验的数字是**测试总条数** —— 它需要先跑完 `dotnet test`，代价太高。因此
README 里刻意不写死这个数，只写「以最近一次 `dotnet test` 为准」。请不要把它加回去。

### 4. 新增模块 → 补全 `module/` 下的五层结构

```
E.ABP.Modules.<Name>.Domain.Shared
E.ABP.Modules.<Name>.Domain
E.ABP.Modules.<Name>.Application.Contracts
E.ABP.Modules.<Name>.Application
E.ABP.Modules.<Name>.SqlSugarCore
```

依赖方向自上而下，`Domain` 不得依赖任何基础设施。架构约束由
`tests/E.ABP.Framework.Architecture.Test` 守住。

---

## 不要提交的东西

以下已在 `.gitignore` 中，但值得单独说明，因为踩过坑：

- **`.docker-runtime/dpkeys/`** —— ASP.NET Core DataProtection 密钥环。**绝不可入库**
- **任何 JWT 签名密钥** —— 仓库内不允许出现硬编码默认值。开发环境由
  `JwtSigningKeyGuard` 自动生成临时密钥，生产环境缺密钥会**直接启动失败**
- **`sixlabors.lic`** —— Six Labors 个人许可证凭据
- **`/.env`** —— 本地环境覆盖。`.env.example` 才是该入库的模板

---

## Pull Request

1. 一个 PR 只做一件事。混装重构与功能会让 review 变成猜谜。
2. 提交信息符合上述格式，且**一个提交一个意图**。
3. `dotnet build` 与 `dotnet test` 必须全绿。
4. 改了公开文档中的数字，`verify-doc-claims.sh` 必须通过。
5. 涉及行为变更时，请说明**为什么**，而不只是改了什么。

---

## 已知未修项

见 [`README.md`](README.md) 的「当前已知状态」一节。提交 PR 前建议先扫一眼，
避免重复劳动。其中 `SixLabors.ImageSharp` 的 advisory 是当前最该修的一项。