import type {
  ActivityLog,
  AddTeamMemberRequest,
  AdminCreateTeamRequest,
  AdminStats,
  AdminUpdateUserRequest,
  AuthResponse,
  CreateIssueRequest,
  CreateSprintRequest,
  CreateTeamRequest,
  EstimateResponse,
  Issue,
  RefineResponse,
  SprintHealthResponse,
  SprintSummary,
  Team,
  TeamMember,
  UpdateIssueRequest,
  User,
} from "@/types";
import { clearAuth, getStoredTeamId, getToken } from "@/lib/auth";

const API_URL = process.env.NEXT_PUBLIC_API_URL ?? "http://localhost:5000";

let currentTeamId: number | null = null;

export function setApiTeamId(teamId: number | null) {
  currentTeamId = teamId;
}

export function getApiTeamId(): number | null {
  return currentTeamId ?? getStoredTeamId();
}

async function request<T>(path: string, options?: RequestInit): Promise<T> {
  const token = getToken();
  const teamId = getApiTeamId();

  const headers: Record<string, string> = {
    "Content-Type": "application/json",
    ...(options?.headers as Record<string, string>),
  };

  if (token) headers.Authorization = `Bearer ${token}`;
  if (teamId && !path.startsWith("/api/auth") && !path.startsWith("/api/admin") && !path.startsWith("/api/teams")) {
    headers["X-Team-Id"] = teamId.toString();
  }

  const res = await fetch(`${API_URL}${path}`, {
    ...options,
    headers,
  });

  if (res.status === 401) {
    clearAuth();
    if (typeof window !== "undefined") {
      const path = window.location.pathname;
      if (!path.startsWith("/login") && !path.startsWith("/register")) {
        window.location.href = "/login";
      }
    }
    throw new Error("Unauthorized");
  }

  if (!res.ok) {
    const text = await res.text();
    let message = text || `Request failed: ${res.status}`;
    try {
      const json = JSON.parse(text);
      if (json.error) message = json.error;
    } catch {
      // use raw text
    }
    throw new Error(message);
  }

  if (res.status === 204) return undefined as T;
  return res.json();
}

export const api = {
  login: (email: string, password: string) =>
    request<AuthResponse>("/api/auth/login", {
      method: "POST",
      body: JSON.stringify({ email, password }),
    }),

  register: (email: string, password: string, fullName: string, teamName?: string) =>
    request<AuthResponse>("/api/auth/register", {
      method: "POST",
      body: JSON.stringify({ email, password, fullName, teamName }),
    }),

  getMe: () => request<User>("/api/auth/me"),

  getTeams: () => request<Team[]>("/api/teams"),
  getTeam: (id: number) => request<Team>(`/api/teams/${id}`),
  createTeam: (data: CreateTeamRequest) =>
    request<Team>("/api/teams", { method: "POST", body: JSON.stringify(data) }),
  getTeamMembers: (teamId: number) => request<TeamMember[]>(`/api/teams/${teamId}/members`),
  addTeamMember: (teamId: number, data: AddTeamMemberRequest) =>
    request<TeamMember>(`/api/teams/${teamId}/members`, {
      method: "POST",
      body: JSON.stringify(data),
    }),
  updateTeamMember: (teamId: number, memberId: number, role: string) =>
    request<void>(`/api/teams/${teamId}/members/${memberId}`, {
      method: "PUT",
      body: JSON.stringify({ role }),
    }),
  removeTeamMember: (teamId: number, memberId: number) =>
    request<void>(`/api/teams/${teamId}/members/${memberId}`, { method: "DELETE" }),

  getIssues: () => request<Issue[]>("/api/issues"),
  getIssue: (id: number) => request<Issue>(`/api/issues/${id}`),
  createIssue: (data: CreateIssueRequest) =>
    request<Issue>("/api/issues", { method: "POST", body: JSON.stringify(data) }),
  updateIssue: (id: number, data: UpdateIssueRequest) =>
    request<Issue>(`/api/issues/${id}`, { method: "PUT", body: JSON.stringify(data) }),
  deleteIssue: (id: number) =>
    request<void>(`/api/issues/${id}`, { method: "DELETE" }),

  refineIssue: (title: string, description?: string) =>
    request<RefineResponse>("/api/ai/refine", {
      method: "POST",
      body: JSON.stringify({ title, description }),
    }),

  estimateIssue: (id: number) =>
    request<EstimateResponse>(`/api/ai/estimate/${id}`, { method: "POST" }),

  getSprints: () => request<SprintSummary[]>("/api/sprints"),
  getActiveSprint: () => request<SprintSummary>("/api/sprints/active"),

  getSprintHealth: (sprintId: number) =>
    request<SprintHealthResponse>(`/api/ai/sprint-health/${sprintId}`, {
      method: "POST",
    }),

  getActivity: () => request<ActivityLog[]>("/api/activity"),

  getAdminStats: () => request<AdminStats>("/api/admin/stats"),
  getAdminUsers: () => request<User[]>("/api/admin/users"),
  updateAdminUser: (userId: number, data: AdminUpdateUserRequest) =>
    request<User>(`/api/admin/users/${userId}`, {
      method: "PUT",
      body: JSON.stringify(data),
    }),
  getAdminTeams: () => request<Team[]>("/api/admin/teams"),
  createAdminTeam: (data: AdminCreateTeamRequest) =>
    request<Team>("/api/admin/teams", { method: "POST", body: JSON.stringify(data) }),
  deleteAdminTeam: (teamId: number) =>
    request<void>(`/api/admin/teams/${teamId}`, { method: "DELETE" }),
  createAdminSprint: (data: CreateSprintRequest) =>
    request<SprintSummary>("/api/admin/sprints", {
      method: "POST",
      body: JSON.stringify(data),
    }),
};

export const HUB_URL = process.env.NEXT_PUBLIC_HUB_URL ?? "http://localhost:5000/hubs/activity";
