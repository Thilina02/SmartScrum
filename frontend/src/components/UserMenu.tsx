"use client";

import Link from "next/link";
import { LogOut, Shield, User } from "lucide-react";
import { useAuth } from "@/context/AuthContext";

export function UserMenu() {
  const { user, isAdmin, logout } = useAuth();

  if (!user) return null;

  return (
    <div className="flex items-center gap-3">
      {isAdmin && (
        <Link
          href="/admin"
          className="flex items-center gap-1.5 rounded-lg border border-amber-500/30 bg-amber-500/10 px-3 py-1.5 text-xs text-amber-300 hover:bg-amber-500/20"
        >
          <Shield size={14} />
          Admin
        </Link>
      )}
      <div className="flex items-center gap-2 rounded-lg border border-slate-700 bg-slate-800/50 px-3 py-1.5">
        <User size={14} className="text-slate-400" />
        <span className="text-xs text-slate-300">{user.fullName}</span>
        {isAdmin && (
          <span className="rounded bg-amber-500/20 px-1.5 py-0.5 text-[10px] text-amber-300">Admin</span>
        )}
      </div>
      <button
        onClick={logout}
        className="flex items-center gap-1.5 rounded-lg px-2 py-1.5 text-xs text-slate-400 hover:bg-slate-800 hover:text-slate-200"
        title="Sign out"
      >
        <LogOut size={14} />
      </button>
    </div>
  );
}
