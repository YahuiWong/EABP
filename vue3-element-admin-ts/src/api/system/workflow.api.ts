import request from "@/utils/request";

const WORKFLOW_BASE_URL = "/api/app/workflow-management";

const WorkflowAPI = {
  getList() {
    return request<any, WorkflowDefinitionVO[]>({
      url: WORKFLOW_BASE_URL,
      method: "get",
    });
  },

  upsert(data: WorkflowDefinitionForm) {
    return request<any, WorkflowDefinitionVO>({
      url: `${WORKFLOW_BASE_URL}/upsert`,
      method: "post",
      data,
    });
  },

  deleteByKey(key: string) {
    return request({
      url: WORKFLOW_BASE_URL,
      method: "delete",
      params: { key },
    });
  },
};

export default WorkflowAPI;

export interface WorkflowDefinitionVO {
  id: string;
  key: string;
  name: string;
  description: string;
  isEnabled: boolean;
  lastModificationTime: string;
}

export interface WorkflowDefinitionForm {
  key: string;
  name: string;
  description: string;
  isEnabled: boolean;
}
