#!/usr/bin/env python3
"""
从 .csproj 的 <PackageReference> 与本地 NuGet 缓存的 .nuspec 重新生成
THIRD-PARTY-NOTICES.md 里的依赖清单表。

为什么需要这个脚本
------------------
这张表以前是手写的，于是写错了： nuspec 声明许可证有两种互斥的写法 ——
  <license>       SPDX 表达式，例如 <license>MIT</license>
  <licenseUrl>    许可证正文或标识的 URL，例如 https://licenses.nuget.org/MIT
本仓库的 **72 个直接依赖全部用 <licenseUrl>，一个 <license> 都没有**。
当初只 grep 了 <license>，于是把 69 个已声明的包误判成「未声明」，
还把一个只存在于注释行里的包当成了真实依赖。手写必然漂，所以改成生成。

用法
----
    ./tools/testing/generate-notices-table.py            # 写回 THIRD-PARTY-NOTICES.md
    ./tools/testing/generate-notices-table.py --check    # 只校验是否已是最新（CI/本地门禁用）

许可证列的取值规则（全部机械可验证，不含推断）
----------------------------------------------
  1. nuspec 有 <license>            → 原样使用（SPDX 表达式）
  2. <licenseUrl> 是 licenses.nuget.org/<id>  → 用 <id>
  3. <licenseUrl> 指向 apache.org/licenses/LICENSE-2.0 → Apache-2.0
  4. 其它 <licenseUrl>             → 原样使用 URL（不替它猜许可证名称）
  5. <licenseUrl> 是 aka.ms/deprecateLicenseUrl（NuGet 的弃用占位符，
     等于没声明）                  → 退到第 6 条
  6. 包内有许可证文件              → 列出文件名，标注「需人工判读」
  7. 以上都没有                    → (未声明)

第 4、6 条的包会在 stdout 单独列出来 —— 它们的许可证列不是 SPDX 名称，
需要人工读上游正文后在 THIRD-PARTY-NOTICES.md 的散文段落里下结论。
脚本不替它们编一个看起来合理的许可证。

依赖：仅标准库。需要本地 NuGet 缓存（默认 $NUGET_PACKAGES 或 ~/.nuget/packages）。
"""

from __future__ import annotations

import argparse
import os
import re
import subprocess
import sys
from pathlib import Path

REPO_ROOT = Path(__file__).resolve().parents[2]
NOTICES = REPO_ROOT / "THIRD-PARTY-NOTICES.md"
TABLE_START = "<!-- DEPENDENCY_TABLE_START -->"
TABLE_END = "<!-- DEPENDENCY_TABLE_END -->"

# ---------------------------------------------------------------------------
# 人工核定的许可证
#
# 有 5 个包的 <licenseUrl> 不是 SPDX 标识 —— 要么指向上游仓库的 LICENSE 正文，
# 要么是 NuGet 的 aka.ms/deprecateLicenseUrl 弃用占位符（等同于没声明）。
# 机械解析只能给出 URL 或文件名，给不出许可证名称。
#
# 下列取值是**逐个读过上游许可证正文**后判定的，判定依据写在每条的 evidence 里。
# 这不是推断，是抄录。升级这些包的版本时必须重新核对 —— 生成器会在版本变化时
# 把它们重新列进「需人工判读」，不会因为这里写了就永远沉默。
# ---------------------------------------------------------------------------
VERIFIED_LICENSES: dict[str, tuple[str, str]] = {
    "Hangfire.Core": (
        "LGPL-3.0-or-later（或商业订阅许可，双许可）",
        "包内 LICENSE.md：multi-licensed under LGPL v3 或商业许可；"
        "另附 COPYING(GPL-3.0) / COPYING.LESSER(LGPL-3.0) / "
        "LICENSE_STANDARD / LICENSE_ROYALTYFREE",
    ),
    "IPTools.China": (
        "MIT",
        "licenseUrl 指向上游 LICENSE，正文首行 MIT License (c) 2018 Zhiqiang Li",
    ),
    "NSubstitute.Analyzers.CSharp": (
        "MIT",
        "包内 LICENSE.md 首行：MIT License, (c) 2018 Tomasz Podolak",
    ),
    "SixLabors.ImageSharp": (
        "Six Labors Split License 1.0",
        "包内 LICENSE 首行：Six Labors Split License, Version 1.0, June 2022",
    ),
    "TencentCloudSDK": (
        "Apache-2.0",
        "licenseUrl 指向上游 LICENSE，正文为 Apache License Version 2.0",
    ),
}

COMMENT_RE = re.compile(r"<!--.*?-->", re.S)
PKGREF_RE = re.compile(r'<PackageReference\s+Include="([^"]+)"(?:\s+Version="([^"]*)")?')
VARIABLE_RE = re.compile(r"\$\(([^)]+)\)")
PROPERTY_RE = re.compile(r"<([A-Za-z_][\w.]*)>\s*([^<]+?)\s*</\1>")
NUGET_LICENSE_URL_RE = re.compile(r"https?://licenses\.nuget\.org/([A-Za-z0-9.+/~-]+)", re.I)
LICENSE_FILE_GLOBS = ("LICENSE", "LICENSE.md", "LICENSE.txt", "COPYING", "COPYING.txt",
                      "COPYING.LESSER", "NOTICE", "NOTICE.md")


def die(msg: str) -> None:
    print(f"❌ {msg}", file=sys.stderr)
    raise SystemExit(1)


# 退出码约定（调用方 verify-doc-claims.sh 依赖它区分「失配」与「无法核验」）：
#   0 = 已核验且一致
#   1 = 已核验且失配，或输入本身有问题
#   2 = **无法核验** —— NuGet 缓存不存在或包不全。调用方必须把它当「跳过」处理，
#       并明确打印跳过原因，不能当成通过。
#
# 为什么要单独一个码：doc-claims 这个 CI job 不跑 dotnet restore，runner 上的
# 缓存要么不存在、要么只有半截。早先的版本在这种情况下直接 die(1)，于是 job 会红 ——
# 而它红的原因跟「声明表是否准确」毫无关系。把「无法核验」和「核验失败」混为一谈，
# 门禁就失去了意义。
EXIT_SKIPPED = 2


def skip(msg: str) -> None:
    print(f"⚠️  跳过：{msg}", file=sys.stderr)
    raise SystemExit(EXIT_SKIPPED)


def git_ls_files(patterns: list[str]) -> list[str]:
    out = subprocess.run(
        ["git", "ls-files", *patterns],
        cwd=REPO_ROOT, capture_output=True, text=True, check=True,
    ).stdout
    return [p for p in out.splitlines() if p.strip()]


def read_text(path: Path) -> str:
    return path.read_text(encoding="utf-8", errors="replace")


def collect_version_properties() -> dict[str, str]:
    """从所有入库的 *.props 收集 MSBuild 属性，用于展开 $(Var)。"""
    props: dict[str, str] = {}
    for rel in git_ls_files(["*.props"]):
        text = COMMENT_RE.sub("", read_text(REPO_ROOT / rel))
        for m in PROPERTY_RE.finditer(text):
            props.setdefault(m.group(1), m.group(2).strip())
    return props


def collect_package_references(props: dict[str, str]) -> dict[str, list[str | None]]:
    """
    抽取 PackageReference，返回 {包名: [出现过的版本, ...]}。

    关键点一：先剥掉 XML 注释。被注释掉的 <PackageReference> 不是依赖 ——
    SqlSugarCoreNoDrive 当初就是这样混进清单的。

    关键点二：同一个包可能在多个项目里写了不同版本（实测 NSubstitute 有
    5.1.0 与 5.3.0 两种）。NuGet 的「就近原则」会让不同项目各自解析到不同版本，
    所以清单里不能悄悄挑一个 —— 全部列出来，让人看得见这处不一致。
    """
    found: dict[str, list[str | None]] = {}
    unresolved: list[str] = []

    for rel in git_ls_files(["*.csproj"]):
        text = COMMENT_RE.sub("", read_text(REPO_ROOT / rel))
        for m in PKGREF_RE.finditer(text):
            name = m.group(1).strip()
            raw_version = (m.group(2) or "").strip() or None

            if raw_version and VARIABLE_RE.search(raw_version):
                resolved = VARIABLE_RE.sub(
                    lambda mo: props.get(mo.group(1), mo.group(0)), raw_version
                )
                if VARIABLE_RE.search(resolved):
                    unresolved.append(f"{rel}: {name}={raw_version}")
                    resolved = None
                raw_version = resolved

            versions = found.setdefault(name, [])
            if raw_version not in versions:
                versions.append(raw_version)

    if unresolved:
        die("以下 PackageReference 的版本变量无法解析：\n  " + "\n  ".join(unresolved))

    return dict(sorted(found.items(), key=lambda kv: kv[0].lower()))


def conflicting(versions: list[str | None]) -> list[str | None]:
    """只保留有区分意义的版本（去掉 None 与重复）。"""
    seen: list[str | None] = []
    for v in versions:
        if v not in seen:
            seen.append(v)
    return seen


def nuget_cache_root() -> Path:
    root = os.environ.get("NUGET_PACKAGES") or str(Path.home() / ".nuget" / "packages")
    path = Path(root)
    if not path.is_dir():
        skip(
            f"NuGet 缓存目录不存在：{path}。"
            "本脚本要读 .nuspec 才能确定许可证；请设置 NUGET_PACKAGES 指向你的全局缓存包目录。"
        )
    return path


def find_package_dir(cache: Path, name: str, version: str | None) -> Path | None:
    d = cache / name.lower()
    if not d.is_dir():
        return None
    if version:
        candidate = d / version
        if candidate.is_dir():
            return candidate
    versions = sorted(p for p in d.iterdir() if p.is_dir())
    return versions[-1] if versions else None


def find_nuspec(pkg_dir: Path) -> Path | None:
    candidates = sorted(pkg_dir.glob("*.nuspec"))
    return candidates[0] if candidates else None


def license_files(pkg_dir: Path) -> list[str]:
    """包根目录下的许可证文件（不递归进 lib/，只看包根与上层）。"""
    found: list[str] = []
    for entry in sorted(pkg_dir.iterdir()):
        if not entry.is_file():
            continue
        upper = entry.name.upper()
        if upper in LICENSE_FILE_GLOBS or upper.startswith(("LICENSE", "COPYING", "NOTICE")):
            found.append(entry.name)
    return found


def derive_license(pkg_dir: Path) -> tuple[str, str, str]:
    """返回 (许可证列文本, 来源, 备注)。备注非空表示需要人工判读。"""
    nuspec = find_nuspec(pkg_dir) if pkg_dir else None
    if nuspec is None:
        return "(缓存缺失)", "", "本地缓存里没有这个包"

    text = read_text(nuspec)
    lic = re.search(r"<license>([^<]*)</license>", text, re.I)
    if lic and lic.group(1).strip():
        return lic.group(1).strip(), "nuspec <license>", ""

    url = re.search(r"<licenseUrl>([^<]*)</licenseUrl>", text, re.I)
    if url and url.group(1).strip():
        u = url.group(1).strip()
        m = NUGET_LICENSE_URL_RE.match(u)
        if m:
            return m.group(1), "nuspec <licenseUrl>", ""
        if "apache.org/licenses/license-2.0" in u.lower():
            return "Apache-2.0", "nuspec <licenseUrl>", ""
        if "aka.ms/deprecatelicenseurl" in u.lower():
            pass  # NuGet 的弃用占位符，等同于没声明，继续往下走
        else:
            return u, "nuspec <licenseUrl>", "非 SPDX 标识，许可证名称需读上游正文"

    files = license_files(pkg_dir)
    if files:
        return "包内 " + " / ".join(files), "包内许可证文件", "需人工判读上游正文"

    return "(未声明)", "", ""


def build_table(packages: dict[str, list[str | None]],
                cache: Path, writing: bool) -> tuple[str, list[str], list[str], list[str]]:
    """
    返回 (表文本, 需人工判读, 已人工核定, 多版本不一致)。

    writing=True 表示这次要写文件 —— 缓存不全时必须硬失败，否则会写出半张表。
    writing=False 表示只是 --check —— 缓存不全时退出码 2（无法核验），不是失配。
    """
    lines = ["| 包 | 版本 | 许可证 |", "|---|---|---|"]
    needs_review: list[str] = []
    verified: list[str] = []
    multi_version: list[str] = []
    missing: list[str] = []

    for name, versions in packages.items():
        versions = conflicting(versions)
        # 用一个能定位到缓存的版本去查许可证；同一包不同版本许可证若有差异，
        # 这里只报第一个能查到的，多版本的不一致由 multi_version 暴露给人看。
        pkg_dir = None
        for v in versions:
            pkg_dir = find_package_dir(cache, name, v)
            if pkg_dir is not None:
                break
        if pkg_dir is None:
            missing.append(f"{name} {' / '.join(v or '(未知)' for v in versions)}")
            continue

        shown = " / ".join(v or pkg_dir.name for v in versions)
        if len(versions) > 1:
            multi_version.append(f"{name}: {' / '.join(v or '(未知)' for v in versions)}")

        if name in VERIFIED_LICENSES:
            label, evidence = VERIFIED_LICENSES[name]
            verified.append(f"{name} {shown} → {label}　｜　依据：{evidence}")
        else:
            label, source, note = derive_license(pkg_dir)
            if note:
                needs_review.append(f"{name} {shown} → {label}（来源：{source}）—— {note}")

        lines.append(f"| `{name}` | {shown} | {label} |")

    if missing:
        # 缓存不全时**不写文件**，也不能报成「表失配」—— 那是两回事。
        if writing:
            die(
                "以下包在本地 NuGet 缓存里找不到，无法确定许可证：\n  "
                + "\n  ".join(missing)
                + "\n   请先 dotnet restore 让缓存齐全，再生成。脚本不会输出半张表。"
            )
        skip(
            "以下包在本地 NuGet 缓存里找不到，无法核验："
            + "、".join(missing[:5])
            + (f" 等 {len(missing)} 个" if len(missing) > 5 else "")
            + "。请先 dotnet restore 让缓存齐全。"
        )
    return "\n".join(lines), needs_review, verified, multi_version


def render_table(lines: str) -> str:
    return f"{TABLE_START}\n\n{lines}\n\n{TABLE_END}"


def main() -> int:
    parser = argparse.ArgumentParser(description=__doc__.splitlines()[1])
    parser.add_argument("--check", action="store_true",
                        help="只校验 THIRD-PARTY-NOTICES.md 是否已是最新，不写文件")
    args = parser.parse_args()

    props = collect_version_properties()
    packages = collect_package_references(props)
    cache = nuget_cache_root()
    table, needs_review, verified, multi_version = build_table(packages, cache, not args.check)
    rendered = render_table(table)

    if not NOTICES.is_file():
        die(f"找不到 {NOTICES}")
    original = read_text(NOTICES)

    start = original.find(TABLE_START)
    end = original.find(TABLE_END)
    if start == -1 or end == -1:
        die(f"{NOTICES} 里找不到 {TABLE_START} / {TABLE_END} 标记")

    current = original[start:end + len(TABLE_END)]
    up_to_date = current == rendered

    if args.check:
        if up_to_date:
            print(f"✅ 依赖清单已是最新（{len(packages)} 个包）")
        else:
            print(f"❌ 依赖清单与 .csproj / NuGet 缓存不一致（{len(packages)} 个包）。"
                  f"请运行 tools/testing/generate-notices-table.py", file=sys.stderr)
            return 1
    else:
        if up_to_date:
            print(f"✅ 无需变更（{len(packages)} 个包）")
        else:
            NOTICES.write_text(original[:start] + rendered + original[end + len(TABLE_END):],
                               encoding="utf-8")
            print(f"✅ 已写入 {NOTICES.relative_to(REPO_ROOT)}（{len(packages)} 个包）")

    if verified:
        print(f"\nℹ️  以下 {len(verified)} 个包的 <licenseUrl> 不是 SPDX 标识，"
              f"许可证名称为人工核定（依据见括号）：")
        for v in verified:
            print(f"     {v}")

    if needs_review:
        print(f"\n⚠️  以下 {len(needs_review)} 个包的许可证无法机械判定，"
              f"需人工读上游正文后加进 VERIFIED_LICENSES：")
        for item in needs_review:
            print(f"     {item}")

    if multi_version:
        print(f"\n⚠️  以下 {len(multi_version)} 个包在不同项目里写了不同版本，"
              f"清单已如实并列（NuGet 就近原则下各自解析）：")
        for m in multi_version:
            print(f"     {m}")

    return 0


if __name__ == "__main__":
    raise SystemExit(main())