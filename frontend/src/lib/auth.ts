import type { TeamRole } from "@/types";

const TOKEN_KEY = "smartscrum_token";
const TEAM_KEY = "smartscrum_team_id";

export function getToken(): string | null {
  if (typeof window === "undefined") return null;
  return localStorage.getItem(TOKEN_KEY);
}

export function setToken(token: string): void {
  localStorage.setItem(TOKEN_KEY, token);
}

export function clearToken(): void {
  localStorage.removeItem(TOKEN_KEY);
}

export function getStoredTeamId(): number | null {
  if (typeof window === "undefined") return null;
  const id = localStorage.getItem(TEAM_KEY);
  return id ? parseInt(id, 10) : null;
}

export function setStoredTeamId(teamId: number): void {
  localStorage.setItem(TEAM_KEY, teamId.toString());
}

export function clearStoredTeamId(): void {
  localStorage.removeItem(TEAM_KEY);
}

export function clearAuth(): void {
  clearToken();
  clearStoredTeamId();
}

export function isAdmin(user: { systemRole: string } | null): boolean {
  return user?.systemRole === "Admin";
}

export function canWriteTeam(role?: TeamRole | null, isSystemAdmin = false): boolean {
  return isSystemAdmin || role === "Lead" || role === "Member";
}

export function canManageTeam(role?: TeamRole | null, isSystemAdmin = false): boolean {
  return isSystemAdmin || role === "Lead";
}
