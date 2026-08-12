"use client";

import { useDroppable } from "@dnd-kit/core";
import { Plus } from "lucide-react";
import { IssueCard } from "@/components/IssueCard";
import type { Issue, IssueStatus } from "@/types";

interface KanbanColumnProps {
  status: IssueStatus;
  label: string;
  color: string;
  issues: Issue[];
  onIssueClick: (issue: Issue) => void;
  onEstimate: (id: number) => void;
  estimatingId?: number | null;
  onAddClick: () => void;
  canWrite?: boolean;
}

export function KanbanColumn({
  status,
  label,
  color,
  issues,
  onIssueClick,
  onEstimate,
  estimatingId,
  onAddClick,
  canWrite = true,
}: KanbanColumnProps) {
  const { setNodeRef, isOver } = useDroppable({ id: status });

  return (
    <div className="flex min-w-[280px] flex-1 flex-col">
      <div className={`mb-3 flex items-center justify-between border-b-2 pb-2 ${color}`}>
        <div className="flex items-center gap-2">
          <h3 className="text-sm font-semibold text-slate-200">{label}</h3>
          <span className="rounded-full bg-slate-700 px-2 py-0.5 text-xs text-slate-400">
            {issues.length}
          </span>
        </div>
        {status === "Todo" && canWrite && (
          <button
            onClick={onAddClick}
            className="rounded p-1 text-slate-400 transition hover:bg-slate-700 hover:text-white"
            aria-label="Add issue"
          >
            <Plus size={16} />
          </button>
        )}
      </div>

      <div
        ref={setNodeRef}
        className={`flex flex-1 flex-col gap-2 rounded-lg p-1 transition ${
          isOver ? "bg-indigo-500/10 ring-1 ring-indigo-500/40" : ""
        }`}
      >
        {issues.map((issue) => (
          <IssueCard
            key={issue.id}
            issue={issue}
            onClick={() => onIssueClick(issue)}
            onEstimate={onEstimate}
            isEstimating={estimatingId === issue.id}
          />
        ))}
        {issues.length === 0 && (
          <p className="py-8 text-center text-xs text-slate-600">Drop issues here</p>
        )}
      </div>
    </div>
  );
}
