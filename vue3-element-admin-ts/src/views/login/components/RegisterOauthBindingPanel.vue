<template>
  <el-divider content-position="left">可选：注册时绑定第三方</el-divider>
  <el-alert
    v-if="pendingBinding.ticket"
    type="success"
    show-icon
    :closable="false"
    :title="bindingTitle"
  />
  <div class="oauth-actions register-oauth-actions">
    <el-button size="small" @click="emit('start-oauth', 'wechat')">微信授权后绑定</el-button>
    <el-button size="small" @click="emit('start-oauth', 'github')">GitHub 授权后绑定</el-button>
    <el-button
      v-if="pendingBinding.ticket"
      size="small"
      type="danger"
      plain
      @click="emit('clear-binding')"
    >
      清除绑定
    </el-button>
  </div>
</template>

<script setup lang="ts">
import { computed } from "vue";
import type { ExternalProvider } from "@/composables";
import type { PendingExternalBinding } from "../types";

const props = defineProps<{
  pendingBinding: PendingExternalBinding;
}>();

const emit = defineEmits<{
  (event: "start-oauth", provider: ExternalProvider): void;
  (event: "clear-binding"): void;
}>();

const bindingTitle = computed(() => {
  const providerName = props.pendingBinding.provider === "wechat" ? "微信" : "GitHub";
  return `已暂存${providerName}绑定：${
    props.pendingBinding.displayName || props.pendingBinding.providerUserId
  }`;
});
</script>
