import request from "@/utils/request";

const LOGIN_LOG_BASE_URL = "/api/app/login-log";

const LoginLogAPI = {
  getPage(queryParams: LoginLogPageQuery) {
    return request<any, PageResult<LoginLogPageVO[]>>({
      url: LOGIN_LOG_BASE_URL,
      method: "get",
      params: queryParams,
    });
  },
};

export default LoginLogAPI;

export interface LoginLogPageQuery extends PageQuery {
  loginUser?: string;
  loginIp?: string;
}

export interface LoginLogPageVO {
  id?: string;
  creationTime: string;
  loginUser?: string;
  loginLocation?: string;
  loginIp?: string;
  browser?: string;
  os?: string;
  logMsg?: string;
}
