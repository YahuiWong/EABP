<template>
  <div class="cms-rich-editor">
    <div class="cms-rich-editor__toolbar">
      <el-button-group>
        <el-button size="small" @click="exec('bold')">加粗</el-button>
        <el-button size="small" @click="exec('italic')">斜体</el-button>
        <el-button size="small" @click="exec('underline')">下划线</el-button>
        <el-button size="small" @click="exec('insertUnorderedList')">无序列表</el-button>
        <el-button size="small" @click="exec('insertOrderedList')">有序列表</el-button>
        <el-button size="small" @click="insertLink">链接</el-button>
      </el-button-group>
    </div>
    <div
      ref="editableRef"
      class="cms-rich-editor__canvas"
      contenteditable="true"
      @input="handleEditableInput"
      @blur="syncSourceFromCanvas"
    ></div>
    <el-input
      v-model="sourceHtml"
      type="textarea"
      :rows="6"
      placeholder="请输入 HTML 内容"
      @input="syncCanvasFromSource"
    />
  </div>
</template>

<script setup lang="ts">
import { nextTick, ref, watch } from "vue";

const props = defineProps({
  modelValue: {
    type: String,
    default: "",
  },
});

const emit = defineEmits<{
  (e: "update:modelValue", value: string): void;
}>();

const editableRef = ref<HTMLDivElement>();
const sourceHtml = ref(props.modelValue);

watch(
  () => props.modelValue,
  (value) => {
    const normalized = value ?? "";
    if (normalized === sourceHtml.value) {
      return;
    }
    sourceHtml.value = normalized;
    syncCanvasFromSource();
  },
  { immediate: true }
);

function updateValue(value: string) {
  sourceHtml.value = value;
  emit("update:modelValue", value);
}

function syncCanvasFromSource() {
  nextTick(() => {
    if (editableRef.value && editableRef.value.innerHTML !== sourceHtml.value) {
      editableRef.value.innerHTML = sourceHtml.value;
    }
  });
  emit("update:modelValue", sourceHtml.value);
}

function syncSourceFromCanvas() {
  const html = editableRef.value?.innerHTML ?? "";
  updateValue(html);
}

function handleEditableInput() {
  syncSourceFromCanvas();
}

function exec(command: string) {
  editableRef.value?.focus();
  document.execCommand(command);
  syncSourceFromCanvas();
}

function insertLink() {
  const link = window.prompt("请输入链接地址", "https://");
  if (!link) {
    return;
  }

  editableRef.value?.focus();
  document.execCommand("createLink", false, link);
  syncSourceFromCanvas();
}
</script>

<style scoped>
.cms-rich-editor {
  display: flex;
  flex-direction: column;
  gap: 12px;
  width: 100%;
}

.cms-rich-editor__toolbar {
  display: flex;
  justify-content: flex-start;
}

.cms-rich-editor__canvas {
  min-height: 180px;
  padding: 12px;
  border: 1px solid var(--el-border-color);
  border-radius: 8px;
  background: var(--el-fill-color-blank);
  line-height: 1.7;
  overflow: auto;
}

.cms-rich-editor__canvas:focus {
  outline: none;
  border-color: var(--el-color-primary);
  box-shadow: 0 0 0 1px var(--el-color-primary-light-7);
}
</style>
