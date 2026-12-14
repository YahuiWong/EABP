import {
  externalOauthLoginApi,
  getCaptchaApi,
  getExternalOauthAuthorizeUrlApi,
  registerApi,
  sendPhoneLoginCodeApi,
  sendPhoneRegisterCodeApi,
  sendRegisterEmailCodeApi,
} from "@/api/auth";
import type { FormInstance, FormRules } from "element-plus";
import type { LoginData } from "@/api/auth/types";
import {
  buildOauthRedirectUri,
  clearExternalOauthQueryFromLocation,
  getExternalProviderDisplayName,
  readExternalOauthCallbackParams,
  type ExternalOauthScene,
  type ExternalProvider,
} from "@/composables";
import router from "@/router";
import { useUserStore } from "@/store";
import { setAccessToken, setRefreshToken } from "@/utils/auth";
import { ElMessage } from "element-plus";
import { computed, onBeforeUnmount, onMounted, reactive, ref } from "vue";
import { useRoute } from "vue-router";
import {
  applyPendingExternalBinding,
  buildAccountLoginSeedAfterEmailRegister,
  buildPhoneLoginSeedAfterPhoneRegister,
  createPendingExternalBinding,
  parsePhoneNumber,
  resetPendingExternalBinding,
  resolvePostLoginTarget,
} from "./authFlow";
import type {
  AuthSceneTab,
  EmailRegisterFormData,
  PendingExternalBinding,
  PhoneLoginFormData,
  PhoneLoginMode,
  PhoneRegisterFormData,
} from "./types";

function validateForm(formRef?: FormInstance) {
  return formRef?.validate().catch(() => false);
}

function validateFormFields(formRef: FormInstance | undefined, props: string[]) {
  return formRef
    ?.validateField(props)
    .then(() => true)
    .catch(() => false);
}

function createConfirmPasswordRule(getPassword: () => string) {
  return {
    trigger: "blur",
    validator: (_rule: unknown, value: string, callback: (error?: Error) => void) => {
      if (value !== getPassword()) {
        callback(new Error("两次密码不一致"));
        return;
      }
      callback();
    },
  };
}

export function useAuthPageFlow() {
  const userStore = useUserStore();
  const route = useRoute();

  const activeTab = ref<AuthSceneTab>("login");
  const loginLoading = ref(false);
  const phoneLoginLoading = ref(false);
  const externalLoginLoadingProvider = ref<ExternalProvider | "">("");
  const emailRegisterLoading = ref(false);
  const phoneRegisterLoading = ref(false);

  const captchaUuid = ref("");
  const captchaBase64 = ref("");

  const loginData = reactive<LoginData>({
    username: "",
    password: "",
    code: "",
    uuid: "",
  });

  const phoneLoginMode = ref<PhoneLoginMode>("code");
  const phoneLoginData = reactive<PhoneLoginFormData>({
    phone: "",
    password: "",
    smsCode: "",
    imageCode: "",
  });

  const pendingExternalBinding = reactive<PendingExternalBinding>(createPendingExternalBinding());

  const emailRegisterData = reactive<EmailRegisterFormData>({
    userName: "",
    password: "",
    confirmPassword: "",
    email: "",
    emailCode: "",
  });

  const phoneRegisterData = reactive<PhoneRegisterFormData>({
    userName: "",
    password: "",
    confirmPassword: "",
    phoneRaw: "",
    smsCode: "",
    imageCode: "",
  });

  const emailRegisterCountdown = ref(0);
  const phoneLoginCountdown = ref(0);
  const phoneRegisterCountdown = ref(0);

  let emailTimer: ReturnType<typeof setInterval> | undefined;
  let phoneLoginTimer: ReturnType<typeof setInterval> | undefined;
  let phoneRegisterTimer: ReturnType<typeof setInterval> | undefined;

  const loginRules: FormRules<LoginData> = {
    username: [{ required: true, trigger: "blur", message: "请输入用户名或邮箱" }],
    password: [{ required: true, trigger: "blur", message: "请输入密码" }],
    code: [{ required: true, trigger: "blur", message: "请输入图形验证码" }],
  };

  const phoneLoginRules = computed<FormRules<PhoneLoginFormData>>(() => ({
    phone: [
      { required: true, trigger: "blur", message: "请输入手机号" },
      { pattern: /^1[3-9]\d{9}$/, trigger: "blur", message: "手机号格式不正确" },
    ],
    password:
      phoneLoginMode.value === "password"
        ? [{ required: true, trigger: "blur", message: "请输入密码" }]
        : [],
    smsCode:
      phoneLoginMode.value === "code"
        ? [{ required: true, trigger: "blur", message: "请输入短信验证码" }]
        : [],
  }));

  const emailRegisterRules: FormRules<EmailRegisterFormData> = {
    userName: [{ required: true, trigger: "blur", min: 3, message: "用户名至少3位" }],
    email: [
      { required: true, trigger: "blur", message: "请输入邮箱" },
      { pattern: /^[^\s@]+@[^\s@]+\.[^\s@]+$/, trigger: "blur", message: "邮箱格式不正确" },
    ],
    emailCode: [{ required: true, trigger: "blur", message: "请输入邮箱验证码" }],
    password: [{ required: true, trigger: "blur", min: 6, message: "密码至少6位" }],
    confirmPassword: [
      { required: true, trigger: "blur", message: "请确认密码" },
      createConfirmPasswordRule(() => emailRegisterData.password),
    ],
  };

  const phoneRegisterRules: FormRules<PhoneRegisterFormData> = {
    userName: [{ required: true, trigger: "blur", min: 3, message: "用户名至少3位" }],
    phoneRaw: [
      { required: true, trigger: "blur", message: "请输入手机号" },
      { pattern: /^1[3-9]\d{9}$/, trigger: "blur", message: "手机号格式不正确" },
    ],
    smsCode: [{ required: true, trigger: "blur", message: "请输入短信验证码" }],
    password: [{ required: true, trigger: "blur", min: 6, message: "密码至少6位" }],
    confirmPassword: [
      { required: true, trigger: "blur", message: "请确认密码" },
      createConfirmPasswordRule(() => phoneRegisterData.password),
    ],
  };

  function clearTimer(timer?: ReturnType<typeof setInterval>) {
    if (timer) {
      clearInterval(timer);
    }
  }

  function startCountdown(
    target: { value: number },
    timerRef: "email" | "phoneLogin" | "phoneRegister",
  ) {
    target.value = 60;
    const timer = setInterval(() => {
      if (target.value <= 1) {
        clearInterval(timer);
        target.value = 0;
        return;
      }
      target.value -= 1;
    }, 1000);

    if (timerRef === "email") {
      clearTimer(emailTimer);
      emailTimer = timer;
      return;
    }
    if (timerRef === "phoneLogin") {
      clearTimer(phoneLoginTimer);
      phoneLoginTimer = timer;
      return;
    }
    clearTimer(phoneRegisterTimer);
    phoneRegisterTimer = timer;
  }

  async function getCaptcha() {
    const data = await getCaptchaApi();
    captchaUuid.value = data.uuid;
    captchaBase64.value = "data:image/gif;base64," + data.img;
    loginData.uuid = data.uuid;
  }

  function clearPendingBinding() {
    resetPendingExternalBinding(pendingExternalBinding);
  }

  async function startExternalOauth(provider: ExternalProvider, scene: ExternalOauthScene) {
    const targetHash = scene === "bind" ? "/profile" : "/login";
    const redirectUri = buildOauthRedirectUri(provider, scene, targetHash);
    if (scene === "login") {
      externalLoginLoadingProvider.value = provider;
    }

    try {
      const result = await getExternalOauthAuthorizeUrlApi({
        provider,
        redirectUri,
        scene,
      });
      window.location.href = result.authorizeUrl;
    } finally {
      if (scene === "login") {
        externalLoginLoadingProvider.value = "";
      }
    }
  }

  async function afterLoginSuccess() {
    const target = resolvePostLoginTarget(route.query);
    await userStore.getUserInfo();
    await router.push({ path: target.path, query: target.query });
  }

  async function handleExternalOauthLoginCallback(
    provider: ExternalProvider,
    code: string,
    state: string,
  ) {
    const redirectUri = buildOauthRedirectUri(provider, "login", "/login");
    const result = await externalOauthLoginApi({
      provider,
      code,
      state,
      redirectUri,
    });

    if (result.isBound && result.token && result.refreshToken) {
      setAccessToken(result.token);
      setRefreshToken(result.refreshToken);
      ElMessage.success(`${getExternalProviderDisplayName(provider)}登录成功`);
      await afterLoginSuccess();
      return;
    }

    if (!result.pendingBindingTicket) {
      throw new Error("第三方账号未绑定且未返回绑定票据");
    }

    applyPendingExternalBinding(pendingExternalBinding, result);
    activeTab.value = "email-register";
    ElMessage.warning("第三方账号未绑定，请先注册，注册成功后将自动绑定。");
  }

  async function handleOAuthCallbackFromUrl() {
    const callback = readExternalOauthCallbackParams();

    if (!callback) {
      return;
    }

    try {
      const { provider, scene, code, state } = callback;
      if (scene === "login") {
        await handleExternalOauthLoginCallback(provider, code, state);
      }
    } catch (error: unknown) {
      const message = error instanceof Error ? error.message : "第三方登录处理失败";
      ElMessage.error(message);
    } finally {
      clearExternalOauthQueryFromLocation("/login");
    }
  }

  async function handleAccountLogin(formRef?: FormInstance) {
    const valid = await validateForm(formRef);
    if (!valid) {
      return;
    }

    loginLoading.value = true;
    try {
      await userStore.login({ ...loginData, uuid: captchaUuid.value });
      await afterLoginSuccess();
    } catch {
      await getCaptcha();
    } finally {
      loginLoading.value = false;
    }
  }

  async function handleSendPhoneLoginCode(formRef?: FormInstance) {
    const valid = await validateFormFields(formRef, ["phone", "imageCode"]);
    if (!valid) {
      return;
    }
    if (!captchaUuid.value) {
      await getCaptcha();
    }

    await sendPhoneLoginCodeApi({
      phone: phoneLoginData.phone,
      uuid: captchaUuid.value,
      code: phoneLoginData.imageCode,
    });
    ElMessage.success("短信验证码发送成功");
    startCountdown(phoneLoginCountdown, "phoneLogin");
    phoneLoginData.imageCode = "";
    await getCaptcha();
  }

  async function handlePhoneLogin(formRef?: FormInstance) {
    const valid = await validateForm(formRef);
    if (!valid) {
      return;
    }

    phoneLoginLoading.value = true;
    try {
      const phone = parsePhoneNumber(phoneLoginData.phone);
      if (phoneLoginMode.value === "password") {
        await userStore.loginByPhone({ phone, password: phoneLoginData.password });
      } else {
        await userStore.loginByPhone({ phone, code: phoneLoginData.smsCode });
      }
      await afterLoginSuccess();
    } finally {
      phoneLoginLoading.value = false;
    }
  }

  async function handleSendEmailRegisterCode(formRef?: FormInstance) {
    const valid = await validateFormFields(formRef, ["email"]);
    if (!valid) {
      return;
    }

    await sendRegisterEmailCodeApi({ email: emailRegisterData.email as string });
    ElMessage.success("邮箱验证码发送成功");
    startCountdown(emailRegisterCountdown, "email");
  }

  async function handleEmailRegister(formRef?: FormInstance) {
    const valid = await validateForm(formRef);
    if (!valid) {
      return;
    }

    emailRegisterLoading.value = true;
    try {
      await registerApi({
        userName: emailRegisterData.userName,
        password: emailRegisterData.password,
        email: emailRegisterData.email,
        emailCode: emailRegisterData.emailCode,
        externalBindingTicket: pendingExternalBinding.ticket || undefined,
      });

      ElMessage.success("注册成功，请登录");
      clearPendingBinding();
      activeTab.value = "login";
      Object.assign(
        loginData,
        buildAccountLoginSeedAfterEmailRegister(
          emailRegisterData.userName,
          emailRegisterData.email,
          emailRegisterData.password,
        ),
      );
      await getCaptcha();
    } finally {
      emailRegisterLoading.value = false;
    }
  }

  async function handleSendPhoneRegisterCode(formRef?: FormInstance) {
    const valid = await validateFormFields(formRef, ["phoneRaw", "imageCode"]);
    if (!valid) {
      return;
    }
    if (!captchaUuid.value) {
      await getCaptcha();
    }

    await sendPhoneRegisterCodeApi({
      phone: phoneRegisterData.phoneRaw,
      uuid: captchaUuid.value,
      code: phoneRegisterData.imageCode,
    });
    ElMessage.success("短信验证码发送成功");
    startCountdown(phoneRegisterCountdown, "phoneRegister");
    phoneRegisterData.imageCode = "";
    await getCaptcha();
  }

  async function handlePhoneRegister(formRef?: FormInstance) {
    const valid = await validateForm(formRef);
    if (!valid) {
      return;
    }

    phoneRegisterLoading.value = true;
    try {
      const phone = parsePhoneNumber(phoneRegisterData.phoneRaw);
      await registerApi({
        userName: phoneRegisterData.userName,
        password: phoneRegisterData.password,
        phone,
        code: phoneRegisterData.smsCode,
        externalBindingTicket: pendingExternalBinding.ticket || undefined,
      });

      ElMessage.success("注册成功，请登录");
      clearPendingBinding();
      activeTab.value = "phone-login";
      phoneLoginMode.value = "password";
      Object.assign(
        phoneLoginData,
        buildPhoneLoginSeedAfterPhoneRegister(
          phoneRegisterData.phoneRaw,
          phoneRegisterData.password,
        ),
      );
      phoneLoginData.imageCode = "";
    } finally {
      phoneRegisterLoading.value = false;
    }
  }

  onMounted(async () => {
    await getCaptcha();
    await handleOAuthCallbackFromUrl();
  });

  onBeforeUnmount(() => {
    clearTimer(emailTimer);
    clearTimer(phoneLoginTimer);
    clearTimer(phoneRegisterTimer);
  });

  return {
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
  };
}
