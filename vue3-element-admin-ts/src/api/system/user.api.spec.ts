import { beforeEach, describe, expect, it, vi } from "vitest";
import UserAPI from "@/api/system/user.api";
import request from "@/utils/request";
import {
  normalizeUserInfo,
  normalizeUserPageItem,
  normalizeUserProfile,
  serializeUserForm,
  serializeUserProfileForm,
} from "@/types/api/system/user";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("user api", () => {
  beforeEach(() => {
    mockedRequest.mockReset();
  });

  it("should normalize account payload with legacy userName field", async () => {
    mockedRequest.mockResolvedValueOnce({
      userId: "user-1",
      userName: "sampleuser",
      nickname: "Sample",
      avatar: "avatar.png",
      roles: ["admin"],
      perms: ["sys:user:list"],
    });

    const result = await UserAPI.getInfo();

    expect(mockedRequest).toHaveBeenCalledWith({
      url: "/api/app/account",
      method: "get",
    });
    expect(result.username).toBe("sampleuser");
    expect(result.userName).toBe("sampleuser");
    expect(result.nickname).toBe("Sample");
  });

  it("should normalize user list and profile responses", async () => {
    mockedRequest
      .mockResolvedValueOnce({
        totalCount: 1,
        items: [
          {
            id: "user-1",
            userName: "legacy-user",
            nick: "Legacy Nick",
          },
        ],
      })
      .mockResolvedValueOnce({
        userName: "profile-user",
        mobile: 13800138000,
        roleNames: "admin",
      });

    const page = await UserAPI.getPage({ skipCount: 1, maxResultCount: 10 });
    const profile = await UserAPI.getProfile();

    expect(page.items[0].username).toBe("legacy-user");
    expect(page.items[0].userName).toBe("legacy-user");
    expect(page.items[0].nickname).toBe("Legacy Nick");
    expect(page.items[0].name).toBe("legacy-user");

    expect(profile.username).toBe("profile-user");
    expect(profile.userName).toBe("profile-user");
    expect(profile.mobile).toBe("13800138000");
  });

  it("should strip alias-only fields from user write payloads", () => {
    const formPayload = serializeUserForm({
      id: "user-1",
      userName: "legacy-login",
      nickname: "Display Name",
      roleIds: ["role-1"],
      state: true,
    });
    const profilePayload = serializeUserProfileForm({
      userName: "legacy-login",
      nick: "Display Name",
      avatar: "avatar.png",
      gender: 1,
    });

    expect(formPayload).toEqual({
      id: "user-1",
      name: "legacy-login",
      age: undefined,
      username: "legacy-login",
      password: undefined,
      icon: undefined,
      nick: "Display Name",
      email: undefined,
      ip: undefined,
      address: undefined,
      phone: undefined,
      introduction: undefined,
      remark: undefined,
      sex: undefined,
      deptId: undefined,
      postIds: undefined,
      roleIds: ["role-1"],
      state: true,
    });
    expect(profilePayload).toEqual({
      id: undefined,
      username: "legacy-login",
      nickname: "Display Name",
      avatar: "avatar.png",
      gender: 1,
      mobile: undefined,
      email: undefined,
    });
  });

  it("should prefer edited nick over legacy nickname when serializing user forms", () => {
    const formPayload = serializeUserForm({
      id: "user-1",
      username: "sampleuser",
      nickname: "old-nick",
      nick: "new-nick",
      roleIds: ["role-1"],
      postIds: ["post-1"],
      state: true,
    });

    expect(formPayload.nick).toBe("new-nick");
  });

  it("should keep standalone normalization helpers stable", () => {
    expect(
      normalizeUserInfo({
        userName: "u1",
        nick: "Nick",
        roles: [],
        perms: [],
      }).username
    ).toBe("u1");
    expect(
      normalizeUserPageItem({
        id: "user-1",
        username: "u2",
      }).userName
    ).toBe("u2");
    expect(
      normalizeUserProfile({
        userName: "u3",
        mobile: 1,
      }).mobile
    ).toBe("1");
  });
});
