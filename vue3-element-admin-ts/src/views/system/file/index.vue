<template>
  <div class="app-container">
    <div class="search-bar">
      <el-input
        v-model="queryForm.keyword"
        placeholder="文件名关键字"
        clearable
        style="width: 240px"
      />
      <el-button type="primary" icon="search" @click="loadData">查询</el-button>
      <el-button icon="refresh" @click="resetQuery">重置</el-button>
      <el-input
        :model-value="selectedFileName"
        placeholder="请选择文件"
        readonly
        style="width: 260px"
      />
      <el-button @click="triggerFileSelect">选择文件</el-button>
      <el-button type="success" :disabled="!selectedFile" @click="submitUpload">上传</el-button>
      <input ref="fileInputRef" type="file" class="hidden" @change="handleFileChange" />
    </div>

    <el-card shadow="never">
      <el-table v-loading="loading" :data="rows" border>
        <el-table-column prop="fileName" label="文件名" min-width="220" />
        <el-table-column label="大小" width="120">
          <template #default="scope">{{ formatFileSize(scope.row.fileSize) }}</template>
        </el-table-column>
        <el-table-column prop="creationTime" label="创建时间" min-width="180" />
        <el-table-column label="操作" width="180" fixed="right">
          <template #default="scope">
            <el-button type="primary" link size="small" @click="downloadFile(scope.row)"
              >下载</el-button
            >
            <el-button type="danger" link size="small" @click="removeFile(scope.row)"
              >删除</el-button
            >
          </template>
        </el-table-column>
      </el-table>
    </el-card>
  </div>
</template>

<script setup lang="ts">
import FileAPI, { type FileListItem } from "@/api/file.api";

defineOptions({
  name: "FileManagement",
  inheritAttrs: false,
});

const loading = ref(false);
const rows = ref<FileListItem[]>([]);
const fileInputRef = ref<HTMLInputElement>();
const selectedFile = ref<File | null>(null);
const selectedFileName = ref("");

const queryForm = reactive({
  keyword: "",
  skipCount: 0,
  maxResultCount: 20,
});

async function loadData() {
  loading.value = true;
  try {
    const data = await FileAPI.getList({ ...queryForm });
    rows.value = data.items;
  } finally {
    loading.value = false;
  }
}

function resetQuery() {
  queryForm.keyword = "";
  queryForm.skipCount = 0;
  loadData();
}

function triggerFileSelect() {
  fileInputRef.value?.click();
}

function handleFileChange(event: Event) {
  const target = event.target as HTMLInputElement;
  const file = target.files?.[0] ?? null;
  selectedFile.value = file;
  selectedFileName.value = file?.name ?? "";
}

async function submitUpload() {
  if (!selectedFile.value) {
    ElMessage.warning("请先选择文件");
    return;
  }

  await FileAPI.uploadFile(selectedFile.value);
  ElMessage.success("上传成功");
  selectedFile.value = null;
  selectedFileName.value = "";
  if (fileInputRef.value) {
    fileInputRef.value.value = "";
  }
  await loadData();
}

async function downloadFile(row: FileListItem) {
  await FileAPI.download(row.filePath, row.fileName);
}

async function removeFile(row: FileListItem) {
  await ElMessageBox.confirm(`确认删除文件 ${row.fileName} 吗？`, "提示", {
    type: "warning",
  });
  await FileAPI.deleteById(row.id);
  ElMessage.success("删除成功");
  await loadData();
}

function formatFileSize(sizeInKb: number) {
  if (sizeInKb >= 1024) {
    return `${(sizeInKb / 1024).toFixed(2)} MB`;
  }

  return `${sizeInKb.toFixed(2)} KB`;
}

onMounted(() => {
  loadData();
});
</script>
