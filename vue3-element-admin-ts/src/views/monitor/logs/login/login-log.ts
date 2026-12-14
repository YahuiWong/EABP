import type { LoginLogPageQuery, LoginLogPageVO } from "@/api/system/login-log.api";

export type LoginLogQuery = LoginLogPageQuery;
export type LoginLogItem = LoginLogPageVO;

export function createLoginLogQuery(): LoginLogQuery {
  return {
    loginUser: "",
    loginIp: "",
    skipCount: 0,
    maxResultCount: 20,
  };
}
