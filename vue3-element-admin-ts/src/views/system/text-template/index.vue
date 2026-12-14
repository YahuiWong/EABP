<template>
  <div class="app-container">
    <el-tabs v-model="activeTab">
      <el-tab-pane label="模板定义" name="definitions">
        <div class="mb-4 flex gap-2">
          <el-input v-model="definitionKeyword" placeholder="名称/显示名" clearable style="width: 260px" />
          <el-button type="primary" icon="search" @click="loadDefinitions">查询</el-button>
          <el-button type="success" icon="plus" @click="openDefinitionDialog()">新增定义</el-button>
        </div>

        <el-table v-loading="definitionLoading" :data="definitions" border>
          <el-table-column prop="name" label="Name" min-width="180" />
          <el-table-column prop="displayName" label="显示名" min-width="160" />
          <el-table-column prop="defaultCultureName" label="默认文化" width="120" />
          <el-table-column label="Layout" width="100">
            <template #default="scope">
              <el-tag :type="scope.row.isLayout ? 'warning' : 'info'">{{ scope.row.isLayout ? "是" : "否" }}</el-tag>
            </template>
          </el-table-column>
          <el-table-column prop="description" label="描述" min-width="220" />
          <el-table-column label="允许变量" min-width="180">
            <template #default="scope">{{ scope.row.allowedVariables?.join(", ") }}</template>
          </el-table-column>
          <el-table-column label="操作" width="180" fixed="right">
            <template #default="scope">
              <el-button type="primary" link size="small" @click="openDefinitionDialog(scope.row)">编辑</el-button>
              <el-button type="danger" link size="small" @click="deleteDefinition(scope.row)">删除</el-button>
            </template>
          </el-table-column>
        </el-table>
      </el-tab-pane>

      <el-tab-pane label="模板内容" name="contents">
        <div class="mb-4 flex gap-2">
          <el-select v-model="contentTemplateName" placeholder="选择模板定义" clearable filterable style="width: 320px" @change="loadContents">
            <el-option v-for="item in definitions" :key="item.name" :label="`${item.displayName} (${item.name})`" :value="item.name" />
          </el-select>
          <el-button type="primary" icon="refresh" @click="loadContents">刷新</el-button>
          <el-button type="success" icon="plus" :disabled="!contentTemplateName" @click="openContentDialog()">新增内容</el-button>
        </div>

        <el-table v-loading="contentLoading" :data="contents" border>
          <el-table-column prop="templateName" label="Template" min-width="180" />
          <el-table-column prop="cultureName" label="Culture" width="120" />
          <el-table-column prop="content" label="内容" min-width="260" show-overflow-tooltip />
          <el-table-column label="Inline" width="90">
            <template #default="scope">
              <el-tag :type="scope.row.isInlineLocalized ? 'success' : 'info'">{{ scope.row.isInlineLocalized ? "是" : "否" }}</el-tag>
            </template>
          </el-table-column>
          <el-table-column label="操作" width="180" fixed="right">
            <template #default="scope">
              <el-button type="primary" link size="small" @click="openContentDialog(scope.row)">编辑</el-button>
              <el-button type="danger" link size="small" @click="deleteContent(scope.row)">删除</el-button>
            </template>
          </el-table-column>
        </el-table>
      </el-tab-pane>

      <el-tab-pane label="模板渲染" name="render">
        <el-card shadow="never">
          <el-form :model="renderForm" label-width="120px">
            <el-form-item label="模板名">
              <el-select v-model="renderForm.templateName" placeholder="选择模板" filterable style="width: 360px">
                <el-option v-for="item in definitions" :key="item.name" :label="`${item.displayName} (${item.name})`" :value="item.name" />
              </el-select>
            </el-form-item>
            <el-form-item label="文化">
              <el-input v-model="renderForm.cultureName" style="width: 200px" placeholder="如 zh-Hans / en" />
            </el-form-item>
            <el-form-item label="模型(JSON)">
              <el-input v-model="renderModelJson" type="textarea" :rows="5" placeholder='{"Name":"Sample"}' />
            </el-form-item>
            <el-form-item>
              <el-button type="primary" @click="renderTemplate">渲染</el-button>
            </el-form-item>
          </el-form>

          <el-alert v-if="renderResult" :title="`渲染完成（culture=${renderResult.cultureName}, fallback=${renderResult.isFallback}）`" type="success" :closable="false" />
          <el-input v-if="renderResult" class="mt-3" :model-value="renderResult.content" type="textarea" :rows="8" readonly />
        </el-card>
      </el-tab-pane>
    </el-tabs>

    <el-dialog v-model="definitionDialog.visible" :title="definitionDialog.title" width="620px" @close="resetDefinitionForm">
      <el-form ref="definitionFormRef" :model="definitionForm" :rules="definitionRules" label-width="120px">
        <el-form-item label="Name" prop="name"><el-input v-model="definitionForm.name" :disabled="!!definitionForm.id" /></el-form-item>
        <el-form-item label="显示名" prop="displayName"><el-input v-model="definitionForm.displayName" /></el-form-item>
        <el-form-item label="默认文化"><el-input v-model="definitionForm.defaultCultureName" /></el-form-item>
        <el-form-item label="Layout定义"><el-switch v-model="definitionForm.isLayout" /></el-form-item>
        <el-form-item label="Layout"><el-input v-model="definitionForm.layout" /></el-form-item>
        <el-form-item label="允许变量"><el-input v-model="definitionAllowedVariables" placeholder="逗号分隔，空表示不限制" /></el-form-item>
        <el-form-item label="描述"><el-input v-model="definitionForm.description" type="textarea" :rows="2" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button type="primary" @click="submitDefinition">保存</el-button>
        <el-button @click="resetDefinitionForm">取消</el-button>
      </template>
    </el-dialog>

    <el-dialog v-model="contentDialog.visible" :title="contentDialog.title" width="700px" @close="resetContentForm">
      <el-form ref="contentFormRef" :model="contentForm" :rules="contentRules" label-width="120px">
        <el-form-item label="Template" prop="templateName"><el-input v-model="contentForm.templateName" :disabled="!!contentForm.id" /></el-form-item>
        <el-form-item label="Culture" prop="cultureName"><el-input v-model="contentForm.cultureName" :disabled="!!contentForm.id" /></el-form-item>
        <el-form-item label="Inline"><el-switch v-model="contentForm.isInlineLocalized" /></el-form-item>
        <el-form-item label="内容" prop="content"><el-input v-model="contentForm.content" type="textarea" :rows="8" /></el-form-item>
      </el-form>
      <template #footer>
        <el-button type="primary" @click="submitContent">保存</el-button>
        <el-button @click="resetContentForm">取消</el-button>
      </template>
    </el-dialog>
  </div>
</template>

<script setup lang="ts">
import TextTemplateAPI, {
  type RenderedTextTemplateVO,
  type TextTemplateContentVO,
  type TextTemplateDefinitionVO,
  type UpsertTextTemplateContentForm,
  type UpsertTextTemplateDefinitionForm,
} from "@/api/system/text-template.api";

defineOptions({
  name: "TextTemplateManagement",
  inheritAttrs: false,
});

const activeTab = ref("definitions");

const definitionLoading = ref(false);
const contentLoading = ref(false);

const definitionKeyword = ref("");
const contentTemplateName = ref("");

const definitions = ref<TextTemplateDefinitionVO[]>([]);
const contents = ref<TextTemplateContentVO[]>([]);
const renderResult = ref<RenderedTextTemplateVO>();

const definitionDialog = reactive({ visible: false, title: "新增定义" });
const contentDialog = reactive({ visible: false, title: "新增内容" });

const definitionFormRef = ref();
const contentFormRef = ref();

const definitionForm = reactive<UpsertTextTemplateDefinitionForm>({
  name: "",
  displayName: "",
  description: "",
  isLayout: false,
  layout: "",
  allowedVariables: [],
  defaultCultureName: "zh-Hans",
});

const contentForm = reactive<UpsertTextTemplateContentForm>({
  templateName: "",
  cultureName: "zh-Hans",
  content: "",
  isInlineLocalized: false,
});

const renderForm = reactive({
  templateName: "",
  cultureName: "",
});
const renderModelJson = ref('{"Name":"Sample"}');
const definitionAllowedVariables = ref("");

const definitionRules = reactive({
  name: [{ required: true, message: "请输入 Name", trigger: "blur" }],
  displayName: [{ required: true, message: "请输入显示名", trigger: "blur" }],
});

const contentRules = reactive({
  templateName: [{ required: true, message: "请输入 Template", trigger: "blur" }],
  cultureName: [{ required: true, message: "请输入 Culture", trigger: "blur" }],
  content: [{ required: true, message: "请输入内容", trigger: "blur" }],
});

async function loadDefinitions() {
  definitionLoading.value = true;
  try {
    definitions.value = await TextTemplateAPI.getDefinitions(definitionKeyword.value || undefined);
  } finally {
    definitionLoading.value = false;
  }
}

async function loadContents() {
  contentLoading.value = true;
  try {
    contents.value = await TextTemplateAPI.getContents(contentTemplateName.value || undefined);
  } finally {
    contentLoading.value = false;
  }
}

function openDefinitionDialog(row?: TextTemplateDefinitionVO) {
  definitionDialog.visible = true;
  if (!row) {
    definitionDialog.title = "新增定义";
    Object.assign(definitionForm, {
      id: undefined,
      name: "",
      displayName: "",
      description: "",
      isLayout: false,
      layout: "",
      allowedVariables: [],
      defaultCultureName: "zh-Hans",
    });
    definitionAllowedVariables.value = "";
    return;
  }

  definitionDialog.title = "编辑定义";
  Object.assign(definitionForm, row);
  definitionAllowedVariables.value = row.allowedVariables?.join(",") || "";
}

async function submitDefinition() {
  await definitionFormRef.value.validate();
  await TextTemplateAPI.upsertDefinition({
    ...definitionForm,
    allowedVariables: definitionAllowedVariables.value
      .split(",")
      .map((x) => x.trim())
      .filter((x) => !!x),
  });
  ElMessage.success("保存成功");
  resetDefinitionForm();
  await loadDefinitions();
}

async function deleteDefinition(row: TextTemplateDefinitionVO) {
  await TextTemplateAPI.deleteDefinition(row.id);
  ElMessage.success("删除成功");
  await loadDefinitions();
  await loadContents();
}

function resetDefinitionForm() {
  definitionDialog.visible = false;
  definitionFormRef.value?.clearValidate();
}

function openContentDialog(row?: TextTemplateContentVO) {
  contentDialog.visible = true;
  if (!row) {
    contentDialog.title = "新增内容";
    Object.assign(contentForm, {
      id: undefined,
      templateName: contentTemplateName.value || "",
      cultureName: "zh-Hans",
      content: "",
      isInlineLocalized: false,
    });
    return;
  }

  contentDialog.title = "编辑内容";
  Object.assign(contentForm, row);
}

async function submitContent() {
  await contentFormRef.value.validate();
  await TextTemplateAPI.upsertContent({ ...contentForm });
  ElMessage.success("保存成功");
  resetContentForm();
  await loadContents();
}

async function deleteContent(row: TextTemplateContentVO) {
  await TextTemplateAPI.deleteContent(row.id);
  ElMessage.success("删除成功");
  await loadContents();
}

function resetContentForm() {
  contentDialog.visible = false;
  contentFormRef.value?.clearValidate();
}

async function renderTemplate() {
  if (!renderForm.templateName) {
    ElMessage.warning("请选择模板定义");
    return;
  }

  let model: Record<string, string> | undefined;
  if (renderModelJson.value.trim()) {
    try {
      model = JSON.parse(renderModelJson.value);
    } catch {
      ElMessage.error("模型 JSON 格式错误");
      return;
    }
  }

  renderResult.value = await TextTemplateAPI.render({
    templateName: renderForm.templateName,
    cultureName: renderForm.cultureName || undefined,
    model,
  });
}

onMounted(async () => {
  await loadDefinitions();
  if (definitions.value.length > 0) {
    contentTemplateName.value = definitions.value[0].name;
    renderForm.templateName = definitions.value[0].name;
    await loadContents();
  }
});
</script>
