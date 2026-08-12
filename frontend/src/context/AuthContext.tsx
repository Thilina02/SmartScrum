"use client";

import { createContext, useCallback, useContext, useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { api, setApiTeamId } from "@/lib/api";
import {
  clearAuth,
  getStoredTeamId,
  getToken,
  isAdmin,
  setStoredTeamId,
  setToken,
} from "@/lib/auth";
import type { Team, User } from "@/types";

interface AuthContextValue {
  user: User | null;
  teams: Team[];
  currentTeam: Team | null;
  loading: boolean;
  isAdmin: boolean;
  login: (email: string, password: string) => Promise<void>;
  register: (email: string, password: string, fullName: string, teamName?: string) => Promise<void>;
  logout: () => void;
  selectTeam: (teamId: number) => void;
  refreshTeams: () => Promise<void>;
}

const AuthContext = createContext<AuthContextValue | null>(null);

export function AuthProvider({ children }: { children: React.ReactNode }) {
  const router = useRouter();
  const [user, setUser] = useState<User | null>(null);
  const [teams, setTeams] = useState<Team[]>([]);
  const [currentTeam, setCurrentTeam] = useState<Team | null>(null);
  const [loading, setLoading] = useState(true);

  const selectTeam = useCallback((teamId: number) => {
    const team = teams.find((t) => t.id === teamId) ?? null;
    setCurrentTeam(team);
    setApiTeamId(teamId);
    setStoredTeamId(teamId);
  }, [teams]);

  const refreshTeams = useCallback(async () => {
    const teamList = await api.getTeams();
    setTeams(teamList);

    const storedId = getStoredTeamId();
    const team = teamList.find((t) => t.id === storedId) ?? teamList[0] ?? null;
    if (team) {
      setCurrentTeam(team);
      setApiTeamId(team.id);
      setStoredTeamId(team.id);
    }
  }, []);

  useEffect(() => {
    async function init() {
      const token = getToken();
      if (!token) {
        setLoading(false);
        return;
      }
      try {
        const me = await api.getMe();
        setUser(me);
        await refreshTeams();
      } catch {
        clearAuth();
      } finally {
        setLoading(false);
      }
    }
    init();
  }, [refreshTeams]);

  const login = async (email: string, password: string) => {
    const response = await api.login(email, password);
    setToken(response.token);
    setUser(response.user);
    await refreshTeams();
    router.push("/");
  };

  const register = async (email: string, password: string, fullName: string, teamName?: string) => {
    const response = await api.register(email, password, fullName, teamName);
    setToken(response.token);
    setUser(response.user);
    await refreshTeams();
    router.push("/");
  };

  const logout = () => {
    clearAuth();
    setUser(null);
    setTeams([]);
    setCurrentTeam(null);
    setApiTeamId(null);
    router.push("/login");
  };

  return (
    <AuthContext.Provider
      value={{
        user,
        teams,
        currentTeam,
        loading,
        isAdmin: isAdmin(user),
        login,
        register,
        logout,
        selectTeam,
        refreshTeams,
      }}
    >
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error("useAuth must be used within AuthProvider");
  return ctx;
}
