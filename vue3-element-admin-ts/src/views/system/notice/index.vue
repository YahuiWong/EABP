<template>
  <div class="app-container">
    <div class="search-bar">
      <el-form ref="queryFormRef" :model="queryParams" :inline="true">
        <el-form-item prop="title" label="关键字">
          <el-input
            v-model="queryParams.title"
            placeholder="通知公告标题"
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
        :data="noticeList"
        highlight-current-row
        border
        @selection-change="handleSelectionChange"
      >
        <el-table-column type="selection" width="55" align="center" />
        <el-table-column label="通知公告标题" prop="title" min-width="100" />

        <el-table-column label="类型" width="100" align="center">
              <template #default="scope">
                <!-- 性别字典翻译 -->
                <DictLabel v-model="scope.row.type" code="sys_notice_type" />
              </template>
        </el-table-column>
        <el-table-column label="状态" align="center" prop="state" width="80">
              <template #default="scope">
                <el-tag :type="scope.row.state? 'success' : 'info'">
                  {{ scope.row.state? "正常" : "禁用" }}
                </el-tag>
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
      <el-form ref="noticeFormRef" :model="formData" :rules="rules" label-width="100px">
        <el-form-item label="通知公告标题" prop="noticeName">
          <el-input v-model="formData.title" placeholder="请输入通知公告标题" />
        </el-form-item>

        <el-form-item label="通知类型" prop="type">
          <Dict v-model="formData.type" code="sys_notice_type" />
        </el-form-item>



        <el-form-item label="状态" prop="state">
          <el-radio-group v-model="formData.state">
            <el-radio :value="true">正常</el-radio>
            <el-radio :value="false">停用</el-radio>
          </el-radio-group>
        </el-form-item>
        <el-form-item label="通知内容" prop="content">
         <el-input v-model="formData.content" placeholder="请输入通知内容" />
        </el-form-item>

        <el-form-item label="排序" prop="orderNum">
          <el-input-number
            v-model="formData.orderNum"
            controls-position="right"
            :min="0"
            style="width: 100px"
          />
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

import NoticeAPI, { type NoticePageVO, type NoticeForm, type NoticePageQuery } from "@/api/system/notice.api";
import MenuAPI from "@/api/system/menu.api";

defineOptions({
  name: "Notice",
  inheritAttrs: false,
});

const appStore = useAppStore();

const queryFormRef = ref();
const noticeFormRef = ref();

const loading = ref(false);
const ids = ref<number[]>([]);
const total = ref(0);

const queryParams = reactive<NoticePageQuery>({
  skipCount: 1,
  maxResultCount: 10,
  title: undefined,
});

// 配置表格数据
const noticeList = ref<NoticePageVO[]>();

// 弹窗
const dialog = reactive({
  title: "",
  visible: false,
});

const drawerSize = computed(() => (appStore.device === DeviceEnum.DESKTOP ? "600px" : "90%"));

// 配置表单
const formData = reactive<NoticeForm>({
  orderNum: 1,
});

const rules = reactive({
  title: [{ required: true, message: "请输入通知公告标题", trigger: "blur" }],
  type: [{ required: true, message: "请输入类型", trigger: "blur" }],
  content: [{ required: true, message: "清输入内容", trigger: "blur" }],
});

// 选中的配置
interface CheckedNotice {
  id?: string;
  name?: string;
}
const checkedNotice = ref<CheckedNotice>({});
const assignPermDialogVisible = ref(false);

const permKeywords = ref("");
const isExpanded = ref(true);

const parentChildLinked = ref(true);

function resetFormData() {
  Object.assign(formData, {
    id: undefined,
    title: undefined,
    type: undefined,
    content: undefined,
    orderNum: 1,
  });
}

// 查询
function handleQuery() {
  loading.value = true;
  NoticeAPI.getPage(queryParams)
    .then((data) => {
      noticeList.value = data.items;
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

// 打开配置弹窗
async function handleOpenDialog(noticeId?: string) {
  resetFormData();
  if (noticeId) {
    dialog.title = "修改通知";
    const data = await NoticeAPI.getFormData(noticeId);
    Object.assign(formData, data);
  } else {
    dialog.title = "新增通知";
  }

  dialog.visible = true;
}

// 提交配置表单
function handleSubmit() {
  noticeFormRef.value.validate((valid: any) => {
    if (valid) {
      loading.value = true;
      const noticeId = formData.id;
      if (noticeId) {
        NoticeAPI.update(noticeId, formData)
          .then(() => {
            ElMessage.success("修改成功");
            handleCloseDialog();
            handleResetQuery();
          })
          .finally(() => (loading.value = false));
      } else {
        NoticeAPI.create(formData)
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

  noticeFormRef.value.resetFields();
  noticeFormRef.value.clearValidate();

  resetFormData();
}

// 删除配置
function handleDelete(noticeId?: string) {
  const noticeIds = noticeId ? [noticeId] : ids.value;
  if (noticeIds.length === 0) {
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
      NoticeAPI.deleteByIds(noticeIds.join(","))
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
