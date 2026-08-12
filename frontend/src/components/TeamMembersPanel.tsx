"use client";

import { useEffect, useState } from "react";
import { Loader2, Plus, Trash2, Users, X } from "lucide-react";
import { api } from "@/lib/api";
import { canManageTeam } from "@/lib/auth";
import { useAuth } from "@/context/AuthContext";
import type { TeamMember, TeamRole } from "@/types";

interface TeamMembersPanelProps {
  onClose: () => void;
}

export function TeamMembersPanel({ onClose }: TeamMembersPanelProps) {
  const { currentTeam, isAdmin, refreshTeams } = useAuth();
  const [members, setMembers] = useState<TeamMember[]>([]);
  const [loading, setLoading] = useState(true);
  const [email, setEmail] = useState("");
  const [role, setRole] = useState<TeamRole>("Member");
  const [error, setError] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);

  const canManage = canManageTeam(currentTeam?.currentUserRole, isAdmin);

  useEffect(() => {
    if (!currentTeam) return;
    api.getTeamMembers(currentTeam.id)
      .then(setMembers)
      .catch(console.error)
      .finally(() => setLoading(false));
  }, [currentTeam]);

  const handleAdd = async () => {
    if (!currentTeam || !email.trim()) return;
    setAdding(true);
    setError(null);
    try {
      const member = await api.addTeamMember(currentTeam.id, { email: email.trim(), role });
      setMembers((prev) => [...prev, member]);
      setEmail("");
      await refreshTeams();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Failed to add member");
    } finally {
      setAdding(false);
    }
  };

  const handleRoleChange = async (memberId: number, newRole: TeamRole) => {
    if (!currentTeam) return;
    try {
      await api.updateTeamMember(currentTeam.id, memberId, newRole);
      setMembers((prev) => prev.map((m) => (m.id === memberId ? { ...m, role: newRole } : m)));
    } catch (err) {
      console.error(err);
    }
  };

  const handleRemove = async (memberId: number) => {
    if (!currentTeam || !confirm("Remove this member?")) return;
    try {
      await api.removeTeamMember(currentTeam.id, memberId);
      setMembers((prev) => prev.filter((m) => m.id !== memberId));
      await refreshTeams();
    } catch (err) {
      console.error(err);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/60 p-4 backdrop-blur-sm">
      <div className="w-full max-w-lg rounded-xl border border-slate-700 bg-slate-900 shadow-2xl">
        <div className="flex items-center justify-between border-b border-slate-800 px-5 py-4">
          <div className="flex items-center gap-2">
            <Users size={16} className="text-indigo-400" />
            <h2 className="text-base font-semibold text-slate-100">
              {currentTeam?.name} — Members
            </h2>
          </div>
          <button onClick={onClose} className="text-slate-500 hover:text-slate-300">
            <X size={18} />
          </button>
        </div>

        <div className="p-5">
          {error && (
            <div className="mb-3 rounded-lg border border-red-500/30 bg-red-500/10 px-3 py-2 text-xs text-red-300">
              {error}
            </div>
          )}

          {canManage && (
            <div className="mb-4 flex gap-2">
              <input
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="user@email.com"
                className="flex-1 rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm text-slate-100 focus:border-indigo-500 focus:outline-none"
              />
              <select
                value={role}
                onChange={(e) => setRole(e.target.value as TeamRole)}
                className="rounded-lg border border-slate-700 bg-slate-800 px-2 py-2 text-sm text-slate-100"
              >
                <option value="Member">Member</option>
                <option value="Lead">Lead</option>
                <option value="Viewer">Viewer</option>
              </select>
              <button
                onClick={handleAdd}
                disabled={adding || !email.trim()}
                className="flex items-center gap-1 rounded-lg bg-indigo-600 px-3 py-2 text-sm text-white hover:bg-indigo-500 disabled:opacity-50"
              >
                {adding ? <Loader2 size={14} className="animate-spin" /> : <Plus size={14} />}
                Add
              </button>
            </div>
          )}

          {loading ? (
            <div className="flex justify-center py-8">
              <Loader2 className="animate-spin text-indigo-400" size={20} />
            </div>
          ) : (
            <div className="space-y-2">
              {members.map((member) => (
                <div
                  key={member.id}
                  className="flex items-center justify-between rounded-lg border border-slate-800 bg-slate-950 px-3 py-2"
                >
                  <div>
                    <p className="text-sm text-slate-200">{member.fullName}</p>
                    <p className="text-xs text-slate-500">{member.email}</p>
                  </div>
                  <div className="flex items-center gap-2">
                    {canManage ? (
                      <select
                        value={member.role}
                        onChange={(e) => handleRoleChange(member.id, e.target.value as TeamRole)}
                        className="rounded border border-slate-700 bg-slate-800 px-2 py-1 text-xs text-slate-300"
                      >
                        <option value="Lead">Lead</option>
                        <option value="Member">Member</option>
                        <option value="Viewer">Viewer</option>
                      </select>
                    ) : (
                      <span className="rounded bg-slate-800 px-2 py-1 text-xs text-slate-400">
                        {member.role}
                      </span>
                    )}
                    {canManage && (
                      <button
                        onClick={() => handleRemove(member.id)}
                        className="text-red-400 hover:text-red-300"
                      >
                        <Trash2 size={14} />
                      </button>
                    )}
                  </div>
                </div>
              ))}
            </div>
          )}
        </div>
      </div>
    </div>
  );
}
