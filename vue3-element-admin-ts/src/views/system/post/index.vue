<template>
  <div class="app-container">
    <div class="search-bar">
      <el-form ref="queryFormRef" :model="queryParams" :inline="true">
        <el-form-item prop="keywords" label="关键字">
          <el-input
            v-model="queryParams.keywords"
            placeholder="岗位名称"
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
        :data="postList"
        highlight-current-row
        border
        @selection-change="handleSelectionChange"
      >
        <el-table-column type="selection" width="55" align="center" />
        <el-table-column label="岗位名称" prop="postName" min-width="100" />
        <el-table-column label="岗位编码" prop="postCode" width="150" />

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

    <!-- 岗位表单弹窗 -->
    <el-dialog
      v-model="dialog.visible"
      :title="dialog.title"
      width="500px"
      @close="handleCloseDialog"
    >
      <el-form ref="postFormRef" :model="formData" :rules="rules" label-width="100px">
        <el-form-item label="岗位名称" prop="postName">
          <el-input v-model="formData.postName" placeholder="请输入岗位名称" />
        </el-form-item>

        <el-form-item label="岗位编码" prop="postCode">
          <el-input v-model="formData.postCode" placeholder="请输入岗位编码" />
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
  </div>
</template>

<script setup lang="ts">
import { useAppStore } from "@/store/modules/app.store";
import { DeviceEnum } from "@/enums/settings/device.enum";

import PostAPI, { type PostPageVO, type PostForm, type PostPageQuery } from "@/api/system/post.api";
import MenuAPI from "@/api/system/menu.api";

defineOptions({
  name: "Post",
  inheritAttrs: false,
});

const appStore = useAppStore();

const queryFormRef = ref();
const postFormRef = ref();

const loading = ref(false);
const ids = ref<number[]>([]);
const total = ref(0);

const queryParams = reactive<PostPageQuery>({
  skipCount: 1,
  maxResultCount: 10,
});

// 岗位表格数据
const postList = ref<PostPageVO[]>();

// 弹窗
const dialog = reactive({
  title: "",
  visible: false,
});

const drawerSize = computed(() => (appStore.device === DeviceEnum.DESKTOP ? "600px" : "90%"));

// 岗位表单
const formData = reactive<PostForm>({
  orderNum: 1,
  state: true,
  deptIds: [],
  menuIds: [],
});

const rules = reactive({
  postName: [{ required: true, message: "请输入岗位名称", trigger: "blur" }],
  postCode: [{ required: true, message: "请输入岗位编码", trigger: "blur" }],
  state: [{ required: true, message: "请选择状态", trigger: "blur" }],
});

// 选中的岗位
interface CheckedPost {
  id?: string;
  name?: string;
}
const checkedPost = ref<CheckedPost>({});
const assignPermDialogVisible = ref(false);

const permKeywords = ref("");
const isExpanded = ref(true);

const parentChildLinked = ref(true);

function resetFormData() {
  Object.assign(formData, {
    id: undefined,
    postName: undefined,
    postCode: undefined,
    remark: undefined,
    orderNum: 1,
    state: true,
  });
}

// 查询
function handleQuery() {
  loading.value = true;
  PostAPI.getPage(queryParams)
    .then((data) => {
      postList.value = data.items;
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

// 行复选框选中
function handleSelectionChange(selection: any) {
  ids.value = selection.map((item: any) => item.id);
}

// 打开岗位弹窗
async function handleOpenDialog(postId?: string) {
  resetFormData();
  if (postId) {
    dialog.title = "修改岗位";
    const data = await PostAPI.getFormData(postId);
    Object.assign(formData, data);
  } else {
    dialog.title = "新增岗位";
  }

  dialog.visible = true;
}

// 提交岗位表单
function handleSubmit() {
  postFormRef.value.validate((valid: any) => {
    if (valid) {
      loading.value = true;
      const postId = formData.id;
      if (postId) {
        PostAPI.update(postId, formData)
          .then(() => {
            ElMessage.success("修改成功");
            handleCloseDialog();
            handleResetQuery();
          })
          .finally(() => (loading.value = false));
      } else {
        PostAPI.create(formData)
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

  postFormRef.value.resetFields();
  postFormRef.value.clearValidate();

  resetFormData();
}

// 删除岗位
function handleDelete(postId?: string) {
  const postIds = postId ? [postId] : ids.value;
  if (postIds.length === 0) {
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
      PostAPI.deleteByIds(postIds.join(","))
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
