import { STORAGE_KEYS } from "@/constants";

function getAccessToken(): string {
  return localStorage.getItem(STORAGE_KEYS.ACCESS_TOKEN) || "";
}

function setAccessToken(token: string) {
  localStorage.setItem(STORAGE_KEYS.ACCESS_TOKEN, token);
}

function getRefreshToken(): string {
  return localStorage.getItem(STORAGE_KEYS.REFRESH_TOKEN) || "";
}

function setRefreshToken(token: string) {
  localStorage.setItem(STORAGE_KEYS.REFRESH_TOKEN, token);
}

function clearToken() {
  localStorage.removeItem(STORAGE_KEYS.ACCESS_TOKEN);
  localStorage.removeItem(STORAGE_KEYS.REFRESH_TOKEN);
}

export { getAccessToken, setAccessToken, clearToken, getRefreshToken, setRefreshToken };
