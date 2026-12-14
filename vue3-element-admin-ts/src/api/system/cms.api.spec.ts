import { beforeEach, describe, expect, it, vi } from "vitest";
import CmsAPI from "@/api/system/cms.api";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("cms api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("should call cms page endpoints through gateway", () => {
    CmsAPI.getPageList({ skipCount: 1, maxResultCount: 10, keyword: "home" });
    CmsAPI.createPage({
      title: "Home",
      slug: "home",
      content: "<h1>home</h1>",
      isPublished: true,
    });
    CmsAPI.updatePage("page-1", {
      title: "Home-2",
      slug: "home-2",
      content: "<h1>home2</h1>",
      isPublished: false,
    });
    CmsAPI.deletePage("page-1");

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/cms/cms-management/pages",
      method: "get",
      params: { skipCount: 1, maxResultCount: 10, keyword: "home" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/cms/cms-management/pages",
      method: "post",
      data: {
        title: "Home",
        slug: "home",
        content: "<h1>home</h1>",
        isPublished: true,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/cms/cms-management/pages/page-1",
      method: "put",
      data: {
        title: "Home-2",
        slug: "home-2",
        content: "<h1>home2</h1>",
        isPublished: false,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(4, {
      url: "/api/cms/cms-management/pages/page-1",
      method: "delete",
    });
  });

  it("should call cms media endpoints through gateway", () => {
    CmsAPI.getMediaList({ skipCount: 1, maxResultCount: 20 });
    CmsAPI.createMedia({
      fileName: "demo.png",
      blobName: "cms/demo.png",
      mimeType: "image/png",
      size: 1024,
    });
    CmsAPI.deleteMedia("media-1");

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/cms/cms-management/media",
      method: "get",
      params: { skipCount: 1, maxResultCount: 20 },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/cms/cms-management/media",
      method: "post",
      data: {
        fileName: "demo.png",
        blobName: "cms/demo.png",
        mimeType: "image/png",
        size: 1024,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/cms/cms-management/media/media-1",
      method: "delete",
    });
  });

  it("should call cms rating endpoints through gateway", () => {
    CmsAPI.getRatingList({ skipCount: 1, maxResultCount: 20, keyword: "page" });
    CmsAPI.getRating("rating-1");
    CmsAPI.updateRating("rating-1", {
      entityType: "page",
      entityId: "entity-1",
      memberId: "member-1",
      score: 5,
    });
    CmsAPI.deleteRating("rating-1");

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/cms/cms-management/ratings",
      method: "get",
      params: { skipCount: 1, maxResultCount: 20, keyword: "page" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/cms/cms-management/ratings/rating-1",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/cms/cms-management/ratings/rating-1",
      method: "put",
      data: {
        entityType: "page",
        entityId: "entity-1",
        memberId: "member-1",
        score: 5,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(4, {
      url: "/api/cms/cms-management/ratings/rating-1",
      method: "delete",
    });
  });


  it("should call cms comment moderation endpoints through gateway", () => {
    CmsAPI.getCommentList({ skipCount: 1, maxResultCount: 20, keyword: "pending" });
    CmsAPI.approveComment("comment-1");
    CmsAPI.rejectComment("comment-1");

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/cms/cms-management/comments",
      method: "get",
      params: { skipCount: 1, maxResultCount: 20, keyword: "pending" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/cms/cms-management/comments/comment-1/approve",
      method: "post",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/cms/cms-management/comments/comment-1/reject",
      method: "post",
    });
  });


  it("should call cms member endpoints through gateway", () => {
    CmsAPI.getMemberList({ skipCount: 1, maxResultCount: 20, keyword: "member" });
    CmsAPI.createMember({
      displayName: "Member One",
      email: "member.one@example.com",
      isActive: true,
    });
    CmsAPI.updateMember("member-1", {
      displayName: "Member One Updated",
      email: "member.one@example.com",
      isActive: false,
    });
    CmsAPI.deleteMember("member-1");

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/cms/cms-management/members",
      method: "get",
      params: { skipCount: 1, maxResultCount: 20, keyword: "member" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/cms/cms-management/members",
      method: "post",
      data: {
        displayName: "Member One",
        email: "member.one@example.com",
        isActive: true,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/cms/cms-management/members/member-1",
      method: "put",
      data: {
        displayName: "Member One Updated",
        email: "member.one@example.com",
        isActive: false,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(4, {
      url: "/api/cms/cms-management/members/member-1",
      method: "delete",
    });
  });
});
