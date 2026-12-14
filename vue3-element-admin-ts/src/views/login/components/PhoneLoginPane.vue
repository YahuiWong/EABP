<template>
  <el-form :model="model" :rules="rules" class="login-form" ref="formRef">
    <el-form-item prop="phone">
      <el-input v-model="model.phone" placeholder="手机号" size="large" />
    </el-form-item>
    <el-form-item>
      <el-radio-group :model-value="mode" size="large" @update:model-value="handleModeChange">
        <el-radio-button label="password">密码登录</el-radio-button>
        <el-radio-button label="code">验证码登录</el-radio-button>
      </el-radio-group>
    </el-form-item>
    <el-form-item v-if="mode === 'password'" prop="password">
      <el-input v-model="model.password" type="password" placeholder="登录密码" size="large" />
    </el-form-item>
    <el-form-item v-else prop="smsCode">
      <div class="captcha-row">
        <el-input v-model="model.smsCode" placeholder="短信验证码" size="large" />
        <el-button :disabled="countdown > 0" @click="emit('send-code', formRef)">
          {{ countdown > 0 ? `${countdown}s` : "发送验证码" }}
        </el-button>
      </div>
    </el-form-item>
    <el-form-item v-if="mode === 'code'" prop="imageCode">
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
    <el-form-item>
      <el-button
        size="large"
        class="submit-button"
        :loading="loading"
        @click="emit('submit', formRef)"
      >
        登录
      </el-button>
    </el-form-item>
  </el-form>
</template>

<script setup lang="ts">
import type { FormInstance, FormRules } from "element-plus";
import type { PhoneLoginFormData, PhoneLoginMode } from "../types";

defineProps<{
  model: PhoneLoginFormData;
  rules: FormRules<PhoneLoginFormData>;
  mode: PhoneLoginMode;
  countdown: number;
  loading: boolean;
  captchaBase64: string;
}>();

const emit = defineEmits<{
  (event: "refresh-captcha"): void;
  (event: "send-code", formRef: FormInstance | undefined): void;
  (event: "submit", formRef: FormInstance | undefined): void;
  (event: "update:mode", mode: PhoneLoginMode): void;
}>();

const formRef = ref<FormInstance>();

function handleModeChange(mode: string | number | boolean) {
  emit("update:mode", mode as PhoneLoginMode);
}
</script>
