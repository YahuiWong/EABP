<template>
  <el-form :model="model" :rules="rules" class="login-form" ref="formRef">
    <el-form-item prop="username">
      <el-input v-model="model.username" placeholder="用户名/邮箱" size="large" />
    </el-form-item>
    <el-form-item prop="password">
      <el-input v-model="model.password" type="password" placeholder="密码" size="large" />
    </el-form-item>
    <el-form-item prop="code">
      <div class="captcha-row">
        <el-input v-model="model.code" placeholder="图形验证码" size="large" />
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
import type { LoginData } from "@/api/auth/types";
import type { FormInstance, FormRules } from "element-plus";

defineProps<{
  model: LoginData;
  rules: FormRules<LoginData>;
  loading: boolean;
  captchaBase64: string;
}>();

const emit = defineEmits<{
  (event: "refresh-captcha"): void;
  (event: "submit", formRef: FormInstance | undefined): void;
}>();

const formRef = ref<FormInstance>();
</script>
