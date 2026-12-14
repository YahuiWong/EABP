<template>
  <div class="app-container">
    <div class="search-bar">
      <el-form ref="queryFormRef" :model="queryParams" :inline="true">
        <el-form-item prop="keywords" label="关键字">
          <el-input
            v-model="queryParams.keywords"
            placeholder="配置名称"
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
        :data="configList"
        highlight-current-row
        border
        @selection-change="handleSelectionChange"
      >
        <el-table-column type="selection" width="55" align="center" />
        <el-table-column label="配置名称" prop="configName" min-width="100" />
        <el-table-column label="配置键" prop="configKey" min-width="100" />
        <el-table-column label="配置值" prop="configValue" width="150" />
        <el-table-column label="配置类型" width="100" align="center">
              <template #default="scope">
                <!-- 性别字典翻译 -->
                <DictLabel v-model="scope.row.configType" code="sys_config_type" />
              </template>
        </el-table-column>


        <el-table-column label="排序" align="center" width="80" prop="orderNum" />

        <el-table-column fixed="right" label="操作" width="220">
          <template #default="scope">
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

    <!-- 配置表单弹窗 -->
    <el-dialog
      v-model="dialog.visible"
      :title="dialog.title"
      width="500px"
      @close="handleCloseDialog"
    >
      <el-form ref="configFormRef" :model="formData" :rules="rules" label-width="100px">
        <el-form-item label="配置名称" prop="configName">
          <el-input v-model="formData.configName" placeholder="请输入配置名称" />
        </el-form-item>

        <el-form-item label="配置键" prop="configKey">
          <el-input v-model="formData.configKey" placeholder="请输入配置键" />
        </el-form-item>

        <el-form-item label="配置值" prop="configValue">
          <el-input v-model="formData.configValue" placeholder="请输入配置值" />
        </el-form-item>

        <!-- <el-form-item label="状态" prop="state">
          <el-radio-group v-model="formData.state">
            <el-radio :value="true">正常</el-radio>
            <el-radio :value="false">停用</el-radio>
          </el-radio-group>
        </el-form-item> -->
        <el-form-item label="配置类型" prop="configType">
          <Dict v-model="formData.configType" code="sys_config_type" />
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
  </div>
</template>

<script setup lang="ts">
import { useTableSelection } from "@/composables";
import ConfigAPI, { type ConfigPageVO, type ConfigForm, type ConfigPageQuery } from "@/api/system/config.api";

defineOptions({
  name: "Config",
  inheritAttrs: false,
});

const queryFormRef = ref();
const configFormRef = ref();

const loading = ref(false);
const { selectedIds: ids, handleSelectionChange } = useTableSelection<ConfigPageVO, string>();
const total = ref(0);

const queryParams = reactive<ConfigPageQuery>({
  skipCount: 1,
  maxResultCount: 10,
});

// 配置表格数据
const configList = ref<ConfigPageVO[]>();

// 弹窗
const dialog = reactive({
  title: "",
  visible: false,
});

// 配置表单
const formData = reactive<ConfigForm>({
  orderNum: 1,
});

const rules = reactive({
  configName: [{ required: true, message: "请输入配置名称", trigger: "blur" }],
  configKey: [{ required: true, message: "请输入配置键", trigger: "blur" }],
  configValue: [{ required: true, message: "请输入配置值", trigger: "blur" }],
});

// 查询
function handleQuery() {
  loading.value = true;
  ConfigAPI.getPage(queryParams)
    .then((data) => {
      configList.value = data.items;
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

function resetFormData() {
  Object.assign(formData, {
    id: undefined,
    configName: undefined,
    configKey: undefined,
    configValue: undefined,
    configType: undefined,
    orderNum: 1,
    remark: undefined,
    creationTime: undefined,
  });
}

// 打开配置弹窗
async function handleOpenDialog(configId?: string) {
  resetFormData();
  if (configId) {
    dialog.title = "修改配置";
    const data = await ConfigAPI.getFormData(configId);
    Object.assign(formData, data);
  } else {
    dialog.title = "新增配置";
  }

  dialog.visible = true;
}

// 提交配置表单
function handleSubmit() {
  configFormRef.value.validate((valid: any) => {
    if (valid) {
      loading.value = true;
      const configId = formData.id;
      if (configId) {
        ConfigAPI.update(configId, formData)
          .then(() => {
            ElMessage.success("修改成功");
            handleCloseDialog();
            handleResetQuery();
          })
          .finally(() => (loading.value = false));
      } else {
        ConfigAPI.create(formData)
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

  configFormRef.value.resetFields();
  configFormRef.value.clearValidate();

  resetFormData();
}

// 删除配置
function handleDelete(configId?: string) {
  const configIds = configId ? [configId] : ids.value;
  if (configIds.length === 0) {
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
      ConfigAPI.deleteByIds(configIds.join(","))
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

onMounted(() => {
  handleQuery();
});
</script>
