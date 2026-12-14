<template>
  <el-form :model="model" :rules="rules" class="login-form" ref="formRef">
    <el-form-item prop="userName">
      <el-input v-model="model.userName" placeholder="用户名" size="large" />
    </el-form-item>
    <el-form-item prop="email">
      <el-input v-model="model.email" placeholder="邮箱" size="large" />
    </el-form-item>
    <el-form-item prop="emailCode">
      <div class="captcha-row">
        <el-input v-model="model.emailCode" placeholder="邮箱验证码" size="large" />
        <el-button :disabled="countdown > 0" @click="emit('send-code', formRef)">
          {{ countdown > 0 ? `${countdown}s` : "发送验证码" }}
        </el-button>
      </div>
    </el-form-item>
    <el-form-item prop="password">
      <el-input v-model="model.password" type="password" placeholder="密码(至少6位)" size="large" />
    </el-form-item>
    <el-form-item prop="confirmPassword">
      <el-input
        v-model="model.confirmPassword"
        type="password"
        placeholder="确认密码"
        size="large"
      />
    </el-form-item>
    <RegisterOauthBindingPanel
      :pending-binding="pendingBinding"
      @start-oauth="emit('start-oauth', $event)"
      @clear-binding="emit('clear-binding')"
    />
    <el-form-item>
      <el-button
        size="large"
        class="submit-button"
        :loading="loading"
        @click="emit('submit', formRef)"
      >
        注册
      </el-button>
    </el-form-item>
  </el-form>
</template>

<script setup lang="ts">
import type { FormInstance, FormRules } from "element-plus";
import RegisterOauthBindingPanel from "./RegisterOauthBindingPanel.vue";
import type { EmailRegisterFormData, PendingExternalBinding } from "../types";
import type { ExternalProvider } from "@/composables";

defineProps<{
  model: EmailRegisterFormData;
  rules: FormRules<EmailRegisterFormData>;
  countdown: number;
  loading: boolean;
  pendingBinding: PendingExternalBinding;
}>();

const emit = defineEmits<{
  (event: "clear-binding"): void;
  (event: "send-code", formRef: FormInstance | undefined): void;
  (event: "start-oauth", provider: ExternalProvider): void;
  (event: "submit", formRef: FormInstance | undefined): void;
}>();

const formRef = ref<FormInstance>();
</script>
