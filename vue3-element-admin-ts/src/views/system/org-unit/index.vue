<template>
  <div class="app-container">
    <div class="search-bar">
      <el-form ref="queryFormRef" :model="queryParams" :inline="true">
        <el-form-item>
          <el-button class="filter-item" type="primary" icon="search" @click="handleQuery">
            搜索
          </el-button>
          <el-button icon="refresh" @click="handleResetQuery">重置</el-button>
        </el-form-item>
      </el-form>
    </div>

    <el-card shadow="never">
      <template #header>
        <div class="flex items-center justify-between gap-3">
          <span>组织单元</span>
          <el-tag type="info">基于现有部门树的第一批组织语义封装</el-tag>
        </div>
      </template>

      <div class="mb-10px">
        <el-button type="success" icon="plus" @click="handleOpenDialog()">新增</el-button>
        <el-button
          type="danger"
          :disabled="selectIds.length === 0"
          icon="delete"
          @click="handleDelete()"
        >
          删除
        </el-button>
      </div>

      <el-table
        v-loading="loading"
        :data="orgUnitList"
        row-key="id"
        default-expand-all
        :tree-props="{ children: 'children', hasChildren: 'hasChildren' }"
        @selection-change="handleSelectionChange"
      >
        <el-table-column type="selection" width="55" align="center" />
        <el-table-column prop="organizationUnitName" label="组织单元名称" min-width="220" />
        <el-table-column prop="organizationUnitCode" label="组织单元编码" width="220" />
        <el-table-column prop="state" label="状态" width="100">
          <template #default="scope">
            <el-tag v-if="scope.row.state" type="success">正常</el-tag>
            <el-tag v-else type="info">禁用</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="orderNum" label="排序" width="100" />
        <el-table-column label="操作" fixed="right" align="left" width="220">
          <template #default="scope">
            <el-button
              type="primary"
              link
              size="small"
              icon="user"
              @click.stop="handleOpenMembers(scope.row)"
            >
              成员
            </el-button>
            <el-button
              type="primary"
              link
              size="small"
              icon="avatar"
              @click.stop="handleOpenRoles(scope.row)"
            >
              角色
            </el-button>
            <el-button
              type="primary"
              link
              size="small"
              icon="plus"
              @click.stop="handleOpenDialog(scope.row.id)"
            >
              新增子单元
            </el-button>
            <el-button
              type="primary"
              link
              size="small"
              icon="edit"
              @click.stop="handleOpenDialog(scope.row.parentId, scope.row.id)"
            >
              编辑
            </el-button>
            <el-button
              type="danger"
              link
              size="small"
              icon="delete"
              @click.stop="handleDelete(scope.row.id)"
            >
              删除
            </el-button>
          </template>
        </el-table-column>
      </el-table>
    </el-card>

    <el-dialog
      v-model="dialog.visible"
      :title="dialog.title"
      width="600px"
      @closed="handleCloseDialog"
    >
      <el-form ref="orgUnitFormRef" :model="formData" :rules="rules" label-width="100px">
        <el-form-item label="上级单元" prop="parentId">
          <el-tree-select
            v-model="formData.parentId"
            placeholder="选择上级组织单元"
            :data="orgUnitOptions"
            filterable
            check-strictly
            :render-after-expand="false"
          />
        </el-form-item>
        <el-form-item label="单元名称" prop="organizationUnitName">
          <el-input v-model="formData.organizationUnitName" placeholder="请输入组织单元名称" />
        </el-form-item>
        <el-form-item label="单元编码" prop="organizationUnitCode">
          <el-input v-model="formData.organizationUnitCode" placeholder="请输入组织单元编码" />
        </el-form-item>
        <el-form-item label="显示排序" prop="orderNum">
          <el-input-number
            v-model="formData.orderNum"
            controls-position="right"
            style="width: 100px"
            :min="0"
          />
        </el-form-item>
        <el-form-item label="单元状态">
          <el-radio-group v-model="formData.state">
            <el-radio :value="true">正常</el-radio>
            <el-radio :value="false">禁用</el-radio>
          </el-radio-group>
        </el-form-item>
      </el-form>

      <template #footer>
        <div class="dialog-footer">
          <el-button type="primary" @click="handleSubmit">确 定</el-button>
          <el-button @click="handleCloseDialog">取 消</el-button>
        </div>
      </template>
    </el-dialog>

    <el-drawer
      v-model="memberDrawer.visible"
      size="720px"
      :title="memberDrawer.title"
      @closed="handleCloseMembers"
    >
      <div class="mb-4 flex items-start gap-3">
        <el-select
          v-model="assignUserIds"
          class="w-full"
          multiple
          filterable
          remote
          reserve-keyword
          placeholder="搜索并选择待加入成员"
          :remote-method="loadCandidateUsers"
          :loading="candidateLoading"
        >
          <el-option
            v-for="item in candidateUsers"
            :key="item.value"
            :label="item.label"
            :value="item.value"
          />
        </el-select>
        <el-button type="primary" :loading="memberLoading" @click="handleAssignMembers">加入成员</el-button>
      </div>

      <div class="mb-3 flex items-center gap-3">
        <el-input
          v-model="memberQuery.keyword"
          placeholder="搜索当前成员"
          clearable
          @keyup.enter="loadMembers"
        />
        <el-button icon="search" @click="loadMembers">搜索</el-button>
        <el-button
          type="danger"
          :disabled="selectedMemberIds.length === 0"
          :loading="memberLoading"
          @click="handleRemoveMembers()"
        >
          移出成员
        </el-button>
      </div>

      <el-table
        v-loading="memberLoading"
        :data="memberList"
        @selection-change="handleMemberSelectionChange"
      >
        <el-table-column type="selection" width="55" align="center" />
        <el-table-column prop="userName" label="用户名" min-width="160" />
        <el-table-column prop="nick" label="昵称" min-width="140" />
        <el-table-column prop="phone" label="手机号" min-width="140" />
        <el-table-column prop="organizationUnitName" label="当前单元" min-width="160" />
        <el-table-column prop="state" label="状态" width="100">
          <template #default="scope">
            <el-tag v-if="scope.row.state" type="success">正常</el-tag>
            <el-tag v-else type="info">禁用</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="120" fixed="right">
          <template #default="scope">
            <el-button type="danger" link size="small" @click="handleRemoveMembers(scope.row.id)">
              移出
            </el-button>
          </template>
        </el-table-column>
      </el-table>
    </el-drawer>

    <el-drawer
      v-model="roleDrawer.visible"
      size="720px"
      :title="roleDrawer.title"
      @closed="handleCloseRoles"
    >
      <div class="mb-4 flex items-start gap-3">
        <el-select
          v-model="assignRoleIds"
          class="w-full"
          multiple
          filterable
          remote
          reserve-keyword
          placeholder="搜索并选择待关联角色"
          :remote-method="loadCandidateRoles"
          :loading="roleCandidateLoading"
        >
          <el-option
            v-for="item in candidateRoles"
            :key="item.value"
            :label="item.label"
            :value="item.value"
          />
        </el-select>
        <el-button type="primary" :loading="roleLoading" @click="handleAssignRoles">关联角色</el-button>
      </div>

      <div class="mb-3 flex items-center gap-3">
        <el-input
          v-model="roleQuery.keyword"
          placeholder="搜索当前角色"
          clearable
          @keyup.enter="loadRoles"
        />
        <el-button icon="search" @click="loadRoles">搜索</el-button>
        <el-button
          type="danger"
          :disabled="selectedRoleIds.length === 0"
          :loading="roleLoading"
          @click="handleRemoveRoles()"
        >
          移出角色
        </el-button>
      </div>

      <el-table
        v-loading="roleLoading"
        :data="roleList"
        @selection-change="handleRoleSelectionChange"
      >
        <el-table-column type="selection" width="55" align="center" />
        <el-table-column prop="roleName" label="角色名称" min-width="160" />
        <el-table-column prop="roleCode" label="角色编码" min-width="160" />
        <el-table-column prop="dataScope" label="数据权限" width="140">
          <template #default="scope">
            <el-tag type="warning">{{ renderRoleDataScope(scope.row.dataScope) }}</el-tag>
          </template>
        </el-table-column>
        <el-table-column prop="state" label="状态" width="100">
          <template #default="scope">
            <el-tag v-if="scope.row.state" type="success">正常</el-tag>
            <el-tag v-else type="info">禁用</el-tag>
          </template>
        </el-table-column>
        <el-table-column label="操作" width="120" fixed="right">
          <template #default="scope">
            <el-button type="danger" link size="small" @click="handleRemoveRoles(scope.row.id)">
              移出
            </el-button>
          </template>
        </el-table-column>
      </el-table>
    </el-drawer>
  </div>
</template>

<script setup lang="ts">
import OrgUnitAPI, {
  type OrganizationUnitForm,
  type OrganizationUnitMemberQuery,
  type OrganizationUnitMemberVO,
  type OrganizationUnitQuery,
  type OrganizationUnitRoleQuery,
  type OrganizationUnitRoleVO,
  type OrganizationUnitVO,
} from "@/api/system/org-unit.api";
import RoleAPI from "@/api/system/role.api";
import UserAPI from "@/api/system/user.api";

defineOptions({
  name: "OrgUnit",
  inheritAttrs: false,
});

const queryFormRef = ref();
const orgUnitFormRef = ref();

const loading = ref(false);
const selectIds = ref<string[]>([]);
const queryParams = reactive<OrganizationUnitQuery>({});
const memberLoading = ref(false);
const candidateLoading = ref(false);
const selectedMemberIds = ref<string[]>([]);
const assignUserIds = ref<string[]>([]);
const roleLoading = ref(false);
const roleCandidateLoading = ref(false);
const selectedRoleIds = ref<string[]>([]);
const assignRoleIds = ref<string[]>([]);

const dialog = reactive({
  title: "",
  visible: false,
});

const memberDrawer = reactive({
  visible: false,
  orgUnitId: "",
  orgUnitName: "",
  title: "",
});

const roleDrawer = reactive({
  visible: false,
  orgUnitId: "",
  orgUnitName: "",
  title: "",
});

const orgUnitList = ref<OrganizationUnitVO[]>();
const orgUnitOptions = ref<OptionType[]>();
const memberList = ref<OrganizationUnitMemberVO[]>([]);
const candidateUsers = ref<OptionType[]>([]);
const roleList = ref<OrganizationUnitRoleVO[]>([]);
const candidateRoles = ref<OptionType[]>([]);
const memberQuery = reactive<OrganizationUnitMemberQuery>({
  skipCount: 0,
  maxResultCount: 50,
  keyword: "",
});
const roleQuery = reactive<OrganizationUnitRoleQuery>({
  skipCount: 0,
  maxResultCount: 50,
  keyword: "",
});
const formData = reactive<OrganizationUnitForm>({
  state: true,
  parentId: "0",
  orderNum: 1,
  organizationUnitName: "",
  organizationUnitCode: "",
});

const rules = reactive({
  parentId: [{ required: true, message: "上级组织单元不能为空", trigger: "change" }],
  organizationUnitName: [{ required: true, message: "组织单元名称不能为空", trigger: "blur" }],
  organizationUnitCode: [{ required: true, message: "组织单元编码不能为空", trigger: "blur" }],
  orderNum: [{ required: true, message: "显示排序不能为空", trigger: "blur" }],
});

function resetFormData() {
  formData.id = undefined;
  formData.parentId = "0";
  formData.state = true;
  formData.orderNum = 1;
  formData.organizationUnitName = "";
  formData.organizationUnitCode = "";
  formData.leader = "";
  formData.remark = "";
}

function handleQuery() {
  loading.value = true;
  OrgUnitAPI.getList(queryParams).then((data) => {
    orgUnitList.value = data;
    loading.value = false;
  });
}

function handleResetQuery() {
  queryFormRef.value?.resetFields();
  handleQuery();
}

function handleSelectionChange(selection: OrganizationUnitVO[]) {
  selectIds.value = selection.map((item) => item.id).filter(Boolean) as string[];
}

function handleMemberSelectionChange(selection: OrganizationUnitMemberVO[]) {
  selectedMemberIds.value = selection.map((item) => item.id);
}

function handleRoleSelectionChange(selection: OrganizationUnitRoleVO[]) {
  selectedRoleIds.value = selection.map((item) => item.id);
}

async function handleOpenDialog(parentId?: string, orgUnitId?: string) {
  resetFormData();

  const data = await OrgUnitAPI.getOptions();
  orgUnitOptions.value = [
    {
      value: "00000000-0000-0000-0000-000000000000",
      label: "顶级组织单元",
      children: data,
    },
  ];

  if (orgUnitId) {
    dialog.title = "修改组织单元";
    Object.assign(formData, await OrgUnitAPI.getFormData(orgUnitId));
  } else {
    dialog.title = "新增组织单元";
    formData.parentId = parentId || "0";
  }

  dialog.visible = true;
}

function handleSubmit() {
  orgUnitFormRef.value.validate((valid: boolean) => {
    if (!valid) {
      return;
    }

    loading.value = true;
    const orgUnitId = formData.id;
    const request = orgUnitId
      ? OrgUnitAPI.update(orgUnitId, formData).then(() => ElMessage.success("修改成功"))
      : OrgUnitAPI.create(formData).then(() => ElMessage.success("新增成功"));

    request
      .then(() => {
        handleCloseDialog();
        handleQuery();
      })
      .finally(() => (loading.value = false));
  });
}

function handleDelete(orgUnitId?: string) {
  const orgUnitIds = orgUnitId ? [orgUnitId] : selectIds.value;
  if (orgUnitIds.length === 0) {
    ElMessage.warning("请勾选删除项");
    return;
  }

  ElMessageBox.confirm("确认删除已选中的组织单元?", "警告", {
    confirmButtonText: "确定",
    cancelButtonText: "取消",
    type: "warning",
  }).then(
    () => {
      loading.value = true;
      OrgUnitAPI.deleteByIds(orgUnitIds.join(","))
        .then(() => {
          ElMessage.success("删除成功");
          handleResetQuery();
        })
        .finally(() => (loading.value = false));
    },
    () => {
      ElMessage.info("已取消删除");
    },
  );
}

async function loadMembers() {
  if (!memberDrawer.orgUnitId) {
    return;
  }

  memberLoading.value = true;
  try {
    const pageResult = await OrgUnitAPI.getMembers(memberDrawer.orgUnitId, memberQuery);
    memberList.value = pageResult.items;
  } finally {
    memberLoading.value = false;
  }
}

async function loadCandidateUsers(keyword = "") {
  candidateLoading.value = true;
  try {
    const data = await UserAPI.getPage({
      skipCount: 0,
      maxResultCount: 100,
      keywords: keyword || undefined,
    });
    candidateUsers.value = data.items
      .filter((item) => item.id)
      .map((item) => ({
        label: `${item.userName || item.username || item.name} / ${item.nick || "-"}`,
        value: item.id,
      }));
  } finally {
    candidateLoading.value = false;
  }
}

async function handleOpenMembers(row: OrganizationUnitVO) {
  memberDrawer.orgUnitId = row.id!;
  memberDrawer.orgUnitName = row.organizationUnitName || "";
  memberDrawer.title = `${row.organizationUnitName} · 成员管理`;
  memberDrawer.visible = true;
  selectedMemberIds.value = [];
  assignUserIds.value = [];
  memberQuery.keyword = "";
  await Promise.all([loadMembers(), loadCandidateUsers()]);
}

async function loadRoles() {
  if (!roleDrawer.orgUnitId) {
    return;
  }

  roleLoading.value = true;
  try {
    const pageResult = await OrgUnitAPI.getRoles(roleDrawer.orgUnitId, roleQuery);
    roleList.value = pageResult.items;
  } finally {
    roleLoading.value = false;
  }
}

async function loadCandidateRoles(keyword = "") {
  roleCandidateLoading.value = true;
  try {
    const data = await RoleAPI.getPage({
      skipCount: 0,
      maxResultCount: 100,
      keywords: keyword || undefined,
    });
    candidateRoles.value = data.items
      .filter((item) => item.id)
      .map((item) => ({
        label: `${item.roleName || item.roleCode} / ${item.roleCode || "-"}`,
        value: item.id,
      }));
  } finally {
    roleCandidateLoading.value = false;
  }
}

async function handleOpenRoles(row: OrganizationUnitVO) {
  roleDrawer.orgUnitId = row.id!;
  roleDrawer.orgUnitName = row.organizationUnitName || "";
  roleDrawer.title = `${row.organizationUnitName} · 角色管理`;
  roleDrawer.visible = true;
  selectedRoleIds.value = [];
  assignRoleIds.value = [];
  roleQuery.keyword = "";
  await Promise.all([loadRoles(), loadCandidateRoles()]);
}

async function handleAssignMembers() {
  if (!memberDrawer.orgUnitId || assignUserIds.value.length === 0) {
    ElMessage.warning("请选择待加入成员");
    return;
  }

  memberLoading.value = true;
  try {
    await OrgUnitAPI.assignMembers(memberDrawer.orgUnitId, assignUserIds.value);
    ElMessage.success("成员归属已更新");
    assignUserIds.value = [];
    await loadMembers();
  } finally {
    memberLoading.value = false;
  }
}

async function handleRemoveMembers(memberId?: string) {
  const userIds = memberId ? [memberId] : selectedMemberIds.value;
  if (!memberDrawer.orgUnitId || userIds.length === 0) {
    ElMessage.warning("请选择待移出成员");
    return;
  }

  memberLoading.value = true;
  try {
    await OrgUnitAPI.removeMembers(memberDrawer.orgUnitId, userIds);
    ElMessage.success("成员已移出");
    selectedMemberIds.value = [];
    await loadMembers();
  } finally {
    memberLoading.value = false;
  }
}

async function handleAssignRoles() {
  if (!roleDrawer.orgUnitId || assignRoleIds.value.length === 0) {
    ElMessage.warning("请选择待关联角色");
    return;
  }

  roleLoading.value = true;
  try {
    await OrgUnitAPI.assignRoles(roleDrawer.orgUnitId, assignRoleIds.value);
    ElMessage.success("角色关联已更新");
    assignRoleIds.value = [];
    await loadRoles();
  } finally {
    roleLoading.value = false;
  }
}

async function handleRemoveRoles(roleId?: string) {
  const roleIds = roleId ? [roleId] : selectedRoleIds.value;
  if (!roleDrawer.orgUnitId || roleIds.length === 0) {
    ElMessage.warning("请选择待移出角色");
    return;
  }

  roleLoading.value = true;
  try {
    await OrgUnitAPI.removeRoles(roleDrawer.orgUnitId, roleIds);
    ElMessage.success("角色已移出");
    selectedRoleIds.value = [];
    await loadRoles();
  } finally {
    roleLoading.value = false;
  }
}

function resetForm() {
  orgUnitFormRef.value?.resetFields();
  orgUnitFormRef.value?.clearValidate();
  resetFormData();
}

function handleCloseDialog() {
  dialog.visible = false;
  resetForm();
}

function handleCloseMembers() {
  memberDrawer.visible = false;
  memberDrawer.orgUnitId = "";
  memberDrawer.orgUnitName = "";
  memberDrawer.title = "";
  memberList.value = [];
  candidateUsers.value = [];
  selectedMemberIds.value = [];
  assignUserIds.value = [];
  memberQuery.keyword = "";
}

function handleCloseRoles() {
  roleDrawer.visible = false;
  roleDrawer.orgUnitId = "";
  roleDrawer.orgUnitName = "";
  roleDrawer.title = "";
  roleList.value = [];
  candidateRoles.value = [];
  selectedRoleIds.value = [];
  assignRoleIds.value = [];
  roleQuery.keyword = "";
}

function renderRoleDataScope(dataScope: number) {
  return {
    0: "全部数据",
    1: "自定义数据",
    2: "本部门数据",
    3: "部门及子部门",
    4: "仅本人",
  }[dataScope] ?? "未知";
}

onMounted(() => {
  handleQuery();
});
</script>
