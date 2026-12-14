import request from "@/utils/request";

const TEXT_TEMPLATE_BASE_URL = "/api/app/text-template-management";

const TextTemplateAPI = {
  getDefinitions(keyword?: string) {
    return request<any, TextTemplateDefinitionVO[]>({
      url: `${TEXT_TEMPLATE_BASE_URL}/definitions`,
      method: "get",
      params: { keyword },
    });
  },

  upsertDefinition(data: UpsertTextTemplateDefinitionForm) {
    return request<any, TextTemplateDefinitionVO>({
      url: `${TEXT_TEMPLATE_BASE_URL}/definitions/upsert`,
      method: "post",
      data,
    });
  },

  deleteDefinition(id: string) {
    return request({
      url: `${TEXT_TEMPLATE_BASE_URL}/definitions/${id}`,
      method: "delete",
    });
  },

  getContents(templateName?: string) {
    return request<any, TextTemplateContentVO[]>({
      url: `${TEXT_TEMPLATE_BASE_URL}/contents`,
      method: "get",
      params: { templateName },
    });
  },

  upsertContent(data: UpsertTextTemplateContentForm) {
    return request<any, TextTemplateContentVO>({
      url: `${TEXT_TEMPLATE_BASE_URL}/contents/upsert`,
      method: "post",
      data,
    });
  },

  deleteContent(id: string) {
    return request({
      url: `${TEXT_TEMPLATE_BASE_URL}/contents/${id}`,
      method: "delete",
    });
  },

  render(data: RenderTextTemplateForm) {
    return request<any, RenderedTextTemplateVO>({
      url: `${TEXT_TEMPLATE_BASE_URL}/render`,
      method: "post",
      data,
    });
  },
};

export default TextTemplateAPI;

export interface TextTemplateDefinitionVO {
  id: string;
  name: string;
  displayName: string;
  description?: string;
  isLayout: boolean;
  layout?: string;
  allowedVariables: string[];
  defaultCultureName: string;
  lastModificationTime: string;
}

export interface UpsertTextTemplateDefinitionForm {
  id?: string;
  name: string;
  displayName: string;
  description?: string;
  isLayout: boolean;
  layout?: string;
  allowedVariables?: string[];
  defaultCultureName: string;
}

export interface TextTemplateContentVO {
  id: string;
  templateName: string;
  cultureName: string;
  content: string;
  isInlineLocalized: boolean;
  lastModificationTime: string;
}

export interface UpsertTextTemplateContentForm {
  id?: string;
  templateName: string;
  cultureName: string;
  content: string;
  isInlineLocalized: boolean;
}

export interface RenderTextTemplateForm {
  templateName: string;
  cultureName?: string;
  model?: Record<string, string>;
}

export interface RenderedTextTemplateVO {
  templateName: string;
  cultureName: string;
  content: string;
  isFallback: boolean;
}
