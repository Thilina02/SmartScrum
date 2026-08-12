"use client";

import { ChevronDown, Users } from "lucide-react";
import { useAuth } from "@/context/AuthContext";

export function TeamSwitcher() {
  const { teams, currentTeam, selectTeam } = useAuth();

  if (teams.length === 0) return null;

  return (
    <div className="relative">
      <div className="flex items-center gap-2 rounded-lg border border-slate-700 bg-slate-800/50 px-3 py-1.5">
        <Users size={14} className="text-indigo-400" />
        <select
          value={currentTeam?.id ?? ""}
          onChange={(e) => selectTeam(parseInt(e.target.value, 10))}
          className="cursor-pointer bg-transparent text-sm text-slate-200 focus:outline-none"
        >
          {teams.map((team) => (
            <option key={team.id} value={team.id} className="bg-slate-900">
              {team.name}
              {team.currentUserRole ? ` (${team.currentUserRole})` : ""}
            </option>
          ))}
        </select>
        <ChevronDown size={12} className="text-slate-500" />
      </div>
    </div>
  );
}
