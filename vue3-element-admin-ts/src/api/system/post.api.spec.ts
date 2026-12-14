import { beforeEach, describe, expect, it, vi } from "vitest";
import PostAPI from "@/api/system/post.api";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("post api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("should keep only stable crud request surface", () => {
    PostAPI.getPage({ keywords: "ops" });
    PostAPI.getFormData("post-1");
    PostAPI.getOptions();
    PostAPI.create({ postName: "运营", postCode: "ops", deptIds: [], menuIds: [] });
    PostAPI.update("post-1", { postName: "运营", postCode: "ops", deptIds: [], menuIds: [] });
    PostAPI.deleteByIds("post-1,post-2");

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/post",
      method: "get",
      params: { keywords: "ops", postName: "ops" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/post/post-1",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/post/options",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(4, {
      url: "/api/app/post",
      method: "post",
      data: { postName: "运营", postCode: "ops", deptIds: [], menuIds: [] },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(5, {
      url: "/api/app/post/post-1",
      method: "put",
      data: { postName: "运营", postCode: "ops", deptIds: [], menuIds: [] },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(6, {
      url: "/api/app/post",
      method: "delete",
      params: { ids: "post-1,post-2" },
    });
  });
});
