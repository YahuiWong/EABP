import request from "@/utils/request";

const FileAPI = {
  getList(params?: FileListQuery) {
    return request<any, FileListPageResult>({
      url: "/api/app/file",
      method: "get",
      params,
    });
  },

  /**
   * 上传文件
   *
   * @param formData
   */
  upload(formData: FormData) {
    return request<any, Array<FileInfo>>({
      url: "/api/app/file",
      method: "post",
      data: formData,
      headers: {
        "Content-Type": "multipart/form-data",
      },
    });
  },

  /**
   * 上传文件
   */
  uploadFile(file: File) {
    const formData = new FormData();
    formData.append("file", file);
    return request<any, Array<FileInfo>>({
      url: "/api/app/file",
      method: "post",
      data: formData,
      headers: {
        "Content-Type": "multipart/form-data",
      },
    });
  },

  /**
   * 删除文件
   */
  deleteById(id: string) {
    return request({
      url: `/api/app/file/${id}`,
      method: "delete",
    });
  },

  /**
   * 下载文件
   * @param url
   * @param fileName
   */
  download(url: string, fileName?: string) {
    return request({
      url: url,
      method: "get",
      responseType: "blob",
    }).then((res) => {
      const blob = new Blob([res.data]);
      const a = document.createElement("a");
      const url = window.URL.createObjectURL(blob);
      a.href = url;
      a.download = fileName || "下载文件";
      a.click();
      window.URL.revokeObjectURL(url);
    });
  },
};

export default FileAPI;

/**
 * 文件API类型声明
 */
export interface FileInfo {
  /** 文件名 */
  id: string;
  /** 文件路径 */
  filePath: string;
}

export interface FileListQuery {
  keyword?: string;
  skipCount?: number;
  maxResultCount?: number;
}

export interface FileListItem extends FileInfo {
  fileName: string;
  fileSize: number;
  creationTime: string;
}

export interface FileListPageResult {
  totalCount: number;
  items: FileListItem[];
}
