export type IssueStatus = "Todo" | "InProgress" | "Done";
export type SystemRole = "User" | "Admin";
export type TeamRole = "Viewer" | "Member" | "Lead";

export interface User {
  id: number;
  email: string;
  fullName: string;
  systemRole: SystemRole;
  isActive: boolean;
  createdAt: string;
}

export interface Team {
  id: number;
  name: string;
  description?: string | null;
  createdAt: string;
  memberCount: number;
  currentUserRole?: TeamRole | null;
}

export interface TeamMember {
  id: number;
  userId: number;
  fullName: string;
  email: string;
  role: TeamRole;
  joinedAt: string;
}

export interface AuthResponse {
  token: string;
  user: User;
}

export interface AdminStats {
  totalUsers: number;
  totalTeams: number;
  totalIssues: number;
  totalSprints: number;
  activeUsers: number;
}

export interface Issue {
  id: number;
  title: string;
  description: string;
  acceptanceCriteria?: string | null;
  status: IssueStatus;
  storyPoints?: number | null;
  labels: string[];
  sprintId?: number | null;
  teamId: number;
  assigneeId?: number | null;
  assigneeName?: string | null;
  createdById: number;
  createdByName: string;
  createdAt: string;
  updatedAt: string;
}

export interface SprintSummary {
  id: number;
  name: string;
  startDate: string;
  endDate: string;
  isActive: boolean;
  todoCount: number;
  inProgressCount: number;
  doneCount: number;
  daysRemaining: number;
}

export interface ActivityLog {
  id: number;
  message: string;
  actionType: string;
  issueId?: number | null;
  teamId: number;
  userName?: string | null;
  createdAt: string;
}

export interface RefineResponse {
  title: string;
  description: string;
  acceptanceCriteria: string;
}

export interface EstimateResponse {
  storyPoints: number;
  labels: string[];
}

export interface SprintHealthResponse {
  assessment: string;
  riskLevel: "low" | "medium" | "high" | string;
  recommendations: string[];
}

export interface CreateIssueRequest {
  title: string;
  description?: string;
  sprintId?: number;
  assigneeId?: number;
}

export interface UpdateIssueRequest {
  title?: string;
  description?: string;
  acceptanceCriteria?: string;
  status?: IssueStatus;
  storyPoints?: number;
  labels?: string[];
  sprintId?: number;
  assigneeId?: number;
}

export interface CreateTeamRequest {
  name: string;
  description?: string;
}

export interface AddTeamMemberRequest {
  email: string;
  role: TeamRole;
}

export interface CreateSprintRequest {
  name: string;
  startDate: string;
  endDate: string;
  isActive: boolean;
  teamId: number;
}

export interface AdminUpdateUserRequest {
  fullName?: string;
  systemRole?: SystemRole;
  isActive?: boolean;
}

export interface AdminCreateTeamRequest {
  name: string;
  description?: string;
  leadUserId?: number;
}
