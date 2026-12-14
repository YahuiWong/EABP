import { beforeEach, describe, expect, it, vi } from "vitest";
import DictAPI from "@/api/system/dict.api";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("dict api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("should keep dictionary type crud request surface stable", () => {
    DictAPI.getPage({ dictName: "系统" });
    DictAPI.getFormData("dict-1");
    DictAPI.create({
      creatorId: "",
      dictName: "系统字典",
      dictType: "system",
      remark: "",
      state: true,
    });
    DictAPI.update("dict-1", {
      creatorId: "",
      dictName: "系统字典",
      dictType: "system",
      remark: "",
      state: true,
    });
    DictAPI.deleteByIds("dict-1,dict-2");

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/dictionary-type",
      method: "get",
      params: { dictName: "系统" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/dictionary-type/dict-1",
      method: "get",
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/dictionary-type",
      method: "post",
      data: {
        creatorId: "",
        dictName: "系统字典",
        dictType: "system",
        remark: "",
        state: true,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(4, {
      url: "/api/app/dictionary-type/dict-1",
      method: "put",
      data: {
        creatorId: "",
        dictName: "系统字典",
        dictType: "system",
        remark: "",
        state: true,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(5, {
      url: "/api/app/dictionary-type",
      method: "delete",
      params: { ids: "dict-1,dict-2" },
    });
  });

  it("should normalize dict item requests with stable dictType and delete params", () => {
    DictAPI.getDictItemPage("system", {
      dictType: "",
      dictLabel: "标签",
      dictValue: "",
    });
    DictAPI.createDictItem("system", {
      orderNum: 1,
      remark: "",
      listClass: "",
      cssClass: "",
      dictType: "",
      dictLabel: "标签",
      dictValue: "value",
      isDefault: false,
      state: true,
    });
    DictAPI.updateDictItem("system", "item-1", {
      orderNum: 1,
      remark: "",
      listClass: "",
      cssClass: "",
      dictType: "",
      dictLabel: "标签",
      dictValue: "value",
      isDefault: false,
      state: true,
    });
    DictAPI.deleteDictItems("item-1,item-2");

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/dictionary",
      method: "get",
      params: {
        dictType: "system",
        dictLabel: "标签",
        dictValue: "",
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/dictionary",
      method: "post",
      data: {
        orderNum: 1,
        remark: "",
        listClass: "",
        cssClass: "",
        dictType: "system",
        dictLabel: "标签",
        dictValue: "value",
        isDefault: false,
        state: true,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/dictionary/item-1",
      method: "put",
      data: {
        orderNum: 1,
        remark: "",
        listClass: "",
        cssClass: "",
        dictType: "system",
        dictLabel: "标签",
        dictValue: "value",
        isDefault: false,
        state: true,
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(4, {
      url: "/api/app/dictionary",
      method: "delete",
      params: { ids: "item-1,item-2" },
    });
  });
});
