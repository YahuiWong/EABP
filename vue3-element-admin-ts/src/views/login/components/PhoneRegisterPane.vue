<template>
  <el-form :model="model" :rules="rules" class="login-form" ref="formRef">
    <el-form-item prop="userName">
      <el-input v-model="model.userName" placeholder="用户名" size="large" />
    </el-form-item>
    <el-form-item prop="phoneRaw">
      <el-input v-model="model.phoneRaw" placeholder="手机号" size="large" />
    </el-form-item>
    <el-form-item prop="smsCode">
      <div class="captcha-row">
        <el-input v-model="model.smsCode" placeholder="短信验证码" size="large" />
        <el-button :disabled="countdown > 0" @click="emit('send-code', formRef)">
          {{ countdown > 0 ? `${countdown}s` : "发送验证码" }}
        </el-button>
      </div>
    </el-form-item>
    <el-form-item prop="imageCode">
      <div class="captcha-row">
        <el-input v-model="model.imageCode" placeholder="图形验证码" size="large" />
        <img
          :src="captchaBase64"
          width="120"
          height="40"
          style="width: 120px; height: 40px; max-width: none"
          class="cursor-pointer"
          alt=""
          @click="emit('refresh-captcha')"
        />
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
import type { ExternalProvider } from "@/composables";
import type { FormInstance, FormRules } from "element-plus";
import RegisterOauthBindingPanel from "./RegisterOauthBindingPanel.vue";
import type { PendingExternalBinding, PhoneRegisterFormData } from "../types";

defineProps<{
  model: PhoneRegisterFormData;
  rules: FormRules<PhoneRegisterFormData>;
  countdown: number;
  loading: boolean;
  captchaBase64: string;
  pendingBinding: PendingExternalBinding;
}>();

const emit = defineEmits<{
  (event: "clear-binding"): void;
  (event: "refresh-captcha"): void;
  (event: "send-code", formRef: FormInstance | undefined): void;
  (event: "start-oauth", provider: ExternalProvider): void;
  (event: "submit", formRef: FormInstance | undefined): void;
}>();

const formRef = ref<FormInstance>();
</script>
