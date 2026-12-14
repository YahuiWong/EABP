import { beforeEach, describe, expect, it, vi } from "vitest";
import TextTemplateAPI from "@/api/system/text-template.api";
import request from "@/utils/request";

vi.mock("@/utils/request", () => ({
  default: vi.fn(),
}));

const mockedRequest = vi.mocked(request);

describe("text template api", () => {
  beforeEach(() => {
    mockedRequest.mockClear();
  });

  it("should call definition and content endpoints", () => {
    TextTemplateAPI.getDefinitions("welcome");
    TextTemplateAPI.upsertDefinition({
      name: "WelcomeEmail",
      displayName: "Welcome Email",
      isLayout: false,
      defaultCultureName: "en",
      description: "demo",
    });
    TextTemplateAPI.upsertContent({
      templateName: "WelcomeEmail",
      cultureName: "en",
      content: "Hello {{Name}}",
      isInlineLocalized: false,
    });

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/text-template-management/definitions",
      method: "get",
      params: { keyword: "welcome" },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(2, {
      url: "/api/app/text-template-management/definitions/upsert",
      method: "post",
      data: {
        name: "WelcomeEmail",
        displayName: "Welcome Email",
        isLayout: false,
        defaultCultureName: "en",
        description: "demo",
      },
    });
    expect(mockedRequest).toHaveBeenNthCalledWith(3, {
      url: "/api/app/text-template-management/contents/upsert",
      method: "post",
      data: {
        templateName: "WelcomeEmail",
        cultureName: "en",
        content: "Hello {{Name}}",
        isInlineLocalized: false,
      },
    });
  });

  it("should call render endpoint", () => {
    TextTemplateAPI.render({
      templateName: "WelcomeEmail",
      cultureName: "zh-Hans",
      model: { Name: "Sample" },
    });

    expect(mockedRequest).toHaveBeenNthCalledWith(1, {
      url: "/api/app/text-template-management/render",
      method: "post",
      data: {
        templateName: "WelcomeEmail",
        cultureName: "zh-Hans",
        model: { Name: "Sample" },
      },
    });
  });
});
