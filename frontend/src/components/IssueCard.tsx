"use client";

import { useDraggable } from "@dnd-kit/core";
import { Sparkles, GripVertical } from "lucide-react";
import type { Issue } from "@/types";
import { labelColor } from "@/lib/utils";

interface IssueCardProps {
  issue: Issue;
  onClick: () => void;
  onEstimate: (id: number) => void;
  isEstimating?: boolean;
}

export function IssueCard({ issue, onClick, onEstimate, isEstimating }: IssueCardProps) {
  const { attributes, listeners, setNodeRef, transform, isDragging } = useDraggable({
    id: issue.id.toString(),
    data: { issue },
  });

  const style = transform
    ? { transform: `translate3d(${transform.x}px, ${transform.y}px, 0)` }
    : undefined;

  return (
    <div
      ref={setNodeRef}
      style={style}
      className={`group rounded-lg border border-slate-700/60 bg-slate-800/80 p-3 shadow-sm transition hover:border-slate-600 hover:bg-slate-800 ${
        isDragging ? "opacity-50 ring-2 ring-indigo-500" : ""
      }`}
    >
      <div className="flex items-start gap-2">
        <button
          {...listeners}
          {...attributes}
          className="mt-0.5 cursor-grab text-slate-500 hover:text-slate-300 active:cursor-grabbing"
          aria-label="Drag issue"
        >
          <GripVertical size={14} />
        </button>
        <button onClick={onClick} className="flex-1 text-left">
          <p className="text-sm font-medium text-slate-100">{issue.title}</p>
          {issue.description && (
            <p className="mt-1 line-clamp-2 text-xs text-slate-400">{issue.description}</p>
          )}
        </button>
      </div>

      <div className="mt-3 flex flex-wrap items-center gap-1.5">
        {issue.assigneeName && (
          <span className="rounded bg-slate-700 px-1.5 py-0.5 text-[10px] text-slate-300">
            {issue.assigneeName}
          </span>
        )}
        {issue.storyPoints != null && (
          <span className="rounded bg-indigo-500/20 px-1.5 py-0.5 text-xs font-semibold text-indigo-300">
            {issue.storyPoints} pts
          </span>
        )}
        {issue.labels.map((label) => (
          <span
            key={label}
            className={`rounded px-1.5 py-0.5 text-[10px] font-medium ${labelColor(label)}`}
          >
            {label}
          </span>
        ))}
        <button
          onClick={(e) => {
            e.stopPropagation();
            onEstimate(issue.id);
          }}
          disabled={isEstimating}
          className="ml-auto flex items-center gap-1 rounded px-1.5 py-0.5 text-[10px] text-violet-400 opacity-0 transition hover:bg-violet-500/10 group-hover:opacity-100 disabled:opacity-50"
          title="AI Estimate & Label"
        >
          <Sparkles size={10} />
          {isEstimating ? "..." : "AI"}
        </button>
      </div>
    </div>
  );
}
