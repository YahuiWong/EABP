import "axios";

declare module "axios" {
  interface AxiosRequestConfig {
    silentError?: boolean;
  }

  interface InternalAxiosRequestConfig {
    silentError?: boolean;
  }
}
