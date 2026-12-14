import { beforeEach, describe, expect, it, vi } from "vitest";
import DeptAPI from "@/api/system/dept.api";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("dept api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("should keep department crud request surface stable", () => {
    DeptAPI.getList({ keywords: "技术" });
    DeptAPI.getOptions();
    DeptAPI.getFormData("dept-1");
    DeptAPI.create({
      deptName: "技术部",
      deptCode: "tech",
      state: true,
      parentId: "0",
      orderNum: 1,
    });
    DeptAPI.update("dept-1", {
      deptName: "技术部",
      deptCode: "tech",
      state: true,
      parentId: "0",
      orderNum: 1,
    });
    DeptAPI.deleteByIds("dept-1,dept-2");

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/dept/list",
      method: "get",
      params: { keywords: "技术" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/dept/options",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/dept/dept-1",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(4, {
      url: "/api/app/dept",
      method: "post",
      data: {
        deptName: "技术部",
        deptCode: "tech",
        state: true,
        parentId: "0",
        orderNum: 1,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(5, {
      url: "/api/app/dept/dept-1",
      method: "put",
      data: {
        deptName: "技术部",
        deptCode: "tech",
        state: true,
        parentId: "0",
        orderNum: 1,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(6, {
      url: "/api/app/dept",
      method: "delete",
      params: { ids: "dept-1,dept-2" },
    });
  });
});
