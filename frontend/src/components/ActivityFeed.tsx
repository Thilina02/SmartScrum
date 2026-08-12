"use client";

import { Activity, Bot, Circle } from "lucide-react";
import type { ActivityLog } from "@/types";
import { formatRelativeTime } from "@/lib/utils";

interface ActivityFeedProps {
  activities: ActivityLog[];
}

const actionIcons: Record<string, string> = {
  create: "text-emerald-400",
  update: "text-blue-400",
  move: "text-amber-400",
  delete: "text-red-400",
  ai_estimate: "text-violet-400",
  ai_auto: "text-violet-400",
  system: "text-indigo-400",
};

export function ActivityFeed({ activities }: ActivityFeedProps) {
  return (
    <aside className="flex h-full w-72 flex-col border-l border-slate-800 bg-slate-900/50">
      <div className="flex items-center gap-2 border-b border-slate-800 px-4 py-3">
        <Activity size={16} className="text-indigo-400" />
        <h2 className="text-sm font-semibold text-slate-200">Activity Feed</h2>
        <span className="ml-auto flex items-center gap-1 text-[10px] text-emerald-400">
          <Circle size={6} className="fill-emerald-400" />
          Live
        </span>
      </div>

      <div className="flex-1 overflow-y-auto p-3">
        {activities.length === 0 ? (
          <p className="py-4 text-center text-xs text-slate-600">No activity yet</p>
        ) : (
          <ul className="space-y-3">
            {activities.map((activity) => (
              <li
                key={activity.id}
                className="rounded-lg border border-slate-800 bg-slate-800/40 p-2.5"
              >
                <div className="flex items-start gap-2">
                  {activity.actionType.startsWith("ai") ? (
                    <Bot size={12} className="mt-0.5 shrink-0 text-violet-400" />
                  ) : (
                    <Circle
                      size={8}
                      className={`mt-1 shrink-0 fill-current ${actionIcons[activity.actionType] ?? "text-slate-500"}`}
                    />
                  )}
                  <div className="min-w-0">
                    <p className="text-xs leading-relaxed text-slate-300">{activity.message}</p>
                    <p className="mt-1 text-[10px] text-slate-600">
                      {activity.userName && <span className="text-slate-500">{activity.userName} · </span>}
                      {formatRelativeTime(activity.createdAt)}
                    </p>
                  </div>
                </div>
              </li>
            ))}
          </ul>
        )}
      </div>
    </aside>
  );
}
