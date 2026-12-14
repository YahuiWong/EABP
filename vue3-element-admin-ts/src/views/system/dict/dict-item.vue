<!-- 字典项 -->
<template>
  <div class="app-container">
    <div class="search-bar mt-5">
      <el-form ref="queryFormRef" :model="queryParams" :inline="true">
        <el-form-item label="字典名称" prop="dictLabel">
          <el-input
            v-model="queryParams.dictLabel"
            placeholder="字典名称"
            clearable
            @keyup.enter="handleQuery"
          />
        </el-form-item>
        <el-form-item label="字典编码" prop="dictValue">
          <el-input
            v-model="queryParams.dictValue"
            placeholder="字典编码"
            clearable
            @keyup.enter="handleQuery"
          />
        </el-form-item>
        <el-form-item label="状态"  prop="state">
          <el-radio-group v-model="queryParams.state">
            <el-radio :value="true">启用</el-radio>
            <el-radio :value="false">禁用</el-radio>
          </el-radio-group>
        </el-form-item>
        <el-form-item>
          <el-button type="primary" icon="search" @click="handleQuery()">搜索</el-button>
          <el-button icon="refresh" @click="handleResetQuery()">重置</el-button>
        </el-form-item>
      </el-form>
    </div>

    <el-card shadow="never">
      <div class="mb-[10px]">
        <el-button type="success" icon="plus" @click="handleOpenDialog()">新增</el-button>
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
        <el-table-column label="字典项标签" prop="dictLabel" />
        <el-table-column label="字典项值" prop="dictValue" />
        <el-table-column label="排序" prop="orderNum" />
        <el-table-column label="状态">
          <template #default="scope">
            <el-tag :type="scope.row.state ? 'success' : 'info'">
              {{ scope.row.state? "启用" : "禁用" }}
            </el-tag>
          </template>
        </el-table-column>

        <el-table-column fixed="right" label="操作" align="center" width="220">
          <template #default="scope">
            <el-button
              type="primary"
              link
              size="small"
              icon="edit"
              @click.stop="handleOpenDialog(scope.row)"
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

      <pagination
        v-if="total > 0"
        v-model:total="total"
        v-model:page="queryParams.skipCount"
        v-model:limit="queryParams.maxResultCount"
        @pagination="handleQuery"
      />
    </el-card>

    <!--字典项弹窗-->
    <el-dialog
      v-model="dialog.visible"
      :title="dialog.title"
      width="820px"
      @close="handleCloseDialog"
    >
      <el-form ref="dataFormRef" :model="formData" :rules="computedRules" label-width="100px">
        <el-card shadow="never">
          <el-form-item label="字典项标签" prop="label">
            <el-input v-model="formData.dictLabel" placeholder="请输入字典标签" />
          </el-form-item>
          <el-form-item label="字典项值" prop="value">
            <el-input v-model="formData.dictValue" placeholder="请输入字典值" />
          </el-form-item>
          <el-form-item label="状态">
            <el-radio-group v-model="formData.state">
              <el-radio :value="true">启用</el-radio>
              <el-radio :value="false">禁用</el-radio>
            </el-radio-group>
          </el-form-item>
          <el-form-item label="排序">
            <el-input-number v-model="formData.orderNum" controls-position="right" />
          </el-form-item>
          <el-form-item label="备注">
            <el-input v-model="formData.remark" type="textarea" placeholder="请输入备注" />
          </el-form-item>
        </el-card>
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
import DictAPI, { type DictItemPageQuery, type DictItemPageVO, type DictItemForm } from "@/api/system/dict.api";

const route = useRoute();

const dictType = ref(route.query.dictType as string);

const queryFormRef = ref();
const dataFormRef = ref();

const loading = ref(false);
const ids = ref<number[]>([]);
const total = ref(0);

const queryParams = reactive<DictItemPageQuery>({
  skipCount: 1,
  maxResultCount: 10,
  dictType: dictType.value,
  dictLabel: "",
  dictValue: "",
  state: undefined
});

const tableData = ref<DictItemPageVO[]>();

const dialog = reactive({
  title: "",
  visible: false,
});

const formData = reactive<DictItemForm>({
  id: "",
  orderNum: 0,
  remark: "",
  listClass: "",
  cssClass: "",
  dictType: dictType.value,
  dictLabel: "",
  dictValue: "",
  isDefault: false,
  state: false
});

const computedRules = computed(() => {
  const rules: Partial<Record<string, any>> = {
    dictValue: [{ required: true, message: "请输入字典值", trigger: "blur" }],
    dictLabel: [{ required: true, message: "请输入字典标签", trigger: "blur" }],
  };
  return rules;
});

// 查询
function handleQuery() {
  loading.value = true;
  DictAPI.getDictItemPage(dictType.value, queryParams)
    .then((data) => {
      tableData.value = data.items;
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

// 行选择
function handleSelectionChange(selection: any) {
  ids.value = selection.map((item: any) => item.id);
}

// 打开弹窗
async function handleOpenDialog(row?: DictItemPageVO) {
  Object.assign(formData, {
    id: undefined,
    dictType: dictType.value,
    dictLabel: undefined,
    dictValue: undefined,
    orderNum: 1,
    state: true,
  });
  dialog.title = row ? "编辑字典项" : "新增字典项";
  dataFormRef.value?.resetFields();

  if (row?.id) {
    const data = await DictAPI.getDictItemFormData(dictType.value, row.id);
    Object.assign(formData, data);
  }

  dialog.visible = true;
}

// 提交表单
function handleSubmitClick() {
  dataFormRef.value.validate((isValid: boolean) => {
    if (isValid) {
      loading.value = true;
      const id = formData.id;
      formData.dictType = dictType.value;
      if (id) {
        DictAPI.updateDictItem(dictType.value, id, formData)
          .then(() => {
            ElMessage.success("修改成功");
            handleCloseDialog();
            handleQuery();
          })
          .finally(() => (loading.value = false));
      } else {
        DictAPI.createDictItem(dictType.value, formData)
          .then(() => {
            ElMessage.success("新增成功");
            handleCloseDialog();
            handleQuery();
          })
          .finally(() => (loading.value = false));
      }
    }
  });
}

// 关闭弹窗
function handleCloseDialog() {
  dialog.visible = false;

  dataFormRef.value.resetFields();
  dataFormRef.value.clearValidate();

  formData.id = undefined;
  formData.orderNum = 1;
  formData.state = true;
}
/**
 * 删除字典
 *
 * @param id 字典ID
 */
function handleDelete(id?: string) {
  const itemIds = id ? [id] : ids.value;
  if (itemIds.length === 0) {
    ElMessage.warning("请勾选删除项");
    return;
  }
  ElMessageBox.confirm("确认删除已选中的数据项?", "警告", {
    confirmButtonText: "确定",
    cancelButtonText: "取消",
    type: "warning",
  }).then(
    () => {
      DictAPI.deleteDictItems(itemIds.join(",")).then(() => {
        ElMessage.success("删除成功");
        handleResetQuery();
      });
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
