<template>
  <div class="oauth-actions">
    <el-button
      size="large"
      class="submit-button"
      :loading="loadingProvider === 'wechat'"
      @click="emit('start-oauth', 'wechat')"
    >
      微信登录
    </el-button>
    <el-button
      size="large"
      class="submit-button"
      :loading="loadingProvider === 'github'"
      @click="emit('start-oauth', 'github')"
    >
      GitHub 登录
    </el-button>
    <el-alert
      v-if="pendingBinding.ticket"
      type="warning"
      show-icon
      :closable="false"
      title="该第三方尚未绑定系统账号，请先注册后自动绑定。"
    />
  </div>
</template>

<script setup lang="ts">
import type { ExternalProvider } from "@/composables";
import type { PendingExternalBinding } from "../types";

defineProps<{
  loadingProvider: ExternalProvider | "";
  pendingBinding: PendingExternalBinding;
}>();

const emit = defineEmits<{
  (event: "start-oauth", provider: ExternalProvider): void;
}>();
</script>
