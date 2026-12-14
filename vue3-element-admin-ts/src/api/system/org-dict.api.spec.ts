import { beforeEach, describe, expect, it, vi } from "vitest";
import DeptAPI from "@/api/system/dept.api";
import PostAPI from "@/api/system/post.api";
import DictAPI from "@/api/system/dict.api";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("org and dict api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("dept delete should send ids query parameter", () => {
    DeptAPI.deleteByIds("dept-1,dept-2");

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/dept",
      method: "delete",
      params: { ids: "dept-1,dept-2" },
    });
  });

  it("post getPage should map keywords to postName", () => {
    PostAPI.getPage({ keywords: "董事长", skipCount: 1, maxResultCount: 10 });

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/post",
      method: "get",
      params: {
        keywords: "董事长",
        postName: "董事长",
        skipCount: 1,
        maxResultCount: 10,
      },
    });
  });

  it("dict getPage should use dictionary-type endpoint", () => {
    DictAPI.getPage({ dictName: "系统开关", skipCount: 1, maxResultCount: 10 });

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/dictionary-type",
      method: "get",
      params: {
        dictName: "系统开关",
        skipCount: 1,
        maxResultCount: 10,
      },
    });
  });

  it("dict item apis should use dictionary endpoint", () => {
    DictAPI.getDictItemPage("sys_notice_type", {
      dictType: "sys_notice_type",
      dictLabel: "通知",
      dictValue: "1",
      skipCount: 1,
      maxResultCount: 10,
    });
    DictAPI.createDictItem("sys_notice_type", {
      dictType: "sys_notice_type",
      dictLabel: "通知",
      dictValue: "1",
      remark: "",
      listClass: "",
      cssClass: "",
      isDefault: false,
      state: true,
      orderNum: 1,
    });

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/dictionary",
      method: "get",
      params: {
        dictType: "sys_notice_type",
        dictLabel: "通知",
        dictValue: "1",
        skipCount: 1,
        maxResultCount: 10,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/dictionary",
      method: "post",
      data: {
        dictType: "sys_notice_type",
        dictLabel: "通知",
        dictValue: "1",
        remark: "",
        listClass: "",
        cssClass: "",
        isDefault: false,
        state: true,
        orderNum: 1,
      },
    });
  });
});
