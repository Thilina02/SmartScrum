"use client";

import { AlertTriangle, CheckCircle, Loader2, Sparkles } from "lucide-react";
import type { SprintHealthResponse, SprintSummary } from "@/types";
import { cn, riskColor } from "@/lib/utils";

interface SprintHealthPanelProps {
  sprint: SprintSummary | null;
  health: SprintHealthResponse | null;
  loading: boolean;
  onAnalyze: () => void;
}

export function SprintHealthPanel({ sprint, health, loading, onAnalyze }: SprintHealthPanelProps) {
  if (!sprint) return null;

  const total = sprint.todoCount + sprint.inProgressCount + sprint.doneCount;
  const progress = total > 0 ? Math.round((sprint.doneCount / total) * 100) : 0;

  return (
    <div className="rounded-xl border border-slate-800 bg-slate-900/60 p-4">
      <div className="flex items-start justify-between gap-4">
        <div>
          <h2 className="text-sm font-semibold text-slate-200">{sprint.name}</h2>
          <p className="mt-0.5 text-xs text-slate-500">
            {sprint.daysRemaining} days remaining · {progress}% complete
          </p>
        </div>
        <button
          onClick={onAnalyze}
          disabled={loading}
          className="flex items-center gap-1.5 rounded-lg bg-violet-600 px-3 py-1.5 text-xs font-medium text-white transition hover:bg-violet-500 disabled:opacity-50"
        >
          {loading ? <Loader2 size={12} className="animate-spin" /> : <Sparkles size={12} />}
          Sprint Health AI
        </button>
      </div>

      <div className="mt-3 flex gap-3">
        {[
          { label: "To Do", count: sprint.todoCount, color: "bg-slate-500" },
          { label: "In Progress", count: sprint.inProgressCount, color: "bg-blue-500" },
          { label: "Done", count: sprint.doneCount, color: "bg-emerald-500" },
        ].map((stat) => (
          <div key={stat.label} className="flex-1 rounded-lg bg-slate-800/60 p-2 text-center">
            <p className="text-lg font-bold text-slate-100">{stat.count}</p>
            <p className="text-[10px] text-slate-500">{stat.label}</p>
            <div className={`mx-auto mt-1 h-1 w-8 rounded ${stat.color}`} />
          </div>
        ))}
      </div>

      {health && (
        <div className="mt-4 space-y-3 border-t border-slate-800 pt-4">
          <div className="flex items-start gap-2">
            {health.riskLevel === "low" ? (
              <CheckCircle size={16} className="mt-0.5 shrink-0 text-emerald-400" />
            ) : (
              <AlertTriangle size={16} className="mt-0.5 shrink-0 text-amber-400" />
            )}
            <p className="text-sm leading-relaxed text-slate-300">{health.assessment}</p>
          </div>

          <span
            className={cn(
              "inline-block rounded-full border px-2.5 py-0.5 text-[10px] font-semibold uppercase tracking-wide",
              riskColor(health.riskLevel)
            )}
          >
            Risk: {health.riskLevel}
          </span>

          {health.recommendations.length > 0 && (
            <ul className="space-y-1">
              {health.recommendations.map((rec, i) => (
                <li key={i} className="flex items-start gap-2 text-xs text-slate-400">
                  <span className="text-indigo-400">→</span>
                  {rec}
                </li>
              ))}
            </ul>
          )}
        </div>
      )}
    </div>
  );
}
