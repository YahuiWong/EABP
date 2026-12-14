/** 登录用户信息 */
export interface UserInfo {
  /** 用户ID */
  userId?: string | number;

  /** 用户名 */
  username?: string;
  userName?: string;

  /** 昵称 */
  nickname?: string;
  nick?: string;

  /** 头像URL */
  avatar?: string;

  /** 角色 */
  roles: string[];

  /** 权限 */
  perms: string[];
}

/** 用户分页查询对象 */
export interface UserPageQuery extends PageQuery {
  /** 搜索关键字 */
  keywords?: string;

  /** 用户状态 */
  state?: boolean;

  /** 部门ID */
  deptId?: string;

  /** 开始时间 */
  createTime?: [string, string];
}

/** 用户分页对象 */
export interface UserPageVO {
  /** 用户ID */
  id: string;
  name?: string;
  age?: number;
  username?: string;
  userName?: string;
  icon?: null;
  nickname?: string;
  nick?: string;
  email?: string;
  ip?: null;
  address?: string;
  phone?: number;
  introduction?: string;
  remark?: string;
  sex?: number;
  deptId?: null;
  creationTime?: Date;
  creatorId?: null;
  state?: boolean;
  deptName?: null;
}

/** 用户表单类型 */
export interface UserForm {
  id?: string;
  name?: string;
  age?: number;
  username?: string;
  userName?: string;
  password?: string;
  icon?: string;
  nickname?: string;
  nick?: string;
  email?: string;
  ip?: string;
  address?: string;
  phone?: number;
  introduction?: string;
  remark?: string;
  sex?: string;
  deptId?: string;
  postIds?: string[];
  roleIds?: string[];
  state?: boolean;
}

/** 个人中心用户信息 */
export interface UserProfileVO {
  /** 用户ID */
  id?: string;

  /** 用户名 */
  username?: string;
  userName?: string;

  /** 昵称 */
  nickname?: string;

  /** 头像URL */
  avatar?: string;

  /** 性别 */
  gender?: number;

  /** 手机号 */
  mobile?: string | number;

  /** 邮箱 */
  email?: string;

  /** 部门名称 */
  deptName?: string;

  /** 角色名称，多个使用英文逗号(,)分割 */
  roleNames?: string;

  /** 创建时间 */
  createTime?: Date;
}

/** 个人中心用户信息表单 */
export interface UserProfileForm {
  /** 用户ID */
  id?: string;

  /** 用户名 */
  username?: string;
  userName?: string;

  /** 昵称 */
  nickname?: string;
  nick?: string;

  /** 头像URL */
  avatar?: string;

  /** 性别 */
  gender?: number;

  /** 手机号 */
  mobile?: string;

  /** 邮箱 */
  email?: string;
}

export interface UserProfileAvatarForm {
  /** 头像URL */
  avatar?: string;
}

export interface UserProfilePhoneForm {
  code?: string;

  /** 手机号 */
  mobile?: string;
}

export interface UserProfileEmailForm {
  code?: string;

  /** 邮箱 */
  email?: string;
}

/** 修改密码表单 */
export interface PasswordChangeForm {
  /** 原密码 */
  oldPassword?: string;
  /** 新密码 */
  newPassword?: string;
  /** 确认新密码 */
  confirmPassword?: string;
}

/** 修改手机表单 */
export interface MobileUpdateForm {
  /** 手机号 */
  mobile?: string;
  /** 验证码 */
  code?: string;
}

/** 修改邮箱表单 */
export interface EmailUpdateForm {
  /** 邮箱 */
  email?: string;
  /** 验证码 */
  code?: string;
}

function normalizeUserText(value?: string | number | null): string | undefined {
  if (typeof value === "number") {
    return String(value);
  }

  if (typeof value === "string") {
    return value;
  }

  return undefined;
}

export function normalizeUserLoginName(data: {
  username?: string | number | null;
  userName?: string | number | null;
}): string | undefined {
  return normalizeUserText(data.username) ?? normalizeUserText(data.userName);
}

export function normalizeUserNickname(data: {
  nickname?: string | number | null;
  nick?: string | number | null;
}): string | undefined {
  return normalizeUserText(data.nickname) ?? normalizeUserText(data.nick);
}

export function normalizeUserInfo(data: UserInfo): UserInfo {
  const username = normalizeUserLoginName(data);
  const nickname = normalizeUserNickname(data);

  return {
    ...data,
    userId: data.userId,
    username,
    userName: username,
    nickname,
    nick: nickname,
    roles: Array.isArray(data.roles) ? data.roles : [],
    perms: Array.isArray(data.perms) ? data.perms : [],
  };
}

export function normalizeUserPageItem(data: UserPageVO): UserPageVO {
  const username = normalizeUserLoginName(data);
  const nickname = normalizeUserNickname(data);

  return {
    ...data,
    username,
    userName: username,
    nickname,
    nick: nickname,
    name: normalizeUserText(data.name) ?? username,
  };
}

export function normalizeUserForm(data: UserForm): UserForm {
  const username = normalizeUserLoginName(data);
  const nickname = normalizeUserNickname(data);

  return {
    ...data,
    username,
    userName: username,
    nickname,
    nick: nickname,
    name: normalizeUserText(data.name) ?? username,
  };
}

export function normalizeUserProfile(data: UserProfileVO): UserProfileVO {
  const username = normalizeUserLoginName(data);
  const nickname = normalizeUserNickname(data);

  return {
    ...data,
    username,
    userName: username,
    nickname,
    nick: nickname,
    mobile: normalizeUserText(data.mobile),
  };
}

export function serializeUserForm(data: UserForm) {
  const username = normalizeUserLoginName(data);
  // Edit forms can carry both legacy `nickname` and active `nick`.
  // Prefer the field bound by the drawer so outbound updates keep the latest user edit.
  const nickname = normalizeUserText(data.nick) ?? normalizeUserText(data.nickname);

  return {
    id: data.id,
    name: normalizeUserText(data.name) ?? username,
    age: data.age,
    username,
    password: data.password,
    icon: data.icon,
    nick: nickname,
    email: data.email,
    ip: data.ip,
    address: data.address,
    phone: data.phone,
    introduction: data.introduction,
    remark: data.remark,
    sex: data.sex,
    deptId: data.deptId,
    postIds: data.postIds,
    roleIds: data.roleIds,
    state: data.state,
  };
}

export function serializeUserProfileForm(data: UserProfileForm) {
  return {
    id: data.id,
    username: normalizeUserLoginName(data),
    nickname: normalizeUserNickname(data),
    avatar: data.avatar,
    gender: data.gender,
    mobile: data.mobile,
    email: data.email,
  };
}
