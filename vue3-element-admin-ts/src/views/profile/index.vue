<template>
  <div class="profile-container">
    <el-row :gutter="20">
      <el-col :span="8">
        <el-card class="user-card">
          <div class="user-info">
            <div class="avatar-wrapper">
              <el-avatar :src="userProfile.avatar" :size="100" />
              <el-button
                type="info"
                class="avatar-edit-btn"
                circle
                :icon="Camera"
                size="small"
                @click="triggerFileUpload"
              />
              <input
                ref="fileInput"
                type="file"
                accept="image/*"
                style="display: none"
                @change="handleFileChange"
              />
            </div>
            <div class="user-name">
              <span class="nickname">{{ userProfile.nickname }}</span>
              <el-icon class="edit-icon" @click="handleOpenDialog(DialogType.ACCOUNT)">
                <Edit />
              </el-icon>
            </div>
            <div class="user-role">{{ userProfile.roleNames }}</div>
          </div>
          <el-divider />
          <div class="user-stats">
            <div class="stat-item">
              <div class="stat-value">0</div>
              <div class="stat-label">待办</div>
            </div>
            <div class="stat-item">
              <div class="stat-value">0</div>
              <div class="stat-label">消息</div>
            </div>
            <div class="stat-item">
              <div class="stat-value">0</div>
              <div class="stat-label">通知</div>
            </div>
          </div>
        </el-card>
      </el-col>

      <el-col :span="16">
        <el-card class="info-card">
          <template #header>
            <div class="card-header">
              <span>账号信息</span>
            </div>
          </template>
          <el-descriptions :column="1" border>
            <el-descriptions-item label="用户名">
              {{ userProfile.userName }}
              <DictLabel v-model="userProfile.gender" code="sys_user_sex" />
            </el-descriptions-item>
            <el-descriptions-item label="手机号码">
              {{ userProfile.mobile || "未绑定" }}
            </el-descriptions-item>
            <el-descriptions-item label="邮箱">
              {{ userProfile.email || "未绑定" }}
            </el-descriptions-item>
            <el-descriptions-item label="部门">
              {{ userProfile.deptName || "-" }}
            </el-descriptions-item>
            <el-descriptions-item label="创建时间">
              {{ userProfile.createTime || "-" }}
            </el-descriptions-item>
          </el-descriptions>
        </el-card>

        <el-card class="security-card">
          <template #header>
            <div class="card-header">
              <span>安全设置</span>
            </div>
          </template>
          <div v-for="item in securityItems" :key="item.key" class="security-item">
            <div class="security-info">
              <div class="security-header">
                <div class="security-title">{{ item.title }}</div>
                <el-tag size="small" effect="light" :type="item.statusTagType">
                  {{ item.statusText }}
                </el-tag>
              </div>
              <div class="security-desc">
                {{ item.description }}
              </div>
            </div>
            <div class="security-actions">
              <el-button type="primary" link @click="handlePrimarySecurityAction(item.key)">
                {{ item.primaryActionLabel }}
              </el-button>
              <el-button
                v-if="item.secondaryActionLabel"
                type="danger"
                link
                @click="handleSecondarySecurityAction(item.key)"
              >
                {{ item.secondaryActionLabel }}
              </el-button>
            </div>
          </div>
        </el-card>
      </el-col>
    </el-row>

    <el-dialog
      v-model="dialog.visible"
      :title="dialog.title"
      :width="500"
      destroy-on-close
      @closed="handleDialogClosed"
    >
      <el-form
        v-if="dialog.type === DialogType.ACCOUNT"
        ref="userProfileFormRef"
        :model="userProfileForm"
        :label-width="100"
      >
        <el-form-item label="昵称">
          <el-input v-model="userProfileForm.nickname" />
        </el-form-item>
        <el-form-item label="性别">
          <Dict v-model="userProfileForm.gender" code="sys_user_sex" />
        </el-form-item>
      </el-form>

      <el-form
        v-else-if="dialog.type === DialogType.PASSWORD"
        ref="passwordChangeFormRef"
        :model="passwordChangeForm"
        :rules="passwordChangeRules"
        :label-width="100"
      >
        <el-form-item label="原密码" prop="oldPassword">
          <el-input v-model="passwordChangeForm.oldPassword" type="password" show-password />
        </el-form-item>
        <el-form-item label="新密码" prop="newPassword">
          <el-input v-model="passwordChangeForm.newPassword" type="password" show-password />
        </el-form-item>
        <el-form-item label="确认密码" prop="confirmPassword">
          <el-input v-model="passwordChangeForm.confirmPassword" type="password" show-password />
        </el-form-item>
      </el-form>

      <el-form
        v-else-if="dialog.type === DialogType.MOBILE"
        ref="mobileBindingFormRef"
        :model="mobileUpdateForm"
        :rules="mobileBindingRules"
        :label-width="100"
      >
        <el-form-item label="手机号码" prop="mobile">
          <el-input v-model="mobileUpdateForm.mobile" style="width: 250px" />
        </el-form-item>
        <el-form-item label="验证码" prop="code">
          <el-input v-model="mobileUpdateForm.code" style="width: 250px">
            <template #append>
              <el-button :disabled="mobileCountdown > 0" @click="handleSendMobileCode">
                {{ mobileCountdown > 0 ? `${mobileCountdown}s后重新发送` : "发送验证码" }}
              </el-button>
            </template>
          </el-input>
        </el-form-item>
      </el-form>

      <el-form
        v-else-if="dialog.type === DialogType.EMAIL"
        ref="emailBindingFormRef"
        :model="emailUpdateForm"
        :rules="emailBindingRules"
        :label-width="100"
      >
        <el-form-item label="邮箱" prop="email">
          <el-input v-model="emailUpdateForm.email" style="width: 250px" />
        </el-form-item>
        <el-form-item label="验证码" prop="code">
          <el-input v-model="emailUpdateForm.code" style="width: 250px">
            <template #append>
              <el-button :disabled="emailCountdown > 0" @click="handleSendEmailCode">
                {{ emailCountdown > 0 ? `${emailCountdown}s后重新发送` : "发送验证码" }}
              </el-button>
            </template>
          </el-input>
        </el-form-item>
      </el-form>

      <template #footer>
        <span class="dialog-footer">
          <el-button @click="handleCloseDialog">取消</el-button>
          <el-button type="primary" @click="handleSubmit">确定</el-button>
        </span>
      </template>
    </el-dialog>
  </div>
</template>

<script lang="ts" setup>
import UserAPI, {
  type EmailUpdateForm,
  type MobileUpdateForm,
  type PasswordChangeForm,
  type UserProfileForm,
  type UserProfileVO,
} from "@/api/system/user.api";
import {
  externalOauthBindApi,
  getExternalBindingsApi,
  getExternalOauthAuthorizeUrlApi,
  unbindExternalLoginApi,
} from "@/api/auth";
import {
  buildOauthRedirectUri,
  clearExternalOauthQueryFromLocation,
  getExternalProviderDisplayName,
  readExternalOauthCallbackParams,
  type ExternalProvider,
} from "@/composables";
import FileAPI from "@/api/file.api";
import { Camera } from "@element-plus/icons-vue";
import { type FormInstance, ElMessage, ElMessageBox } from "element-plus";
import { computed, onBeforeUnmount, onMounted, reactive, ref } from "vue";
import {
  buildExternalBindingsMap,
  buildProfileSecurityItems,
  resolveProfileDialogTitle,
  type ExternalBindingsMap,
  type ProfileDialogType,
  type ProfileSecurityItemKey,
} from "./profileSecurity";

const userProfile = ref<UserProfileVO>({});

const DialogType = {
  ACCOUNT: "user",
  PASSWORD: "password",
  MOBILE: "mobile",
  EMAIL: "email",
} as const satisfies Record<string, ProfileDialogType>;

type DialogValue = (typeof DialogType)[keyof typeof DialogType];

const dialog = reactive({
  visible: false,
  title: "",
  type: "" as DialogValue | "",
});

const userProfileFormRef = ref<FormInstance>();
const passwordChangeFormRef = ref<FormInstance>();
const mobileBindingFormRef = ref<FormInstance>();
const emailBindingFormRef = ref<FormInstance>();

const userProfileForm = reactive<UserProfileForm>({
  id: undefined,
  nickname: "",
  gender: undefined,
});

const passwordChangeForm = reactive<PasswordChangeForm>({
  oldPassword: "",
  newPassword: "",
  confirmPassword: "",
});

const mobileUpdateForm = reactive<MobileUpdateForm>({
  mobile: "",
  code: "",
});

const emailUpdateForm = reactive<EmailUpdateForm>({
  email: "",
  code: "",
});

const externalBindings = ref<ExternalBindingsMap>({});

const mobileCountdown = ref(0);
const emailCountdown = ref(0);
let mobileTimer: ReturnType<typeof setInterval> | undefined;
let emailTimer: ReturnType<typeof setInterval> | undefined;

const securityItems = computed(() =>
  buildProfileSecurityItems(userProfile.value, externalBindings.value),
);

const passwordChangeRules = {
  oldPassword: [{ required: true, message: "请输入原密码", trigger: "blur" }],
  newPassword: [
    { required: true, message: "请输入新密码", trigger: "blur" },
    { min: 6, message: "新密码至少6位", trigger: "blur" },
  ],
  confirmPassword: [
    { required: true, message: "请再次输入新密码", trigger: "blur" },
    {
      trigger: "blur",
      validator: (_rule: unknown, value: string, callback: (error?: Error) => void) => {
        if (value !== passwordChangeForm.newPassword) {
          callback(new Error("两次输入的密码不一致"));
          return;
        }
        callback();
      },
    },
  ],
};

const mobileBindingRules = {
  mobile: [
    { required: true, message: "请输入手机号", trigger: "blur" },
    {
      pattern: /^1[3-9]\d{9}$/,
      message: "请输入正确的手机号码",
      trigger: "blur",
    },
  ],
  code: [{ required: true, message: "请输入验证码", trigger: "blur" }],
};

const emailBindingRules = {
  email: [
    { required: true, message: "请输入邮箱", trigger: "blur" },
    {
      pattern: /\w[-\w.+]*@([A-Za-z0-9][-A-Za-z0-9]+\.)+[A-Za-z]{2,14}/,
      message: "请输入正确的邮箱地址",
      trigger: "blur",
    },
  ],
  code: [{ required: true, message: "请输入验证码", trigger: "blur" }],
};

function clearTimer(timer?: ReturnType<typeof setInterval>) {
  if (timer) {
    clearInterval(timer);
  }
}

function startCountdown(target: { value: number }, kind: "mobile" | "email") {
  target.value = 60;
  const timer = setInterval(() => {
    if (target.value <= 1) {
      clearInterval(timer);
      target.value = 0;
      return;
    }
    target.value -= 1;
  }, 1000);

  if (kind === "mobile") {
    clearTimer(mobileTimer);
    mobileTimer = timer;
    return;
  }

  clearTimer(emailTimer);
  emailTimer = timer;
}

function resetPasswordChangeForm() {
  Object.assign(passwordChangeForm, {
    oldPassword: "",
    newPassword: "",
    confirmPassword: "",
  });
}

function resetMobileUpdateForm() {
  Object.assign(mobileUpdateForm, {
    mobile: userProfile.value.mobile || "",
    code: "",
  });
}

function resetEmailUpdateForm() {
  Object.assign(emailUpdateForm, {
    email: userProfile.value.email || "",
    code: "",
  });
}

function clearFormValidation() {
  userProfileFormRef.value?.clearValidate();
  passwordChangeFormRef.value?.clearValidate();
  mobileBindingFormRef.value?.clearValidate();
  emailBindingFormRef.value?.clearValidate();
}

function handleDialogClosed() {
  dialog.title = "";
  dialog.type = "";
  clearFormValidation();
  resetPasswordChangeForm();
  resetMobileUpdateForm();
  resetEmailUpdateForm();
}

function handleCloseDialog() {
  dialog.visible = false;
}

function handleOpenDialog(type: DialogValue) {
  dialog.type = type;
  dialog.title = resolveProfileDialogTitle(type, userProfile.value);

  if (type === DialogType.ACCOUNT) {
    Object.assign(userProfileForm, {
      id: userProfile.value.id,
      nickname: userProfile.value.nickname || "",
      gender: userProfile.value.gender,
    });
  } else if (type === DialogType.PASSWORD) {
    resetPasswordChangeForm();
  } else if (type === DialogType.MOBILE) {
    resetMobileUpdateForm();
  } else if (type === DialogType.EMAIL) {
    resetEmailUpdateForm();
  }

  dialog.visible = true;
}

async function handleSendMobileCode() {
  const valid = await mobileBindingFormRef.value
    ?.validateField("mobile")
    .then(() => true)
    .catch(() => false);
  if (!valid) {
    return;
  }

  await UserAPI.sendMobileCode(mobileUpdateForm.mobile || "");
  ElMessage.success("验证码发送成功");
  startCountdown(mobileCountdown, "mobile");
}

async function handleSendEmailCode() {
  const valid = await emailBindingFormRef.value
    ?.validateField("email")
    .then(() => true)
    .catch(() => false);
  if (!valid) {
    return;
  }

  await UserAPI.sendEmailCode(emailUpdateForm.email || "");
  ElMessage.success("验证码发送成功");
  startCountdown(emailCountdown, "email");
}

function getExternalProviderValue(provider: ExternalProvider) {
  return externalBindings.value[provider] || "";
}

async function loadExternalBindings() {
  const list = await getExternalBindingsApi();
  externalBindings.value = buildExternalBindingsMap(list);
}

async function startExternalBindOAuth(provider: ExternalProvider) {
  const redirectUri = buildOauthRedirectUri(provider, "bind", "/profile");
  const result = await getExternalOauthAuthorizeUrlApi({
    provider,
    redirectUri,
    scene: "bind",
  });
  window.location.href = result.authorizeUrl;
}

async function handleUnbindExternal(provider: ExternalProvider) {
  const providerUserId = getExternalProviderValue(provider);
  if (!providerUserId) {
    return;
  }

  const providerName = getExternalProviderDisplayName(provider);
  await ElMessageBox.confirm(`确认解绑当前${providerName}账号吗？`, `${providerName}解绑`, {
    type: "warning",
  });
  await unbindExternalLoginApi(provider, providerUserId);
  ElMessage.success(`${providerName}解绑成功`);
  await loadExternalBindings();
}

function handlePrimarySecurityAction(key: ProfileSecurityItemKey) {
  if (key === "password") {
    handleOpenDialog(DialogType.PASSWORD);
    return;
  }
  if (key === "mobile") {
    handleOpenDialog(DialogType.MOBILE);
    return;
  }
  if (key === "email") {
    handleOpenDialog(DialogType.EMAIL);
    return;
  }
  void startExternalBindOAuth(key);
}

function handleSecondarySecurityAction(key: ProfileSecurityItemKey) {
  if (key === "wechat" || key === "github") {
    void handleUnbindExternal(key);
  }
}

async function handleSubmit() {
  if (dialog.type === DialogType.ACCOUNT) {
    await UserAPI.updateProfile(userProfileForm);
    userProfile.value = {
      ...userProfile.value,
      nickname: userProfileForm.nickname,
      gender: userProfileForm.gender,
    };
    ElMessage.success("账号资料修改成功");
    await loadUserProfile();
    dialog.visible = false;
    return;
  }

  if (dialog.type === DialogType.PASSWORD) {
    const valid = await passwordChangeFormRef.value?.validate().catch(() => false);
    if (!valid) {
      return;
    }
    await UserAPI.changePassword(passwordChangeForm);
    ElMessage.success("密码修改成功");
    dialog.visible = false;
    return;
  }

  if (dialog.type === DialogType.MOBILE) {
    const valid = await mobileBindingFormRef.value?.validate().catch(() => false);
    if (!valid) {
      return;
    }
    const wasBound = Boolean(userProfile.value.mobile);
    await UserAPI.bindOrChangeMobile(mobileUpdateForm);
    userProfile.value = {
      ...userProfile.value,
      mobile: mobileUpdateForm.mobile,
    };
    ElMessage.success(wasBound ? "手机号更新成功" : "手机号绑定成功");
    await loadUserProfile();
    dialog.visible = false;
    return;
  }

  if (dialog.type === DialogType.EMAIL) {
    const valid = await emailBindingFormRef.value?.validate().catch(() => false);
    if (!valid) {
      return;
    }
    const wasBound = Boolean(userProfile.value.email);
    await UserAPI.bindOrChangeEmail(emailUpdateForm);
    userProfile.value = {
      ...userProfile.value,
      email: emailUpdateForm.email,
    };
    ElMessage.success(wasBound ? "邮箱更新成功" : "邮箱绑定成功");
    await loadUserProfile();
    dialog.visible = false;
  }
}

const fileInput = ref<HTMLInputElement | null>(null);

function triggerFileUpload() {
  fileInput.value?.click();
}

async function handleFileChange(event: Event) {
  const target = event.target as HTMLInputElement;
  const file = target.files ? target.files[0] : null;
  if (!file) {
    return;
  }

  try {
    const data = await FileAPI.uploadFile(file);
    userProfile.value.avatar = data[0].filePath;
    await UserAPI.updateProfileAvatar({
      avatar: data[0].filePath,
    });
    ElMessage.success("头像更新成功");
  } catch (error) {
    console.error("头像上传失败：" + error);
    ElMessage.error("头像上传失败");
  } finally {
    target.value = "";
  }
}

async function loadUserProfile() {
  userProfile.value = await UserAPI.getProfile();
}

onMounted(async () => {
  await loadUserProfile();
  await loadExternalBindings();

  const callback = readExternalOauthCallbackParams();
  if (callback?.scene === "bind") {
    try {
      await externalOauthBindApi({
        provider: callback.provider,
        code: callback.code,
        state: callback.state,
        redirectUri: buildOauthRedirectUri(callback.provider, "bind", "/profile"),
      });
      ElMessage.success(`${getExternalProviderDisplayName(callback.provider)}绑定成功`);
      await loadExternalBindings();
    } catch (error: unknown) {
      const message = error instanceof Error ? error.message : "第三方绑定失败";
      ElMessage.error(message);
    } finally {
      clearExternalOauthQueryFromLocation("/profile");
    }
  }
});

onBeforeUnmount(() => {
  clearTimer(mobileTimer);
  clearTimer(emailTimer);
});
</script>

<style lang="scss" scoped>
.profile-container {
  min-height: calc(100vh - 84px);
  padding: 20px;
  background: var(--el-fill-color-blank);
}

.user-card {
  .user-info {
    padding: 20px 0;
    text-align: center;

    .avatar-wrapper {
      position: relative;
      display: inline-block;
      margin-bottom: 16px;

      .avatar-edit-btn {
        position: absolute;
        right: 0;
        bottom: 0;
        background: rgba(0, 0, 0, 0.5);
        border: none;
        transition: all 0.3s ease;

        &:hover {
          background: rgba(0, 0, 0, 0.7);
        }
      }
    }

    .user-name {
      margin-bottom: 8px;

      .nickname {
        font-size: 18px;
        font-weight: 600;
        color: var(--el-text-color-primary);
      }

      .edit-icon {
        margin-left: 8px;
        color: var(--el-text-color-secondary);
        cursor: pointer;
        transition: all 0.3s ease;

        &:hover {
          color: var(--el-color-primary);
        }
      }
    }

    .user-role {
      font-size: 14px;
      color: var(--el-text-color-secondary);
    }
  }

  .user-stats {
    display: flex;
    justify-content: space-around;
    padding: 16px 0;

    .stat-item {
      text-align: center;

      .stat-value {
        font-size: 20px;
        font-weight: 600;
        color: var(--el-text-color-primary);
      }

      .stat-label {
        margin-top: 4px;
        font-size: 12px;
        color: var(--el-text-color-secondary);
      }
    }
  }
}

.info-card,
.security-card {
  margin-bottom: 20px;

  .card-header {
    font-size: 16px;
    font-weight: 600;
    color: var(--el-text-color-primary);
  }
}

.security-item {
  display: flex;
  align-items: center;
  justify-content: space-between;
  gap: 16px;
  padding: 18px 0;
  border-bottom: 1px solid var(--el-border-color-lighter);

  &:last-child {
    padding-bottom: 0;
    border-bottom: none;
  }

  .security-info {
    min-width: 0;
  }

  .security-header {
    display: flex;
    gap: 8px;
    align-items: center;
    margin-bottom: 6px;
  }

  .security-title {
    font-size: 16px;
    font-weight: 500;
    color: var(--el-text-color-primary);
  }

  .security-desc {
    font-size: 14px;
    color: var(--el-text-color-secondary);
    word-break: break-word;
  }

  .security-actions {
    display: flex;
    gap: 8px;
    align-items: center;
    flex-shrink: 0;
  }
}

.el-descriptions {
  .el-descriptions__label {
    font-weight: 500;
    color: var(--el-text-color-regular);
  }

  .el-descriptions__content {
    color: var(--el-text-color-primary);
  }
}

.el-dialog {
  .el-dialog__header {
    padding: 20px;
    margin: 0;
    border-bottom: 1px solid var(--el-border-color-light);
  }

  .el-dialog__body {
    padding: 30px 20px;
  }

  .el-dialog__footer {
    padding: 20px;
    border-top: 1px solid var(--el-border-color-light);
  }
}

@media (max-width: 768px) {
  .profile-container {
    padding: 10px;
  }

  .el-col {
    width: 100%;
  }

  .security-item {
    flex-direction: column;
    align-items: flex-start;

    .security-actions {
      gap: 12px;
    }
  }
}
</style>
