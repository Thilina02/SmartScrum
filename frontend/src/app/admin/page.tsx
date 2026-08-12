"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { useRouter } from "next/navigation";
import {
  ArrowLeft,
  Building2,
  Calendar,
  Loader2,
  Shield,
  Trash2,
  Users,
} from "lucide-react";
import { api } from "@/lib/api";
import { useAuth } from "@/context/AuthContext";
import type { AdminStats, Team, User } from "@/types";

export default function AdminPage() {
  const { user, isAdmin, loading: authLoading } = useAuth();
  const router = useRouter();
  const [stats, setStats] = useState<AdminStats | null>(null);
  const [users, setUsers] = useState<User[]>([]);
  const [teams, setTeams] = useState<Team[]>([]);
  const [loading, setLoading] = useState(true);
  const [tab, setTab] = useState<"users" | "teams" | "sprints">("users");

  const [newTeamName, setNewTeamName] = useState("");
  const [newSprintName, setNewSprintName] = useState("");
  const [sprintTeamId, setSprintTeamId] = useState<number | "">("");

  useEffect(() => {
    if (!authLoading && !user) router.replace("/login");
    if (!authLoading && user && !isAdmin) router.replace("/");
  }, [authLoading, user, isAdmin, router]);

  useEffect(() => {
    if (!isAdmin) return;
    Promise.all([api.getAdminStats(), api.getAdminUsers(), api.getAdminTeams()])
      .then(([s, u, t]) => {
        setStats(s);
        setUsers(u);
        setTeams(t);
        if (t.length > 0) setSprintTeamId(t[0].id);
      })
      .catch(console.error)
      .finally(() => setLoading(false));
  }, [isAdmin]);

  const toggleUserActive = async (u: User) => {
    const updated = await api.updateAdminUser(u.id, { isActive: !u.isActive });
    setUsers((prev) => prev.map((x) => (x.id === u.id ? updated : x)));
  };

  const toggleUserRole = async (u: User) => {
    const newRole = u.systemRole === "Admin" ? "User" : "Admin";
    const updated = await api.updateAdminUser(u.id, { systemRole: newRole });
    setUsers((prev) => prev.map((x) => (x.id === u.id ? updated : x)));
  };

  const createTeam = async () => {
    if (!newTeamName.trim()) return;
    const team = await api.createAdminTeam({ name: newTeamName.trim() });
    setTeams((prev) => [...prev, team]);
    setNewTeamName("");
  };

  const deleteTeam = async (teamId: number) => {
    if (!confirm("Delete this team and all its data?")) return;
    await api.deleteAdminTeam(teamId);
    setTeams((prev) => prev.filter((t) => t.id !== teamId));
  };

  const createSprint = async () => {
    if (!newSprintName.trim() || !sprintTeamId) return;
    const now = new Date();
    const end = new Date(now);
    end.setDate(end.getDate() + 14);
    await api.createAdminSprint({
      name: newSprintName.trim(),
      startDate: now.toISOString(),
      endDate: end.toISOString(),
      isActive: true,
      teamId: sprintTeamId as number,
    });
    setNewSprintName("");
    alert("Sprint created");
  };

  if (authLoading || loading) {
    return (
      <div className="flex h-screen items-center justify-center bg-slate-950">
        <Loader2 className="animate-spin text-indigo-400" size={24} />
      </div>
    );
  }

  if (!isAdmin) return null;

  return (
    <div className="min-h-screen bg-slate-950 text-slate-100">
      <header className="flex items-center justify-between border-b border-slate-800 px-6 py-4">
        <div className="flex items-center gap-4">
          <Link href="/" className="text-slate-400 hover:text-slate-200">
            <ArrowLeft size={20} />
          </Link>
          <div className="flex items-center gap-2">
            <Shield className="text-amber-400" size={20} />
            <h1 className="text-lg font-bold">Admin Panel</h1>
          </div>
        </div>
      </header>

      {stats && (
        <div className="grid grid-cols-2 gap-4 p-6 md:grid-cols-5">
          {[
            { label: "Users", value: stats.totalUsers, icon: Users },
            { label: "Active", value: stats.activeUsers, icon: Users },
            { label: "Teams", value: stats.totalTeams, icon: Building2 },
            { label: "Issues", value: stats.totalIssues, icon: Calendar },
            { label: "Sprints", value: stats.totalSprints, icon: Calendar },
          ].map(({ label, value, icon: Icon }) => (
            <div key={label} className="rounded-xl border border-slate-800 bg-slate-900 p-4">
              <div className="flex items-center gap-2 text-xs text-slate-500">
                <Icon size={14} />
                {label}
              </div>
              <p className="mt-1 text-2xl font-bold text-slate-100">{value}</p>
            </div>
          ))}
        </div>
      )}

      <div className="border-b border-slate-800 px-6">
        <div className="flex gap-4">
          {(["users", "teams", "sprints"] as const).map((t) => (
            <button
              key={t}
              onClick={() => setTab(t)}
              className={`border-b-2 px-1 py-3 text-sm capitalize ${
                tab === t
                  ? "border-indigo-500 text-indigo-400"
                  : "border-transparent text-slate-500 hover:text-slate-300"
              }`}
            >
              {t}
            </button>
          ))}
        </div>
      </div>

      <div className="p-6">
        {tab === "users" && (
          <div className="overflow-hidden rounded-xl border border-slate-800">
            <table className="w-full text-sm">
              <thead className="bg-slate-900 text-left text-xs text-slate-500">
                <tr>
                  <th className="px-4 py-3">Name</th>
                  <th className="px-4 py-3">Email</th>
                  <th className="px-4 py-3">Role</th>
                  <th className="px-4 py-3">Status</th>
                  <th className="px-4 py-3">Actions</th>
                </tr>
              </thead>
              <tbody>
                {users.map((u) => (
                  <tr key={u.id} className="border-t border-slate-800">
                    <td className="px-4 py-3">{u.fullName}</td>
                    <td className="px-4 py-3 text-slate-400">{u.email}</td>
                    <td className="px-4 py-3">
                      <span
                        className={`rounded px-2 py-0.5 text-xs ${
                          u.systemRole === "Admin"
                            ? "bg-amber-500/20 text-amber-300"
                            : "bg-slate-800 text-slate-400"
                        }`}
                      >
                        {u.systemRole}
                      </span>
                    </td>
                    <td className="px-4 py-3">
                      <span
                        className={`rounded px-2 py-0.5 text-xs ${
                          u.isActive ? "bg-green-500/20 text-green-300" : "bg-red-500/20 text-red-300"
                        }`}
                      >
                        {u.isActive ? "Active" : "Inactive"}
                      </span>
                    </td>
                    <td className="px-4 py-3">
                      <div className="flex gap-2">
                        <button
                          onClick={() => toggleUserRole(u)}
                          className="text-xs text-indigo-400 hover:text-indigo-300"
                        >
                          Toggle Role
                        </button>
                        <button
                          onClick={() => toggleUserActive(u)}
                          className="text-xs text-slate-400 hover:text-slate-200"
                        >
                          {u.isActive ? "Deactivate" : "Activate"}
                        </button>
                      </div>
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}

        {tab === "teams" && (
          <div>
            <div className="mb-4 flex gap-2">
              <input
                value={newTeamName}
                onChange={(e) => setNewTeamName(e.target.value)}
                placeholder="New team name"
                className="rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
              />
              <button
                onClick={createTeam}
                className="rounded-lg bg-indigo-600 px-4 py-2 text-sm hover:bg-indigo-500"
              >
                Create Team
              </button>
            </div>
            <div className="space-y-2">
              {teams.map((team) => (
                <div
                  key={team.id}
                  className="flex items-center justify-between rounded-lg border border-slate-800 bg-slate-900 px-4 py-3"
                >
                  <div>
                    <p className="font-medium">{team.name}</p>
                    <p className="text-xs text-slate-500">{team.memberCount} members</p>
                  </div>
                  <button
                    onClick={() => deleteTeam(team.id)}
                    className="text-red-400 hover:text-red-300"
                  >
                    <Trash2 size={16} />
                  </button>
                </div>
              ))}
            </div>
          </div>
        )}

        {tab === "sprints" && (
          <div className="max-w-md space-y-4">
            <p className="text-sm text-slate-400">Create a new sprint for a team (admin only).</p>
            <input
              value={newSprintName}
              onChange={(e) => setNewSprintName(e.target.value)}
              placeholder="Sprint name"
              className="w-full rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm focus:border-indigo-500 focus:outline-none"
            />
            <select
              value={sprintTeamId}
              onChange={(e) => setSprintTeamId(parseInt(e.target.value, 10))}
              className="w-full rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm"
            >
              {teams.map((t) => (
                <option key={t.id} value={t.id}>
                  {t.name}
                </option>
              ))}
            </select>
            <button
              onClick={createSprint}
              className="rounded-lg bg-indigo-600 px-4 py-2 text-sm hover:bg-indigo-500"
            >
              Create Sprint
            </button>
          </div>
        )}
      </div>
    </div>
  );
}
