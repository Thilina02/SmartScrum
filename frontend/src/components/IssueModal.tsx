"use client";

import { useEffect, useState } from "react";
import { Loader2, Sparkles, Trash2, X } from "lucide-react";
import { api } from "@/lib/api";
import type { Issue, IssueStatus, TeamMember } from "@/types";

interface IssueModalProps {
  issue?: Issue | null;
  sprintId?: number;
  teamId: number;
  onClose: () => void;
  onSaved: () => void;
}

export function IssueModal({ issue, sprintId, teamId, onClose, onSaved }: IssueModalProps) {
  const isEdit = !!issue;
  const [title, setTitle] = useState(issue?.title ?? "");
  const [description, setDescription] = useState(issue?.description ?? "");
  const [acceptanceCriteria, setAcceptanceCriteria] = useState(issue?.acceptanceCriteria ?? "");
  const [status, setStatus] = useState<IssueStatus>(issue?.status ?? "Todo");
  const [assigneeId, setAssigneeId] = useState<number | "">(issue?.assigneeId ?? "");
  const [members, setMembers] = useState<TeamMember[]>([]);
  const [saving, setSaving] = useState(false);
  const [refining, setRefining] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    api.getTeamMembers(teamId).then(setMembers).catch(console.error);
  }, [teamId]);

  useEffect(() => {
    const handleKey = (e: KeyboardEvent) => {
      if (e.key === "Escape") onClose();
    };
    window.addEventListener("keydown", handleKey);
    return () => window.removeEventListener("keydown", handleKey);
  }, [onClose]);

  const handleRefine = async () => {
    if (!title.trim()) return;
    setRefining(true);
    setError(null);
    try {
      const result = await api.refineIssue(title, description);
      setTitle(result.title);
      setDescription(result.description);
      setAcceptanceCriteria(result.acceptanceCriteria);
    } catch (err) {
      setError(err instanceof Error ? err.message : "AI refine failed");
    } finally {
      setRefining(false);
    }
  };

  const handleSave = async () => {
    if (!title.trim()) return;
    setSaving(true);
    setError(null);
    try {
      const assignee = assigneeId === "" ? undefined : assigneeId;
      if (isEdit && issue) {
        await api.updateIssue(issue.id, {
          title,
          description,
          acceptanceCriteria,
          status,
          assigneeId: assignee,
        });
      } else {
        await api.createIssue({ title, description, sprintId, assigneeId: assignee });
      }
      onSaved();
      onClose();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Save failed");
    } finally {
      setSaving(false);
    }
  };

  const handleDelete = async () => {
    if (!issue || !confirm("Delete this issue?")) return;
    setSaving(true);
    try {
      await api.deleteIssue(issue.id);
      onSaved();
      onClose();
    } catch (err) {
      setError(err instanceof Error ? err.message : "Delete failed");
    } finally {
      setSaving(false);
    }
  };

  return (
    <div className="fixed inset-0 z-50 flex items-center justify-center bg-black/60 p-4 backdrop-blur-sm">
      <div className="w-full max-w-lg rounded-xl border border-slate-700 bg-slate-900 shadow-2xl">
        <div className="flex items-center justify-between border-b border-slate-800 px-5 py-4">
          <h2 className="text-base font-semibold text-slate-100">
            {isEdit ? `Issue #${issue?.id}` : "New Issue"}
          </h2>
          <button onClick={onClose} className="text-slate-500 hover:text-slate-300">
            <X size={18} />
          </button>
        </div>

        <div className="space-y-4 p-5">
          {error && (
            <div className="rounded-lg border border-red-500/30 bg-red-500/10 px-3 py-2 text-xs text-red-300">
              {error}
            </div>
          )}

          <div>
            <div className="mb-1.5 flex items-center justify-between">
              <label className="text-xs font-medium text-slate-400">Title</label>
              {!isEdit && (
                <button
                  onClick={handleRefine}
                  disabled={refining || !title.trim()}
                  className="flex items-center gap-1 text-xs text-violet-400 hover:text-violet-300 disabled:opacity-50"
                >
                  {refining ? (
                    <Loader2 size={12} className="animate-spin" />
                  ) : (
                    <Sparkles size={12} />
                  )}
                  AI Refine
                </button>
              )}
            </div>
            <input
              value={title}
              onChange={(e) => setTitle(e.target.value)}
              placeholder="e.g. Fix login page"
              className="w-full rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm text-slate-100 placeholder:text-slate-600 focus:border-indigo-500 focus:outline-none"
            />
          </div>

          <div>
            <label className="mb-1.5 block text-xs font-medium text-slate-400">
              Description / User Story
            </label>
            <textarea
              value={description}
              onChange={(e) => setDescription(e.target.value)}
              rows={3}
              placeholder="As a user, I want..."
              className="w-full resize-none rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm text-slate-100 placeholder:text-slate-600 focus:border-indigo-500 focus:outline-none"
            />
          </div>

          <div>
            <label className="mb-1.5 block text-xs font-medium text-slate-400">
              Acceptance Criteria
            </label>
            <textarea
              value={acceptanceCriteria}
              onChange={(e) => setAcceptanceCriteria(e.target.value)}
              rows={4}
              placeholder="Technical acceptance criteria..."
              className="w-full resize-none rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm text-slate-100 placeholder:text-slate-600 focus:border-indigo-500 focus:outline-none"
            />
          </div>

          <div>
            <label className="mb-1.5 block text-xs font-medium text-slate-400">Assignee</label>
            <select
              value={assigneeId}
              onChange={(e) => setAssigneeId(e.target.value ? parseInt(e.target.value, 10) : "")}
              className="w-full rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm text-slate-100 focus:border-indigo-500 focus:outline-none"
            >
              <option value="">Unassigned</option>
              {members.map((m) => (
                <option key={m.userId} value={m.userId}>
                  {m.fullName} ({m.role})
                </option>
              ))}
            </select>
          </div>

          {isEdit && (
            <div>
              <label className="mb-1.5 block text-xs font-medium text-slate-400">Status</label>
              <select
                value={status}
                onChange={(e) => setStatus(e.target.value as IssueStatus)}
                className="w-full rounded-lg border border-slate-700 bg-slate-800 px-3 py-2 text-sm text-slate-100 focus:border-indigo-500 focus:outline-none"
              >
                <option value="Todo">To Do</option>
                <option value="InProgress">In Progress</option>
                <option value="Done">Done</option>
              </select>
            </div>
          )}

          {isEdit && issue && (
            <div className="flex flex-wrap gap-2">
              {issue.storyPoints != null && (
                <span className="rounded bg-indigo-500/20 px-2 py-1 text-xs text-indigo-300">
                  {issue.storyPoints} story points
                </span>
              )}
              {issue.labels.map((l) => (
                <span key={l} className="rounded bg-slate-700 px-2 py-1 text-xs text-slate-300">
                  {l}
                </span>
              ))}
            </div>
          )}
        </div>

        <div className="flex items-center justify-between border-t border-slate-800 px-5 py-4">
          {isEdit ? (
            <button
              onClick={handleDelete}
              disabled={saving}
              className="flex items-center gap-1.5 text-xs text-red-400 hover:text-red-300 disabled:opacity-50"
            >
              <Trash2 size={14} />
              Delete
            </button>
          ) : (
            <span />
          )}
          <div className="flex gap-2">
            <button
              onClick={onClose}
              className="rounded-lg px-4 py-2 text-sm text-slate-400 hover:text-slate-200"
            >
              Cancel
            </button>
            <button
              onClick={handleSave}
              disabled={saving || !title.trim()}
              className="flex items-center gap-2 rounded-lg bg-indigo-600 px-4 py-2 text-sm font-medium text-white hover:bg-indigo-500 disabled:opacity-50"
            >
              {saving && <Loader2 size={14} className="animate-spin" />}
              {isEdit ? "Save Changes" : "Create Issue"}
            </button>
          </div>
        </div>
      </div>
    </div>
  );
}
