import { beforeEach, describe, expect, it, vi } from "vitest";
import NoticeAPI from "@/api/system/notice.api";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("notice api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("should keep notice queries backward-compatible while freezing crud surface", () => {
    NoticeAPI.getPage({ keywords: "公告" });
    NoticeAPI.getMyNoticePage({ title: "系统公告" });
    NoticeAPI.getFormData("notice-1");
    NoticeAPI.create({ title: "系统公告", type: "System", content: "内容" });
    NoticeAPI.update("notice-1", { title: "系统公告", type: "System", content: "内容" });
    NoticeAPI.deleteByIds("notice-1,notice-2");

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/notice",
      method: "get",
      params: { keywords: "公告", title: "公告" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/notice",
      method: "get",
      params: { title: "系统公告" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/notice/notice-1",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(4, {
      url: "/api/app/notice",
      method: "post",
      data: { title: "系统公告", type: "System", content: "内容" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(5, {
      url: "/api/app/notice/notice-1",
      method: "put",
      data: { title: "系统公告", type: "System", content: "内容" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(6, {
      url: "/api/app/notice",
      method: "delete",
      params: { ids: "notice-1,notice-2" },
    });
  });
});
