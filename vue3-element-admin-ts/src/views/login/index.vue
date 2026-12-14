<template>
  <div class="login-container">
    <div class="login-card">
      <h2 class="title">欢迎登录</h2>
      <el-tabs v-model="activeTab" stretch>
        <el-tab-pane label="账号登录" name="login">
          <AccountLoginPane
            :model="loginData"
            :rules="loginRules"
            :loading="loginLoading"
            :captcha-base64="captchaBase64"
            @refresh-captcha="getCaptcha"
            @submit="handleAccountLogin"
          />
        </el-tab-pane>

        <el-tab-pane label="手机登录" name="phone-login">
          <PhoneLoginPane
            :model="phoneLoginData"
            :rules="phoneLoginRules"
            :mode="phoneLoginMode"
            :countdown="phoneLoginCountdown"
            :loading="phoneLoginLoading"
            :captcha-base64="captchaBase64"
            @refresh-captcha="getCaptcha"
            @send-code="handleSendPhoneLoginCode"
            @submit="handlePhoneLogin"
            @update:mode="phoneLoginMode = $event"
          />
        </el-tab-pane>

        <el-tab-pane label="第三方登录" name="external-login">
          <ExternalLoginPane
            :loading-provider="externalLoginLoadingProvider"
            :pending-binding="pendingExternalBinding"
            @start-oauth="startExternalOauth($event, 'login')"
          />
        </el-tab-pane>

        <el-tab-pane label="邮箱注册" name="email-register">
          <EmailRegisterPane
            :model="emailRegisterData"
            :rules="emailRegisterRules"
            :countdown="emailRegisterCountdown"
            :loading="emailRegisterLoading"
            :pending-binding="pendingExternalBinding"
            @clear-binding="clearPendingBinding"
            @send-code="handleSendEmailRegisterCode"
            @start-oauth="startExternalOauth($event, 'login')"
            @submit="handleEmailRegister"
          />
        </el-tab-pane>

        <el-tab-pane label="手机注册" name="phone-register">
          <PhoneRegisterPane
            :model="phoneRegisterData"
            :rules="phoneRegisterRules"
            :countdown="phoneRegisterCountdown"
            :loading="phoneRegisterLoading"
            :captcha-base64="captchaBase64"
            :pending-binding="pendingExternalBinding"
            @clear-binding="clearPendingBinding"
            @refresh-captcha="getCaptcha"
            @send-code="handleSendPhoneRegisterCode"
            @start-oauth="startExternalOauth($event, 'login')"
            @submit="handlePhoneRegister"
          />
        </el-tab-pane>
      </el-tabs>
    </div>
  </div>
</template>

<script setup lang="ts">
import AccountLoginPane from "./components/AccountLoginPane.vue";
import EmailRegisterPane from "./components/EmailRegisterPane.vue";
import ExternalLoginPane from "./components/ExternalLoginPane.vue";
import PhoneLoginPane from "./components/PhoneLoginPane.vue";
import PhoneRegisterPane from "./components/PhoneRegisterPane.vue";
import { useAuthPageFlow } from "./useAuthPageFlow";

const {
  activeTab,
  captchaBase64,
  clearPendingBinding,
  emailRegisterCountdown,
  emailRegisterData,
  emailRegisterLoading,
  emailRegisterRules,
  externalLoginLoadingProvider,
  getCaptcha,
  handleAccountLogin,
  handleEmailRegister,
  handlePhoneLogin,
  handlePhoneRegister,
  handleSendEmailRegisterCode,
  handleSendPhoneLoginCode,
  handleSendPhoneRegisterCode,
  loginData,
  loginLoading,
  loginRules,
  pendingExternalBinding,
  phoneLoginCountdown,
  phoneLoginData,
  phoneLoginLoading,
  phoneLoginMode,
  phoneLoginRules,
  phoneRegisterCountdown,
  phoneRegisterData,
  phoneRegisterLoading,
  phoneRegisterRules,
  startExternalOauth,
} = useAuthPageFlow();
</script>

<style scoped>
.login-container {
  height: 100vh;
  display: flex;
  justify-content: center;
  align-items: center;
  background: linear-gradient(135deg, #0f2027, #203a43, #2c5364);
  font-family: "Segoe UI", Tahoma, Geneva, Verdana, sans-serif;
}

.login-card {
  background: rgba(255, 255, 255, 0.1);
  backdrop-filter: blur(12px);
  border-radius: 20px;
  padding: 30px;
  width: 460px;
  box-shadow: 0 8px 32px 0 rgba(31, 38, 135, 0.37);
  color: #fff;
}

.title {
  text-align: center;
  margin-bottom: 20px;
  font-size: 28px;
  font-weight: 600;
  color: #ffffff;
}

:deep(.captcha-row) {
  display: flex;
  gap: 10px;
  width: 100%;
}

:deep(.oauth-actions) {
  display: flex;
  flex-direction: column;
  gap: 12px;
}

:deep(.register-oauth-actions) {
  margin-bottom: 12px;
}

:deep(.login-form .el-input) {
  background-color: rgba(255, 255, 255, 0.1);
  border: none;
  color: white;
}

:deep(.login-form .el-input__wrapper) {
  background-color: rgba(255, 255, 255, 0.1);
  border-radius: 12px;
  color: white;
}

:deep(.login-form .el-input__inner) {
  color: white;
}

:deep(.submit-button) {
  width: 100%;
  background: linear-gradient(45deg, #00c6ff, #0072ff);
  border: none;
  border-radius: 12px;
  font-weight: bold;
  transition: 0.3s;
}

:deep(.submit-button:hover) {
  background: linear-gradient(45deg, #0072ff, #00c6ff);
}
</style>
