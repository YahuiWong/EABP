import request from "@/utils/request";
import type {
  EmailUpdateForm,
  MobileUpdateForm,
  PasswordChangeForm,
  UserForm,
  UserInfo,
  UserPageQuery,
  UserPageVO,
  UserProfileForm,
  UserProfileVO,
} from "@/types/api/system/user";
import {
  normalizeUserForm,
  normalizeUserInfo,
  normalizeUserPageItem,
  normalizeUserProfile,
  serializeUserForm,
  serializeUserProfileForm,
} from "@/types/api/system/user";

const USER_BASE_URL = "/api/app/user";

const UserAPI = {
  /**
   * 获取当前登录用户信息
   *
   * @returns 登录用户昵称、头像信息，包括角色和权限
   */
  getInfo() {
    return request<any, UserInfo>({
      url: `/api/app/account`,
      method: "get",
    }).then((data) => normalizeUserInfo(data));
  },

  /**
   * 获取用户分页列表
   *
   * @param queryParams 查询参数
   */
  getPage(queryParams: UserPageQuery) {
    return request<any, PageResult<UserPageVO[]>>({
      url: `${USER_BASE_URL}`,
      method: "get",
      params: queryParams,
    }).then((data) => ({
      ...data,
      items: data.items.map((item) => normalizeUserPageItem(item)),
    }));
  },

  /**
   * 获取用户表单详情
   *
   * @param userId 用户ID
   * @returns 用户表单详情
   */
  getFormData(userId: string) {
    return request<any, UserForm>({
      url: `${USER_BASE_URL}/${userId}`,
      method: "get",
    }).then((data) => normalizeUserForm(data));
  },

  /**
   * 添加用户
   *
   * @param data 用户表单数据
   */
  create(data: UserForm) {
    return request({
      url: `${USER_BASE_URL}`,
      method: "post",
      data: serializeUserForm(data),
    });
  },

  /**
   * 修改用户
   *
   * @param id 用户ID
   * @param data 用户表单数据
   */
  update(id: string, data: UserForm) {
    return request({
      url: `${USER_BASE_URL}/${id}`,
      method: "put",
      data: serializeUserForm(data),
    });
  },

  /**
   * 修改用户密码
   *
   * @param id 用户ID
   * @param password 新密码
   */
  resetPassword(id: string, password: string) {
    return request({
      url: `${USER_BASE_URL}/${id}/resetpassword`,
      method: "put",
      params: { password },
    });
  },

  /**
   * 批量删除用户，多个以英文逗号(,)分割
   *
   * @param ids 用户ID字符串，多个以英文逗号(,)分割
   */
  deleteByIds(ids: string) {
    return request({
      url: `${USER_BASE_URL}`,
      method: "delete",
      params: { ids },
    });
  },

  /** 下载用户导入模板 */
  downloadTemplate() {
    return request({
      url: `${USER_BASE_URL}/template`,
      method: "get",
      responseType: "blob",
    });
  },

  /**
   * 导出用户
   *
   * @param queryParams 查询参数
   */
  export(queryParams: UserPageQuery) {
    return request({
      url: `${USER_BASE_URL}/export-excel`,
      method: "get",
      params: queryParams,
      responseType: "blob",
    });
  },

  /**
   * 导入用户
   *
   * @param deptId 部门ID
   * @param file 导入文件
   */
  import(deptId: string, file: File) {
    const formData = new FormData();
    formData.append("file", file);
    return request<any, ExcelResult>({
      url: `${USER_BASE_URL}/import-excel`,
      method: "post",
      params: { deptId },
      data: formData,
      headers: {
        "Content-Type": "multipart/form-data",
      },
    });
  },

  /** 获取个人中心用户信息 */
  getProfile() {
    return request<any, UserProfileVO>({
      url: `${USER_BASE_URL}/profile`,
      method: "get",
    }).then((data) => normalizeUserProfile(data));
  },
  /** 修改个人中心用户信息 */
  updateProfile(data: UserProfileForm) {
    return request({
      url: `${USER_BASE_URL}/profile`,
      method: "put",
      data: serializeUserProfileForm(data),
    });
  },
  /** 修改个人中心用户信息 */
  updateProfileAvatar(data: UserProfileForm) {
    return request({
      url: `${USER_BASE_URL}/profile/avatar`,
      method: "put",
      data: serializeUserProfileForm(data),
    });
  },
  /** 修改个人中心用户信息 */
  updateProfileMobile(data: UserProfileForm) {
    return request({
      url: `${USER_BASE_URL}/profile/mobile`,
      method: "put",
      data: serializeUserProfileForm(data),
    });
  },
  /** 修改个人中心用户信息 */
  updateProfileEmail(data: UserProfileForm) {
    return request({
      url: `${USER_BASE_URL}/profile/email`,
      method: "put",
      data: serializeUserProfileForm(data),
    });
  },
  /** 修改个人中心用户密码 */
  changePassword(data: PasswordChangeForm) {
    return request({
      url: `/api/app/account/password`,
      method: "put",
      data,
    });
  },

  /** 发送短信验证码（绑定或更换手机号）*/
  sendMobileCode(mobile: string) {
    return request({
      url: `${USER_BASE_URL}/mobile/code`,
      method: "post",
      params: { mobile },
    });
  },

  /** 绑定或更换手机号 */
  bindOrChangeMobile(data: MobileUpdateForm) {
    return request({
      url: `${USER_BASE_URL}/profile/mobile`,
      method: "put",
      data,
    });
  },

  /** 发送邮箱验证码（绑定或更换邮箱）*/
  sendEmailCode(email: string) {
    return request({
      url: `${USER_BASE_URL}/email/code`,
      method: "post",
      params: { email },
    });
  },

  /** 绑定或更换邮箱 */
  bindOrChangeEmail(data: EmailUpdateForm) {
    return request({
      url: `${USER_BASE_URL}/profile/email`,
      method: "put",
      data,
    });
  },

  /**
   *  获取用户下拉列表
   */
  getOptions() {
    return request<any, OptionType[]>({
      url: `${USER_BASE_URL}/options`,
      method: "get",
    });
  },
};

export default UserAPI;
export type {
  EmailUpdateForm,
  MobileUpdateForm,
  PasswordChangeForm,
  UserForm,
  UserInfo,
  UserPageQuery,
  UserPageVO,
  UserProfileAvatarForm,
  UserProfileEmailForm,
  UserProfileForm,
  UserProfilePhoneForm,
  UserProfileVO,
} from "@/types/api/system/user";
