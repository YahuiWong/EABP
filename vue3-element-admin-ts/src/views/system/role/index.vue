<template>
  <div class="app-container">
    <div class="search-bar">
      <el-form ref="queryFormRef" :model="queryParams" :inline="true">
        <el-form-item prop="keywords" label="关键字">
          <el-input
            v-model="queryParams.keywords"
            placeholder="角色名称"
            clearable
            @keyup.enter="handleQuery"
          />
        </el-form-item>

        <el-form-item>
          <el-button type="primary" icon="search" @click="handleQuery">搜索</el-button>
          <el-button icon="refresh" @click="handleResetQuery">重置</el-button>
        </el-form-item>
      </el-form>
    </div>

    <el-card shadow="never">
      <div class="mb-10px">
        <el-button type="success" icon="plus" @click="handleOpenDialog()">新增</el-button>
        <el-button type="danger" :disabled="ids.length === 0" icon="delete" @click="handleDelete()">
          删除
        </el-button>
      </div>

      <el-table
        ref="dataTableRef"
        v-loading="loading"
        :data="roleList"
        highlight-current-row
        border
        @selection-change="handleSelectionChange"
      >
        <el-table-column type="selection" width="55" align="center" />
        <el-table-column label="角色名称" prop="roleName" min-width="100" />
        <el-table-column label="角色编码" prop="roleCode" width="150" />

        <el-table-column label="状态" align="center" width="100">
          <template #default="scope">
            <el-tag v-if="scope.row.state" type="success">正常</el-tag>
            <el-tag v-else type="info">禁用</el-tag>
          </template>
        </el-table-column>

        <el-table-column label="排序" align="center" width="80" prop="orderNum" />

        <el-table-column fixed="right" label="操作" width="220">
          <template #default="scope">
            <el-button
              type="primary"
              size="small"
              link
              icon="position"
              @click="handleOpenAssignPermDialog(scope.row)"
            >
              分配权限
            </el-button>
            <el-button
              type="primary"
              size="small"
              link
              icon="edit"
              @click="handleOpenDialog(scope.row.id)"
            >
              编辑
            </el-button>
            <el-button
              type="danger"
              size="small"
              link
              icon="delete"
              @click="handleDelete(scope.row.id)"
            >
              删除
            </el-button>
          </template>
        </el-table-column>
      </el-table>

      <pagination
        v-if="total > 0"
        v-model:total="total"
        v-model:page="queryParams.skipCount"
        v-model:limit="queryParams.maxResultCount"
        @pagination="handleQuery"
      />
    </el-card>

    <!-- 角色表单弹窗 -->
    <el-dialog
      v-model="dialog.visible"
      :title="dialog.title"
      width="500px"
      @close="handleCloseDialog"
    >
      <el-form ref="roleFormRef" :model="formData" :rules="rules" label-width="100px">
        <el-form-item label="角色名称" prop="roleName">
          <el-input v-model="formData.roleName" placeholder="请输入角色名称" />
        </el-form-item>

        <el-form-item label="角色编码" prop="roleCode">
          <el-input v-model="formData.roleCode" placeholder="请输入角色编码" />
        </el-form-item>

        <el-form-item label="数据权限" prop="dataScope">
          <el-select v-model="formData.dataScope">
            <el-option :key="0" label="全部数据" :value="0" />
            <el-option :key="1" label="自定义数据" :value="1" />
            <el-option :key="2" label="本部门数据" :value="2" />
            <el-option :key="3" label="部门及子部门数据" :value="3" />
            <el-option :key="4" label="用户本人数据" :value="4" />
          </el-select>
        </el-form-item>

        <el-form-item
          v-if="formData.dataScope === CUSTOM_DATA_SCOPE"
          label="自定义部门"
          prop="deptIds"
        >
          <el-tree-select
            v-model="formData.deptIds"
            :data="deptOptions"
            :props="{ value: 'value', label: 'label', children: 'children' }"
            node-key="value"
            check-strictly
            clearable
            filterable
            default-expand-all
            multiple
            show-checkbox
            style="width: 100%"
          />
        </el-form-item>

        <el-form-item label="状态" prop="state">
          <el-radio-group v-model="formData.state">
            <el-radio :value="true">正常</el-radio>
            <el-radio :value="false">停用</el-radio>
          </el-radio-group>
        </el-form-item>

        <el-form-item label="排序" prop="orderNum">
          <el-input-number
            v-model="formData.orderNum"
            controls-position="right"
            :min="0"
            style="width: 100px"
          />
        </el-form-item>
        <el-form-item label="备注">
          <el-input v-model="formData.remark" type="textarea" placeholder="请输入备注" />
        </el-form-item>
      </el-form>

      <template #footer>
        <div class="dialog-footer">
          <el-button type="primary" @click="handleSubmit">确 定</el-button>
          <el-button @click="handleCloseDialog">取 消</el-button>
        </div>
      </template>
    </el-dialog>

    <!-- 分配权限弹窗 -->
    <el-drawer
      v-model="assignPermDialogVisible"
      :title="'【' + checkedRole.name+ '】权限分配'"
      :size="drawerSize"
    >
      <div class="flex-x-between">
        <el-input v-model="permKeywords" clearable class="w-[150px]" placeholder="菜单权限名称">
          <template #prefix>
            <Search />
          </template>
        </el-input>

        <div class="flex-center ml-5">
          <el-button type="primary" size="small" plain @click="togglePermTree">
            <template #icon>
              <Switch />
            </template>
            {{ isExpanded ? "收缩" : "展开" }}
          </el-button>
          <el-checkbox
            v-model="parentChildLinked"
            class="ml-5"
            @change="handleparentChildLinkedChange"
          >
            父子联动
          </el-checkbox>

          <el-tooltip placement="bottom">
            <template #content>
              如果只需勾选菜单权限，不需要勾选子菜单或者按钮权限，请关闭父子联动
            </template>
            <el-icon class="ml-1 color-[--el-color-primary] inline-block cursor-pointer">
              <QuestionFilled />
            </el-icon>
          </el-tooltip>
        </div>
      </div>

      <el-tree
        ref="permTreeRef"
        node-key="value"
        show-checkbox
        :data="menuPermOptions"
        :filter-node-method="handlePermFilter"
        :default-expand-all="true"
        :check-strictly="!parentChildLinked"
        class="mt-5"
      >
        <template #default="{ data }">
          {{ data.label }}
        </template>
      </el-tree>
      <template #footer>
        <div class="dialog-footer">
          <el-button type="primary" @click="handleAssignPermSubmit">确 定</el-button>
          <el-button @click="assignPermDialogVisible = false">取 消</el-button>
        </div>
      </template>
    </el-drawer>
  </div>
</template>

<script setup lang="ts">
import { useResponsiveDialogSize, useTableSelection } from "@/composables";
import RoleAPI, { type RolePageVO, type RoleForm, type RolePageQuery } from "@/api/system/role.api";
import MenuAPI from "@/api/system/menu.api";
import DeptAPI from "@/api/system/dept.api";
import { normalizeRoleDataScope } from "@/types/api/system/role";

defineOptions({
  name: "Role",
  inheritAttrs: false,
});

const queryFormRef = ref();
const roleFormRef = ref();
const permTreeRef = ref();
const CUSTOM_DATA_SCOPE = 1;

const loading = ref(false);
const { selectedIds: ids, handleSelectionChange } = useTableSelection<RolePageVO, string>();
const total = ref(0);

const queryParams = reactive<RolePageQuery>({
  skipCount: 1,
  maxResultCount: 10,
});

// 角色表格数据
const roleList = ref<RolePageVO[]>();
// 菜单权限下拉
const menuPermOptions = ref<OptionType[]>([]);
// 数据权限部门下拉
const deptOptions = ref<OptionType[]>([]);

// 弹窗
const dialog = reactive({
  title: "",
  visible: false,
});

const { dialogSize: drawerSize } = useResponsiveDialogSize();

// 角色表单
const formData = reactive<RoleForm>({
  orderNum: 1,
  dataScope: 0,
  state: true,
  deptIds: [],
  menuIds: [],
});

function resetFormData() {
  Object.assign(formData, {
    id: undefined,
    roleName: undefined,
    roleCode: undefined,
    remark: undefined,
    dataScope: 0,
    state: true,
    orderNum: 1,
    deptIds: [],
    menuIds: [],
  });
}

const validateDeptIds = (_rule: any, value: string[], callback: (error?: Error) => void) => {
  if (formData.dataScope !== CUSTOM_DATA_SCOPE) {
    callback();
    return;
  }

  if (value && value.length > 0) {
    callback();
    return;
  }

  callback(new Error("请选择自定义部门"));
};

const rules = reactive({
  roleName: [{ required: true, message: "请输入角色名称", trigger: "blur" }],
  roleCode: [{ required: true, message: "请输入角色编码", trigger: "blur" }],
  dataScope: [{ required: true, message: "请选择数据权限", trigger: "blur" }],
  deptIds: [{ validator: validateDeptIds, trigger: "change" }],
  state: [{ required: true, message: "请选择状态", trigger: "blur" }],
});

// 选中的角色
interface CheckedRole {
  id?: string;
  name?: string;
}
const checkedRole = ref<CheckedRole>({});
const assignPermDialogVisible = ref(false);

const permKeywords = ref("");
const isExpanded = ref(true);

const parentChildLinked = ref(true);

// 查询
function handleQuery() {
  loading.value = true;
  RoleAPI.getPage(queryParams)
    .then((data) => {
      roleList.value = data.items;
      total.value = data.totalCount;
    })
    .finally(() => {
      loading.value = false;
    });
}

// 重置查询
function handleResetQuery() {
  queryFormRef.value.resetFields();
  queryParams.skipCount = 1;
  handleQuery();
}

async function ensureDeptOptionsLoaded() {
  if (deptOptions.value.length > 0) {
    return;
  }

  deptOptions.value = await DeptAPI.getOptions();
}

// 打开角色弹窗
async function handleOpenDialog(roleId?: string) {
  resetFormData();
  if (roleId) {
    dialog.title = "修改角色";
    const data = await RoleAPI.getFormData(roleId);
    Object.assign(formData, {
      ...data,
      dataScope: normalizeRoleDataScope(data.dataScope),
      state: data.state ?? true,
      orderNum: data.orderNum ?? 1,
      deptIds: data.deptIds ?? [],
      menuIds: data.menuIds ?? [],
    });

    if (formData.dataScope === CUSTOM_DATA_SCOPE) {
      await ensureDeptOptionsLoaded();
    }
  } else {
    dialog.title = "新增角色";
  }

  dialog.visible = true;
}

// 提交角色表单
function handleSubmit() {
  roleFormRef.value.validate((valid: any) => {
    if (valid) {
      loading.value = true;
      const roleId = formData.id;
      const normalizedDeptIds = formData.dataScope === CUSTOM_DATA_SCOPE ? (formData.deptIds ?? []) : [];
      if (roleId) {
        const payload: RoleForm = {
          ...formData,
          deptIds: normalizedDeptIds,
          // 菜单分配在“分配权限”抽屉中单独处理，防止编辑基础信息时误清空菜单权限
          menuIds: undefined,
        };
        RoleAPI.update(roleId, payload)
          .then(() => {
            ElMessage.success("修改成功");
            handleCloseDialog();
            handleResetQuery();
          })
          .finally(() => (loading.value = false));
      } else {
        const payload: RoleForm = {
          ...formData,
          deptIds: normalizedDeptIds,
          menuIds: formData.menuIds ?? [],
        };
        RoleAPI.create(payload)
          .then(() => {
            ElMessage.success("新增成功");
            handleCloseDialog();
            handleResetQuery();
          })
          .finally(() => (loading.value = false));
      }
    }
  });
}

// 关闭弹窗
function handleCloseDialog() {
  dialog.visible = false;

  roleFormRef.value?.resetFields();
  roleFormRef.value?.clearValidate();
  resetFormData();
}

// 删除角色
function handleDelete(roleId?: string) {
  const roleIds = roleId ? [roleId] : ids.value;
  if (roleIds.length === 0) {
    ElMessage.warning("请勾选删除项");
    return;
  }

  ElMessageBox.confirm("确认删除已选中的数据项?", "警告", {
    confirmButtonText: "确定",
    cancelButtonText: "取消",
    type: "warning",
  }).then(
    () => {
      loading.value = true;
      RoleAPI.deleteByIds(roleIds.join(","))
        .then(() => {
          ElMessage.success("删除成功");
          handleResetQuery();
        })
        .finally(() => (loading.value = false));
    },
    () => {
      ElMessage.info("已取消删除");
    }
  );
}

// 打开分配菜单权限弹窗
async function handleOpenAssignPermDialog(row: RolePageVO) {
  const roleId = row.id;
  if (roleId) {
    assignPermDialogVisible.value = true;
    loading.value = true;

    checkedRole.value.id = roleId;
    checkedRole.value.name = row.roleName;

    Promise.all([MenuAPI.getOptions(), RoleAPI.getRoleMenuIds(roleId)])
      .then(async ([menus, checkedMenuIds]) => {
        menuPermOptions.value = menus;
        await nextTick();
        permTreeRef.value?.setCheckedKeys([], false);
        permTreeRef.value?.setCheckedKeys(checkedMenuIds, false);
      })
      .finally(() => {
        loading.value = false;
      });
  }
}

// 分配菜单权限提交
function handleAssignPermSubmit() {
  const roleId = checkedRole.value.id;
  if (roleId) {
    const checkedMenuIds: string[] = permTreeRef
      .value!.getCheckedNodes(false, true)
      .map((node: any) => node.value);

    loading.value = true;
    RoleAPI.updateRoleMenus(roleId, checkedMenuIds)
      .then(() => {
        ElMessage.success("分配权限成功");
        assignPermDialogVisible.value = false;
        handleResetQuery();
      })
      .finally(() => {
        loading.value = false;
      });
  }
}

// 展开/收缩 菜单权限树
function togglePermTree() {
  isExpanded.value = !isExpanded.value;
  if (permTreeRef.value) {
    Object.values(permTreeRef.value.store.nodesMap).forEach((node: any) => {
      if (isExpanded.value) {
        node.expand();
      } else {
        node.collapse();
      }
    });
  }
}

// 权限筛选
watch(permKeywords, (val) => {
  permTreeRef.value?.filter(val);
});

watch(
  () => formData.dataScope,
  (val) => {
    if (val === CUSTOM_DATA_SCOPE) {
      void ensureDeptOptionsLoaded();
      return;
    }

    formData.deptIds = [];
  }
);

function handlePermFilter(
  value: string,
  data: {
    [key: string]: any;
  }
) {
  if (!value) return true;
  return data.label.includes(value);
}

// 父子菜单节点是否联动
function handleparentChildLinkedChange(val: any) {
  parentChildLinked.value = val;
}

onMounted(() => {
  handleQuery();
});
</script>
