#!/usr/bin/env bash
#
# verify-doc-claims.sh —— 机械核验 README 里的静态数字断言。
#
# 为什么需要这个脚本：
#   README 里有大量「26 个模块」「50 条依赖」「88 个 .vue」这样的数字断言。
#   没有任何东西守着它们时，改代码必然让文档悄悄失真 —— 本项目真实发生过：
#   一次加守卫代码的改动让 5 处行数与 1 处测试条数集体过期，而当时没有任何
#   门禁能发现。这不是粗心，是缺少机械核验。
#
# 设计原则（重要，改脚本前请先读）：
#   1. **数字从 README 里解析出来，再与实测值比对**，绝不在脚本里写死期望值。
#      写死期望值等于把断言抄一遍，README 改了脚本照样绿 —— 那是同义反复。
#   2. **同一个数字在 README 出现几次就校验几次。** 「26 个模块」出现在开头、
#      架构图、仓库结构、完成度四处，只改其中一处也必须被抓出来。
#   3. 口径以 **git 跟踪的文件** 为准，而不是裸 find。仓库里的 `_references/`
#      有 603 个 csproj（已被 .gitignore 排除），用 find 会算出 771 这种废数。
#
# 不在本脚本校验范围内的断言：
#   - 测试条数（447）。它需要先跑 dotnet test，代价太高且每次都变。README 里
#     已改为「以最近一次 dotnet test 为准」，不写死数字，因此无需门禁。
#
# 用法：
#   ./tools/testing/verify-doc-claims.sh          # 校验，失败时退出码 1
#   ./tools/testing/verify-doc-claims.sh --quiet  # 只输出失败项
#
set -euo pipefail

ROOT_DIR="$(cd "$(dirname "$0")/../.." && pwd)"
cd "$ROOT_DIR"

QUIET=0
[[ "${1:-}" == "--quiet" ]] && QUIET=1

README="README.md"
NOTICES="THIRD-PARTY-NOTICES.md"

FAILURES=0
CHECKS=0

log()   { [[ $QUIET -eq 1 ]] || printf '%s\n' "$*"; }
ok()    { log "  ✅ $*"; }
bad()   { printf '  ❌ %s\n' "$*"; FAILURES=$((FAILURES + 1)); }

# ---------------------------------------------------------------------------
# 核心：从 README 抽出某个模式的所有捕获组，逐个与实测值比对。
#   check_claim <标签> <ERE 模式（含一个捕获组）> <实测值>
# 模式匹配不到任何东西时也算失败 —— README 把句子改没了，等于断言消失。
# ---------------------------------------------------------------------------
check_claim() {
  local label="$1" pattern="$2" actual="$3"
  CHECKS=$((CHECKS + 1))

  # grep -o 只输出匹配片段，ERE 的捕获组在 -o 下取不到，所以从整段匹配串里
  # 提取首个整数来比对。本脚本所有模式都把数字放在断言的主位，取首个整数是安全的。
  local matches
  matches="$(grep -oE "$pattern" "$README" 2>/dev/null || true)"

  if [[ -z "$matches" ]]; then
    bad "${label}：在 $README 里找不到断言（模式：${pattern}）。"
    bad "         句子被改写或删除了 —— 请确认是断言不再成立，还是只是换了措辞。"
    return
  fi

  local n=0 mismatched=0
  while IFS= read -r line; do
    [[ -z "$line" ]] && continue
    n=$((n + 1))
    local found
    found="$(printf '%s' "$line" | grep -oE '[0-9]+' | head -1)"
    if [[ "$found" != "$actual" ]]; then
      mismatched=$((mismatched + 1))
      bad "${label}：README 写的是「${line}」（取到 ${found}），实测是 ${actual}。"
    fi
  done <<< "$matches"

  if (( mismatched == 0 )); then
    ok "$label = ${actual}（README 中出现 $n 处，全部一致）"
  else
    bad "         请把 $README 中该断言改为 ${actual}（共 $n 处，$mismatched 处不符）。"
  fi
}

log "核验 $README 的静态数字断言"
log "-----------------------------------------------------------------"

# ---------------------------------------------------------------------------
# 1. 结构计数。口径 = git 跟踪的目录，避免把 _references/ 之类的本地素材算进来。
# ---------------------------------------------------------------------------
MODULES="$(git ls-files 'module/*' | cut -d/ -f2 | sort -u | grep -v '^$' | wc -l | tr -d ' ')"
FRAMEWORK="$(git ls-files 'framework/*' | cut -d/ -f2 | sort -u | grep -v '^$' | wc -l | tr -d ' ')"
TESTS="$(git ls-files 'tests/*' | cut -d/ -f2 | sort -u | grep -v '^$' | wc -l | tr -d ' ')"

log "[结构计数]"
check_claim "业务模块数" '([0-9]+) 个业务模块' "$MODULES"
check_claim "业务模块数（架构图）" '业务模块（([0-9]+) 个）' "$MODULES"
check_claim "框架组件数" '([0-9]+) 个框架层组件' "$FRAMEWORK"
check_claim "框架组件数（架构图）" '框架层（([0-9]+) 个组件）' "$FRAMEWORK"
check_claim "后端测试项目数" '([0-9]+) 个后端测试项目' "$TESTS"
# 「测试」一节里另有一处不带「后端」二字的同义断言，措辞不同但指向同一个数。
check_claim "测试一节的测试项目数" '([0-9]+) 个测试项目' "$TESTS"

# ---------------------------------------------------------------------------
# 2. slnx 收录数 = 磁盘（git 跟踪）数。
#    README 写成「（168 = 168）」，两个数必须各自成立且相等。
# ---------------------------------------------------------------------------
log "[解决方案]"
SLNX_COUNT="$(grep -oE '[A-Za-z0-9_./-]+\.csproj' E.ABP.slnx | sort -u | wc -l | tr -d ' ')"
DISK_COUNT="$(git ls-files '*.csproj' | wc -l | tr -d ' ')"

if [[ "$SLNX_COUNT" != "$DISK_COUNT" ]]; then
  bad "E.ABP.slnx 收录 $SLNX_COUNT 个 csproj，磁盘（git 跟踪）有 $DISK_COUNT 个 —— 不相等。"
  bad "         新增项目后必须同时加进 E.ABP.slnx，否则 CI 与本地构建的项目集不一致。"
  FAILURES=$((FAILURES + 1))
else
  ok "slnx 收录数 = 磁盘 csproj 数 = $SLNX_COUNT"
fi
CHECKS=$((CHECKS + 1))

# README 里「（168 = 168）」两处都要对。
while IFS= read -r pair; do
  [[ -z "$pair" ]] && continue
  CHECKS=$((CHECKS + 1))
  a="${pair%% =*}"; b="${pair##*= }"
  if [[ "$a" == "$SLNX_COUNT" && "$b" == "$DISK_COUNT" ]]; then
    ok "README 的「${pair}」与实测一致"
  else
    bad "README 写「${pair}」，实测 slnx=$SLNX_COUNT / 磁盘=${DISK_COUNT}。"
  fi
done < <(grep -oE '（[0-9]+ = [0-9]+）' "$README" | tr -d '（）')

# ---------------------------------------------------------------------------
# 2b. CI 测试矩阵覆盖率：tests/ 下每个项目都必须在 quality-gate.yml 里有一格。
#     否则新增的测试项目在 PR 门禁里静默缺席 —— 本地能跑，CI 永远不跑它。
# ---------------------------------------------------------------------------
log "[CI 矩阵覆盖]"
QG=".github/workflows/quality-gate.yml"
if [[ -f "$QG" ]]; then
  MISSING_IN_MATRIX=""
  while IFS= read -r proj; do
    [[ -z "$proj" ]] && continue
    grep -qF "$proj" "$QG" || MISSING_IN_MATRIX="${MISSING_IN_MATRIX}${proj} "
  done < <(git ls-files 'tests/*.csproj')

  CHECKS=$((CHECKS + 1))
  if [[ -z "$MISSING_IN_MATRIX" ]]; then
    ok "quality-gate.yml 覆盖全部 $(git ls-files 'tests/*.csproj' | wc -l | tr -d ' ') 个测试项目"
  else
    bad "以下测试项目未出现在 ${QG} 的矩阵里："
    printf '       %s\n' "$MISSING_IN_MATRIX"
    bad "         请补进 matrix.include，否则这些项目的测试在 PR 门禁中永远不会跑。"
  fi
else
  bad "找不到 ${QG}"
fi

# ---------------------------------------------------------------------------
# 3. compose 服务数。用 awk 数 services: 下的二级键，不依赖 docker / PyYAML。
# ---------------------------------------------------------------------------
log "[编排]"
COMPOSE_SERVICES="$(awk '
  /^services:[[:space:]]*$/ { insvc = 1; next }
  /^[^[:space:]#]/          { insvc = 0 }
  insvc && /^  [A-Za-z0-9_-]+:[[:space:]]*$/ { n++ }
  END { print n + 0 }
' compose.yaml)"
check_claim "compose 服务数" '([0-9]+) 个服务' "$COMPOSE_SERVICES"

# ---------------------------------------------------------------------------
# 4. admin 宿主的 [DependsOn] 生效条目数。
#    必须精确定位块边界：块从 "^[" 开头的 [DependsOn( 到顶格的 ")]" 为止。
#    曾经用固定行号截取，范围溢出到类体，把 ConfigureServices 里的 typeof(
#    也数了进去 —— 所以这里改成按结构定位，而不是按行号。
# ---------------------------------------------------------------------------
log "[宿主依赖]"

# gateway 的 Program.cs 行数。曾经 README 把「整个 gateway 模块的 .cs 总行数」
# 写成「Program.cs 的行数」—— 张冠李戴。两个口径都算出来，断言只对前者负责。
GW_PROGRAM="module/gateway/E.ABP.Modules.Gateway.Web/Program.cs"
if [[ -f "$GW_PROGRAM" ]]; then
  GW_PROGRAM_LINES="$(wc -l < "$GW_PROGRAM" | tr -d ' ')"
  check_claim "gateway Program.cs 行数" '`Program\.cs` 仅 ([0-9]+) 行' "$GW_PROGRAM_LINES"
fi

ADMIN_MODULE_FILE="module/admin/E.ABP.Modules.Admin.Web/EABPModulesAdminWebModule.cs"
if [[ -f "$ADMIN_MODULE_FILE" ]]; then
  START="$(grep -n '^\[DependsOn(' "$ADMIN_MODULE_FILE" | head -1 | cut -d: -f1)"
  END="$(awk -v s="$START" 'NR > s && /^\)\]/ { print NR; exit }' "$ADMIN_MODULE_FILE")"
  SEG="$(sed -n "$((START + 1)),$((END - 1))p" "$ADMIN_MODULE_FILE")"
  # 计数口径有两个坑，都真实踩过：
  #   1) ERE 里 ( ) 是分组元字符，字面括号必须转义成 typeof\(。
  #   2) 模式只能写到类名前缀，不能带闭合括号。写成 'typeof\(EABPModules\)'
  #      要求右括号紧跟其后，而实际是 typeof(EABPModulesAdminDomainSharedModule)，
  #      于是一条都匹配不上，分解计数静默归零。
  # 下面的自洽性检查（三者之和 == 总数）正是为了暴露这类静默失败。
  DEP_TOTAL="$(printf '%s\n' "$SEG" | grep -cE 'typeof\(' || true)"
  DEP_COMMENTED="$(printf '%s\n' "$SEG" | grep -cE '^[[:space:]]*//.*typeof\(' || true)"
  DEP_EFFECTIVE=$((DEP_TOTAL - DEP_COMMENTED))
  check_claim "生效模块依赖数" '([0-9]+) 条生效的?模块依赖' "$DEP_EFFECTIVE"

  # 分解明细。三个前缀互不重叠：EABPModules / EABPFramework / Abp。
  DEP_BIZ="$(printf '%s\n' "$SEG"  | grep -v '^[[:space:]]*//' | grep -cE 'typeof\(EABPModules'   || true)"
  DEP_FW="$(printf '%s\n' "$SEG"   | grep -v '^[[:space:]]*//' | grep -cE 'typeof\(EABPFramework' || true)"
  DEP_ABP="$(printf '%s\n' "$SEG"  | grep -v '^[[:space:]]*//' | grep -cE 'typeof\(Abp'           || true)"
  CHECKS=$((CHECKS + 1))
  if (( DEP_BIZ + DEP_FW + DEP_ABP == DEP_EFFECTIVE )); then
    ok "依赖分解自洽：$DEP_BIZ + $DEP_FW + $DEP_ABP = $DEP_EFFECTIVE"
  else
    bad "依赖分解不自洽：$DEP_BIZ + $DEP_FW + $DEP_ABP = $((DEP_BIZ + DEP_FW + DEP_ABP))，但总数是 ${DEP_EFFECTIVE}。"
  fi
else
  bad "找不到 $ADMIN_MODULE_FILE"
fi

# ---------------------------------------------------------------------------
# 5. 前端文件数。
# ---------------------------------------------------------------------------
log "[前端]"
VUE_COUNT="$(git ls-files 'vue3-element-admin-ts/src/*.vue' | wc -l | tr -d ' ')"
TS_COUNT="$(git ls-files 'vue3-element-admin-ts/src/*.ts' | wc -l | tr -d ' ')"
check_claim "前端 .vue 数" '([0-9]+) 个 \.vue' "$VUE_COUNT"
check_claim "前端 .ts 数" '([0-9]+) 个 \.ts' "$TS_COUNT"

# ---------------------------------------------------------------------------
# 6. 模块行数表。README 的「| `name` | 1,234 | ...」逐行核对。
#    这张表最容易漂（改一行代码就变），所以整表机器核对，而不是抽查。
# ---------------------------------------------------------------------------
log "[模块行数表]"

# 只解析「## 模块完成度」这一节。不能全文扫 `| \`xxx\` | 数字 |` ——
# 「各服务端口」一节里也有同形的行（| `admin-web` | 19001 |），
# 全文扫会把端口号当成行数去核对，报出一堆「模块不存在」的假阳性。
# 结束条件必须是「^## 」（恰好二级标题）。写成 ^##[#]? 会被本节内的
# 「### 宿主入口（4）」等三级子标题提前截断，解析出 0 行 —— 那是静默失效。
MODULE_TABLE="$(awk '
  /^## 模块完成度/ { inside = 1; next }
  inside && /^## / { inside = 0 }
  inside { print }
' "$README")"

TABLE_FAILS=0
TABLE_OK=0
while IFS='|' read -r _ name lines _rest; do
  # 只处理形如 | `xxx` | 1,234 | ... 的数据行
  name="$(printf '%s' "$name" | tr -d ' `')"
  lines="$(printf '%s' "$lines" | tr -d ' ,')"
  [[ "$name" =~ ^[a-z0-9-]+$ ]] || continue
  [[ "$lines" =~ ^[0-9]+$ ]] || continue

  dir="module/$name"
  if [[ ! -d "$dir" ]]; then
    bad "行数表里的模块「${name}」在 module/ 下不存在。"
    TABLE_FAILS=$((TABLE_FAILS + 1))
    continue
  fi

  actual="$(git ls-files "$dir/*.cs" | xargs -r cat 2>/dev/null | wc -l | tr -d ' ')"
  if [[ "$actual" == "$lines" ]]; then
    TABLE_OK=$((TABLE_OK + 1))
  else
    printf '  ❌ 模块「%s」行数：README 写 %s，实测 %s。\n' "$name" "$lines" "$actual"
    TABLE_FAILS=$((TABLE_FAILS + 1))
  fi
done < <(printf '%s\n' "$MODULE_TABLE" | grep -E '^\| `')

CHECKS=$((CHECKS + 1))
if (( TABLE_FAILS == 0 && TABLE_OK > 0 )); then
  ok "模块行数表全部一致（$TABLE_OK 行）"
elif (( TABLE_OK == 0 )); then
  bad "没能从「## 模块完成度」一节解析出任何行数行 —— 表格结构可能变了，此项等于没校验。"
else
  bad "模块行数表有 $TABLE_FAILS 行与实测不符。"
fi

# 表里出现的模块必须都在 module/ 下，反向也查一遍有没有漏报的模块。
MISSING_IN_TABLE="$(for d in module/*/; do
  m="$(basename "$d")"
  grep -qE "^\| \`$m\` \|" "$README" || echo "$m"
done)"
CHECKS=$((CHECKS + 1))
if [[ -z "$MISSING_IN_TABLE" ]]; then
  ok "完成度表覆盖了 module/ 下全部 $(ls -d module/*/ | wc -l | tr -d ' ') 个模块"
else
  bad "以下模块没有出现在完成度表里：$(echo "$MISSING_IN_TABLE" | tr '\n' ' ')"
fi

# ---------------------------------------------------------------------------
# 6b. UnifyResult 上游版权头统计。第 8 节与 8b 节都要用，所以在这里无条件算好，
#     不要塞进某个条件块里 —— 否则另一个引用点会在 set -u 下炸掉。
# ---------------------------------------------------------------------------
UNIFY_DIR="framework/E.ABP.Framework.AspNetCore/UnifyResult"
UNIFY_TOTAL=0
UNIFY_MARKED=0
if [[ -d "$UNIFY_DIR" ]]; then
  UNIFY_TOTAL="$(find "$UNIFY_DIR" -type f | wc -l | tr -d ' ')"
  UNIFY_MARKED="$(grep -rl '百小僧\|百签科技' "$UNIFY_DIR" 2>/dev/null | wc -l | tr -d ' ')"
fi

# ---------------------------------------------------------------------------
# 7. 测试条数断言：README 若写了「Rbac.Web.Test（N 条）」，N 必须与实测一致。
#    全量测试条数不校验（见文件头说明），但单项目的条数是稳定的小数字。
# ---------------------------------------------------------------------------
log "[测试项目条数]"
RBAC_TEST_DIR="tests/E.ABP.Framework.Rbac.Web.Test"
if [[ -d "$RBAC_TEST_DIR" ]]; then
  RBAC_TESTS="$(grep -rhoE '^\s*\[(Fact|Theory)\]' "$RBAC_TEST_DIR" --include='*.cs' | wc -l | tr -d ' ')"
  while IFS= read -r claim; do
    [[ -z "$claim" ]] && continue
    CHECKS=$((CHECKS + 1))
    n="$(printf '%s' "$claim" | grep -oE '[0-9]+')"
    # Fact 计 1，Theory 计多个 —— 所以只在两者相等时判定，否则提示人工确认。
    if [[ "$n" == "$RBAC_TESTS" ]]; then
      ok "Rbac.Web.Test 条数断言 $claim 与 [Fact]/[Theory] 计数一致"
    else
      printf '  ⚠️  Rbac.Web.Test 断言为 %s，静态计数 [Fact]+[Theory] = %s（Theory 会展开成多条，此项需人工确认）。\n' "$claim" "$RBAC_TESTS"
    fi
  done < <(grep -oE 'Rbac\.Web\.Test`（[0-9]+ 条）' "$README" | grep -oE '[0-9]+ 条' || true)
fi

# ---------------------------------------------------------------------------
# 8. 第三方声明文件：THIRD-PARTY-NOTICES.md 的依赖清单必须与 csproj 实际引用
#    **双向一致**。只做「列出的包是否真实存在」是不够的 —— 新增了一个
#    PackageReference 却没加进声明表，才是真正会出事的漏报方向。
#
#    这里比对的是包 ID 集合，不比许可证字符串：后者依赖本地 NuGet 缓存里
#    有没有对应版本的 .nuspec，换机器就会飘，不适合做门禁。
# ---------------------------------------------------------------------------
if [[ -f "$NOTICES" ]]; then
  log "[第三方声明]"

  # ⚠️ 必须先剥掉 XML 注释再抽取。被注释掉的 <PackageReference> 不是依赖 ——
  # SqlSugarCoreNoDrive 当初只存在于 E.ABP.Framework.SqlSugarCore.Abstractions.csproj
  # 的一行注释里，却因为逐行 grep 无法识别跨行注释而被算成了真实依赖，
  # 让「依赖总数 73」这种断言连同错误一起通过。
  # perl -0777 以 slurp 模式读整个文件，正则才能跨行匹配 <!-- ... -->。
  git ls-files '*.csproj' '*.props' -z | xargs -0 -r perl -0777 -ne 's/<!--.*?-->//gs; print' 2>/dev/null \
    | grep -hoE '<PackageReference +Include="[^"]+"' \
    | sed -E 's/.*Include="//; s/"$//' | tr 'A-Z' 'a-z' | sort -u > /tmp/eabp-actual-pkgs.txt

  awk '/DEPENDENCY_TABLE_START/{f=1;next} /DEPENDENCY_TABLE_END/{f=0} f' "$NOTICES" \
    | grep -oE '^\| `[^`]+`' | tr -d '|` ' | tr 'A-Z' 'a-z' | sort -u > /tmp/eabp-noticed-pkgs.txt

  NOT_DECLARED="$(comm -23 /tmp/eabp-actual-pkgs.txt /tmp/eabp-noticed-pkgs.txt || true)"
  NOT_REFERENCED="$(comm -13 /tmp/eabp-actual-pkgs.txt /tmp/eabp-noticed-pkgs.txt || true)"

  CHECKS=$((CHECKS + 1))
  if [[ -z "$NOT_DECLARED" ]]; then
    ok "所有 PackageReference 都已列入 ${NOTICES}（$(wc -l < /tmp/eabp-actual-pkgs.txt | tr -d ' ') 个包）"
  else
    bad "以下包被 .csproj 引用，但未出现在 $NOTICES 的依赖清单里："
    printf '       %s\n' "$(echo "$NOT_DECLARED" | tr '\n' ' ')"
    bad "         请在该文件的 DEPENDENCY_TABLE 标记之间补上对应行。"
  fi

  CHECKS=$((CHECKS + 1))
  if [[ -z "$NOT_REFERENCED" ]]; then
    ok "依赖清单里没有已失效的包条目"
  else
    bad "$NOTICES 列了以下包，但已没有任何 .csproj 引用它们："
    printf '       %s\n' "$(echo "$NOT_REFERENCED" | tr '\n' ' ')"
  fi
  # 正文里的两处数字断言，同样会漂。
  ABP_ACTUAL="$(wc -l < /tmp/eabp-actual-pkgs.txt | tr -d ' ')"
  ABP_ABP_ONLY="$(grep -c '^volo\.abp' /tmp/eabp-actual-pkgs.txt || true)"
  CHECKS=$((CHECKS + 1))
  # 正文写作「下列 **24 个** `Volo.Abp.*`」—— 注意数字后面还有量词「个」，
  # 模式若写成 [0-9]+\*\* 会匹配不上，断言就静默失效了。
  CLAIM="$(grep -oE '下列 \*\*[0-9]+ 个\*\* `Volo\.Abp\.\*`' "$NOTICES" | grep -oE '[0-9]+' | head -1 || true)"
  if [[ -z "$CLAIM" ]]; then
    bad "$NOTICES 里找不到「N 个 Volo.Abp.* 包」这条断言。"
  elif [[ "$CLAIM" == "$ABP_ABP_ONLY" ]]; then
    ok "Volo.Abp.* 包数断言 = ${CLAIM}（实测 ${ABP_ABP_ONLY}）"
  else
    bad "$NOTICES 写「${CLAIM} 个 Volo.Abp.* 包」，实测是 ${ABP_ABP_ONLY}（依赖总数 ${ABP_ACTUAL}）。"
  fi

  if [[ -d "$UNIFY_DIR" ]]; then
    CHECKS=$((CHECKS + 1))
    UCLAIM="$(grep -oE '其中 \*\*[0-9]+ 个\*\*' "$NOTICES" | grep -oE '[0-9]+' | head -1 || true)"
    TCLAIM="$(grep -oE '目录下共 [0-9]+ 个文件' "$NOTICES" | grep -oE '[0-9]+' | head -1 || true)"
    if [[ -z "$UCLAIM" || -z "$TCLAIM" ]]; then
      bad "$NOTICES 里找不到 UnifyResult 的文件数断言。"
    elif [[ "$UCLAIM" == "$UNIFY_MARKED" && "$TCLAIM" == "$UNIFY_TOTAL" ]]; then
      ok "UnifyResult 文件数断言 = ${TCLAIM} 个中 ${UCLAIM} 个带上游版权头（实测相符）"
    else
      bad "$NOTICES 写「共 ${TCLAIM} 个其中 ${UCLAIM} 个」，实测「共 ${UNIFY_TOTAL} 个其中 ${UNIFY_MARKED} 个」。"
    fi
  fi
else
  log "[第三方声明] 跳过：未找到 $NOTICES"
fi

# ---------------------------------------------------------------------------
# 8b. README「许可」一节里的数字断言。
#     这一节的数字同样会漂，而且它是最容易被当成「法律承诺」看的一段，
#     写错的代价比架构数字更高。
# ---------------------------------------------------------------------------
log "[许可一节]"

# 「全部 N 个 Volo.Abp.* 包」
ABP_N="$(grep -c '^volo\.abp' /tmp/eabp-actual-pkgs.txt 2>/dev/null || true)"
check_claim "Volo.Abp 包数" '全部 ([0-9]+) 个 `Volo\.Abp\.\*` 包' "$ABP_N"

# 「N 个直接依赖」—— 与声明表行数一致
if [[ -f "$NOTICES" ]]; then
  PKG_N="$(wc -l < /tmp/eabp-actual-pkgs.txt | tr -d ' ')"
  check_claim "直接依赖总数" '（([0-9]+) 个直接依赖' "$PKG_N"

  # 「有 N 个包的 .nuspec 未声明许可证」
  #
  # 这一项原先是**同义反复**的：它数声明表自己的「(未声明)」行数，再跟 README
  # 比。两边一起错也照样通过 —— 事实上它就放过了 4 处错误的许可证判定，因为
  # 表里写「(未声明)」而 README 也写「8 个」，彼此自洽。
  #
  # 现在改成委托给生成器做真正的核验：生成器读 .nuspec 实证，缓存缺失时
  # 明确报错退出。缓存不在本机时**打印跳过原因**，而不是默默算通过。
  UNDECLARED_N="$(awk '/DEPENDENCY_TABLE_START/{f=1;next} /DEPENDENCY_TABLE_END/{f=0} f' "$NOTICES" \
    | grep -c '(未声明)' || true)"
  check_claim "未声明许可证的包数（表内自洽）" '有 ([0-9]+) 个包的 `\.nuspec` 未声明许可证' "$UNDECLARED_N"

  GENERATOR="tools/testing/generate-notices-table.py"
  NUGET_CACHE="${NUGET_PACKAGES:-$HOME/.nuget/packages}"
  GEN_OUT="$(mktemp)"
  # 生成器的退出码有三态，必须分开处理：
  #   0 已核验且一致 / 1 已核验且失配 / 2 无法核验（缓存不存在或包不全）
  # 把 2 当成 1 会让 doc-claims 这个 job 因为「runner 上没还原包」而变红 ——
  # 那跟声明表准不准毫无关系。把 2 当成 0 则是默默放行，正是这项检查要防的。
  if [[ -x "$GENERATOR" ]]; then
    # 必须写成 `|| GEN_RC=$?`。本脚本开头有 `set -euo pipefail`，若直接
    # `"$GENERATOR" --check` 后另起一行取 `$?`，生成器一旦非零退出，
    # set -e 会在取到它之前就中止整个脚本 —— 于是「无法核验」变成了
    # 中途崩溃，汇总与退出码都不再产生。
    GEN_RC=0
    NUGET_PACKAGES="$NUGET_CACHE" "$GENERATOR" --check >"$GEN_OUT" 2>&1 || GEN_RC=$?
    CHECKS=$((CHECKS + 1))
    case "$GEN_RC" in
      0) ok "依赖清单与 .csproj / NuGet 缓存一致（生成器 --check 通过）" ;;
      1) bad "依赖清单已与 .csproj / NuGet 缓存失配。请运行：$GENERATOR"
         sed 's/^/       /' "$GEN_OUT" ;;
      2) log "⚠️  跳过「依赖清单 vs nuspec 实证」核验：$(tr '\n' ' ' < "$GEN_OUT")"
         log "    上面的「表内自洽」检查只能证明表与 README 互相一致，"
         log "    不能证明表与上游 nuspec 一致 —— 这两件事不等价。"
         log "    要让这项真正生效，请在缓存齐全的环境里跑一次生成器。" ;;
      *) bad "生成器返回了未约定的退出码 $GEN_RC：$(tr '\n' ' ' < "$GEN_OUT")" ;;
    esac
  else
    CHECKS=$((CHECKS + 1))
    log "⚠️  跳过「依赖清单 vs nuspec 实证」核验：未找到生成器 $GENERATOR。"
  fi
  rm -f "$GEN_OUT"
fi

# 「10 个文件中有 8 个」
if [[ -d "$UNIFY_DIR" ]]; then
  check_claim "UnifyResult 总文件数" '下 ([0-9]+) 个文件中有' "$UNIFY_TOTAL"
  check_claim "UnifyResult 带版权头数" '中有 \*\*([0-9]+) 个\*\*' "$UNIFY_MARKED"
fi

# ---------------------------------------------------------------------------
# 9. 泄露门禁：公开仓库里不应出现这些字符串。
#    这一条不是数字断言，但同样属于「文档不实/不该公开」，放在同一个脚本里。
# ---------------------------------------------------------------------------
log "[公开安全性]"

# 这里原本还有一条「归属 / 私有源残留」检查，已决定移除。
# 原因：它的模式列表里写着那两个串本身，仓库一旦公开，等于把本项目的重命名
# 历史与曾有的私有源文档一并公开 —— 门禁自己成了泄露源。
# 移除后这个方向不再有门禁。若将来要补，请用不在仓库里留完整字面量的方式实现
# （例如运行时拼接），否则同样的矛盾会再来一次。

# 真实邮箱不得出现在公开文档里。
CHECKS=$((CHECKS + 1))
EMAIL_HITS="$(git ls-files 'docs/*' 'README.md' 'SECURITY.md' 'CONTRIBUTING.md' 2>/dev/null \
  | xargs -r grep -ohE '[A-Za-z0-9._%+-]+@[A-Za-z0-9.-]+\.[A-Za-z]{2,}' 2>/dev/null \
  | grep -vE 'example\.(com|org)|noreply|your[-.]|@users\.noreply' | sort -u || true)"
if [[ -z "$EMAIL_HITS" ]]; then
  ok "公开文档中未发现真实邮箱"
else
  bad "公开文档中出现疑似真实邮箱：$(echo "$EMAIL_HITS" | tr '\n' ' ')"
fi

# ---------------------------------------------------------------------------
log "-----------------------------------------------------------------"
if (( FAILURES == 0 )); then
  log "全部 $CHECKS 项断言核验通过。"
  exit 0
else
  printf '\n%s 项断言失败（共核验 %d 项）。\n' "$FAILURES" "$CHECKS"
  printf '修法：按上面每条提示改 README，改完重跑本脚本。\n'
  exit 1
fi