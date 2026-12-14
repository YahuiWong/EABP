<template>
  <div class="app-container">
    <div class="search-bar">
      <el-form ref="queryFormRef" :model="queryParams" :inline="true">
        <el-form-item label="关键字" prop="keyword">
          <el-input
            v-model="queryParams.keyword"
            placeholder="声明类型/显示名称"
            clearable
            @keyup.enter="handleQuery"
          />
        </el-form-item>
        <el-form-item label="状态" prop="state">
          <el-radio-group v-model="queryParams.state">
            <el-radio :value="true">启用</el-radio>
            <el-radio :value="false">禁用</el-radio>
          </el-radio-group>
        </el-form-item>
        <el-form-item>
          <el-button type="primary" icon="search" @click="handleQuery">搜索</el-button>
          <el-button icon="refresh" @click="handleResetQuery">重置</el-button>
        </el-form-item>
      </el-form>
    </div>

    <el-card shadow="never">
      <template #header>
        <div class="flex items-center justify-between gap-3">
          <span>Claim Type 管理</span>
          <el-tag type="info">第一批声明类型定义层</el-tag>
        </div>
      </template>

      <div class="mb-[10px]">
        <el-button type="success" icon="plus" @click="handleAddClick">新增</el-button>
        <el-button type="danger" :disabled="ids.length === 0" icon="delete" @click="handleDelete()">
          删除
        </el-button>
      </div>

      <el-table
        v-loading="loading"
        highlight-current-row
        :data="tableData"
        border
        @selection-change="handleSelectionChange"
      >
        <el-table-column type="selection" width="55" align="center" />
        <el-table-column label="显示名称" prop="displayName" min-width="180" />
        <el-table-column label="声明类型" prop="claimType" min-width="220" />
        <el-table-column label="是否必填" prop="isRequired" width="100">
          <template #default="scope">
            <el-tag :type="scope.row.isRequired ? 'warning' : 'info'">
              {{ scope.row.isRequired ? "必填" : "可选" }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="状态" prop="state" width="100">
          <template #default="scope">
            <el-tag :type="scope.row.state ? 'success' : 'info'">
              {{ scope.row.state ? "启用" : "禁用" }}
            </el-tag>
          </template>
        </el-table-column>
        <el-table-column label="排序" prop="orderNum" width="80" />
        <el-table-column label="说明" prop="description" min-width="180" show-overflow-tooltip />
        <el-table-column fixed="right" label="操作" align="center" width="160">
          <template #default="scope">
            <el-button type="primary" link size="small" icon="edit" @click.stop="handleEditClick(scope.row.id)">
              编辑
            </el-button>
            <el-button type="danger" link size="small" icon="delete" @click.stop="handleDelete(scope.row.id)">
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

    <el-dialog v-model="dialog.visible" :title="dialog.title" width="600px" @closed="handleDialogClosed">
      <el-form ref="dataFormRef" :model="formData" :rules="rules" label-width="100px">
        <el-form-item label="显示名称" prop="displayName">
          <el-input v-model="formData.displayName" placeholder="请输入显示名称" />
        </el-form-item>
        <el-form-item label="声明类型" prop="claimType">
          <el-input v-model="formData.claimType" placeholder="例如 tenant_id" />
        </el-form-item>
        <el-form-item label="显示排序" prop="orderNum">
          <el-input-number v-model="formData.orderNum" :min="0" controls-position="right" />
        </el-form-item>
        <el-form-item label="是否必填">
          <el-radio-group v-model="formData.isRequired">
            <el-radio :value="true">必填</el-radio>
            <el-radio :value="false">可选</el-radio>
          </el-radio-group>
        </el-form-item>
        <el-form-item label="状态">
          <el-radio-group v-model="formData.state">
            <el-radio :value="true">启用</el-radio>
            <el-radio :value="false">禁用</el-radio>
          </el-radio-group>
        </el-form-item>
        <el-form-item label="说明">
          <el-input v-model="formData.description" type="textarea" placeholder="请输入说明" />
        </el-form-item>
      </el-form>

      <template #footer>
        <div class="dialog-footer">
          <el-button type="primary" @click="handleSubmitClick">确 定</el-button>
          <el-button @click="handleCloseDialog">取 消</el-button>
        </div>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import ClaimTypeAPI, {
  type ClaimTypeForm,
  type ClaimTypePageQuery,
  type ClaimTypePageVO,
} from "@/api/system/claim-type.api";

defineOptions({
  name: "ClaimType",
  inheritAttrs: false,
});

const queryFormRef = ref();
const dataFormRef = ref();

const loading = ref(false);
const ids = ref<Array<string>>([]);
const total = ref(0);

const queryParams = reactive<ClaimTypePageQuery>({
  skipCount: 1,
  maxResultCount: 10,
});

const tableData = ref<ClaimTypePageVO[]>();

const dialog = reactive({
  title: "",
  visible: false,
});

function createDefaultFormData(): ClaimTypeForm {
  return {
    id: undefined,
    claimType: "",
    displayName: "",
    description: "",
    isRequired: false,
    state: true,
    orderNum: 1,
  };
}

const formData = reactive<ClaimTypeForm>(createDefaultFormData());

function resetFormData() {
  Object.assign(formData, createDefaultFormData());
}

const rules = computed(() => ({
  displayName: [{ required: true, message: "请输入显示名称", trigger: "blur" }],
  claimType: [{ required: true, message: "请输入声明类型", trigger: "blur" }],
  orderNum: [{ required: true, message: "请输入显示排序", trigger: "blur" }],
}));

function handleQuery() {
  loading.value = true;
  ClaimTypeAPI.getPage(queryParams)
    .then((data) => {
      tableData.value = data.items;
      total.value = data.totalCount;
    })
    .finally(() => {
      loading.value = false;
    });
}

function handleResetQuery() {
  queryFormRef.value?.resetFields();
  queryParams.skipCount = 1;
  handleQuery();
}

function handleSelectionChange(selection: ClaimTypePageVO[]) {
  ids.value = selection.map((item) => item.id).filter(Boolean) as string[];
}

function handleAddClick() {
  resetFormData();
  dialog.title = "新增 Claim Type";
  dialog.visible = true;
}

async function handleEditClick(id: string) {
  resetFormData();
  dialog.title = "修改 Claim Type";
  const data = await ClaimTypeAPI.getFormData(id);
  Object.assign(formData, {
    ...createDefaultFormData(),
    ...data,
  });
  dialog.visible = true;
}

function handleSubmitClick() {
  dataFormRef.value.validate((valid: boolean) => {
    if (!valid) {
      return;
    }

    loading.value = true;
    const id = formData.id;
    const request = id
      ? ClaimTypeAPI.update(id, formData).then(() => ElMessage.success("修改成功"))
      : ClaimTypeAPI.create(formData).then(() => ElMessage.success("新增成功"));

    request
      .then(() => {
        handleCloseDialog();
        handleQuery();
      })
      .finally(() => {
        loading.value = false;
      });
  });
}

function handleCloseDialog() {
  dialog.visible = false;
}

function handleDialogClosed() {
  dataFormRef.value?.resetFields();
  dataFormRef.value?.clearValidate();
  resetFormData();
}

function handleDelete(id?: string) {
  const targetIds = id ? [id] : ids.value;
  if (targetIds.length === 0) {
    ElMessage.warning("请勾选删除项");
    return;
  }

  ElMessageBox.confirm("确认删除已选中的 Claim Type?", "警告", {
    confirmButtonText: "确定",
    cancelButtonText: "取消",
    type: "warning",
  }).then(
    () => {
      ClaimTypeAPI.deleteByIds(targetIds.join(",")).then(() => {
        ElMessage.success("删除成功");
        handleResetQuery();
      });
    },
    () => {
      ElMessage.info("已取消删除");
    },
  );
}

onMounted(() => {
  handleQuery();
});
</script>
