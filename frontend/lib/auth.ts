/**
 * Token helpers — stores tokens in localStorage (access) and a flag in memory.
 * For production consider httpOnly cookies; this is sufficient for development.
 */

const ACCESS_TOKEN_KEY = "sag_access_token";
const REFRESH_TOKEN_KEY = "sag_refresh_token";

export function saveTokens(accessToken: string, refreshToken: string) {
  localStorage.setItem(ACCESS_TOKEN_KEY, accessToken);
  localStorage.setItem(REFRESH_TOKEN_KEY, refreshToken);
}

export function getAccessToken(): string | null {
  return localStorage.getItem(ACCESS_TOKEN_KEY);
}

export function getRefreshToken(): string | null {
  return localStorage.getItem(REFRESH_TOKEN_KEY);
}

export function clearTokens() {
  localStorage.removeItem(ACCESS_TOKEN_KEY);
  localStorage.removeItem(REFRESH_TOKEN_KEY);
}

export function isLoggedIn(): boolean {
  const token = getAccessToken();
  if (!token) return false;

  try {
    const payload = JSON.parse(atob(token.split(".")[1]));
    // exp is in seconds
    return payload.exp * 1000 > Date.now();
  } catch {
    return false;
  }
}
