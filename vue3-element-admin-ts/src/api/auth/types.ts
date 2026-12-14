/**
 * 登录请求参数
 */
export interface LoginData {
  /**
   * 用户名
   */
  username: string;
  /**
   * 密码
   */
  password: string;
  /**
   * 验证码
   */
  code:string,
  /**
   * 验证码uuid
   */
  uuid: string
}

export interface RegisterData {
  userName: string;
  password: string;
  email?: string;
  phone?: number;
  code?: string;
  emailCode?: string;
  nick?: string;
  externalProvider?: string;
  externalProviderUserId?: string;
  externalBindingTicket?: string;
}

export interface PhoneCaptchaSendData {
  phone: string;
  uuid: string;
  code: string;
}

export interface PhoneLoginData {
  phone: number;
  password?: string;
  code?: string;
}

export interface ExternalLoginData {
  provider: string;
  providerUserId: string;
}

export interface ExternalBindingCheckResult {
  exists: boolean;
  userId?: string;
  provider: string;
  providerUserId: string | number;
}

export interface ExternalBindingData {
  provider: string;
  providerUserId: string | number;
  displayName?: string;
}

export interface ExternalBindingResult {
  provider: string;
  providerUserId: string | number;
  displayName?: string;
  userId?: string;
  bindTime?: string;
}

export interface ExternalOauthAuthorizeUrlData {
  provider: string;
  redirectUri: string;
  scene: "login" | "bind";
}

export interface ExternalOauthAuthorizeUrlResult {
  provider: string;
  authorizeUrl: string;
  state: string;
  expireAt: string;
}

export interface ExternalOauthExchangeData {
  provider: string;
  code: string;
  state: string;
  redirectUri: string;
}

export interface ExternalOauthLoginResult {
  isBound: boolean;
  provider: string;
  providerUserId: string;
  displayName?: string;
  userId?: string;
  token?: string;
  refreshToken?: string;
  pendingBindingTicket?: string;
}

/**
 * 登录响应
 */
export interface LoginResult {
  /**
   * 访问token
   */
  token?: string;
  /**
   * 过期时间(单位：毫秒)
   */
  expires?: number;
  /**
   * 刷新token
   */
  refreshToken?: string;
  /**
   * token 类型
   */
  tokenType?: string;
}
/**
 * 登录响应
 */
export interface CaptChaResult {
  /**
   * 图片的uuid
   * @example 534b8ef2b0a24121bec76391ddd159f9
   */
  uuid: string;
  /**
   * 图片Base64
   */
  img: string;
}

export interface EmailCaptchaSendData {
  email: string;
  purpose?: string;
}

export interface EmailCaptchaSendResult {
  email: string;
  purpose: string;
  sentAt: string;
  expiresInSeconds: number;
}
