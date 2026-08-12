"use client";

import { useCallback, useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import {
  DndContext,
  DragEndEvent,
  DragOverlay,
  DragStartEvent,
  PointerSensor,
  useSensor,
  useSensors,
} from "@dnd-kit/core";
import { Bot, LayoutDashboard, Users } from "lucide-react";
import { ActivityFeed } from "@/components/ActivityFeed";
import { IssueCard } from "@/components/IssueCard";
import { IssueModal } from "@/components/IssueModal";
import { KanbanColumn } from "@/components/KanbanColumn";
import { SprintHealthPanel } from "@/components/SprintHealthPanel";
import { TeamMembersPanel } from "@/components/TeamMembersPanel";
import { TeamSwitcher } from "@/components/TeamSwitcher";
import { UserMenu } from "@/components/UserMenu";
import { useAuth } from "@/context/AuthContext";
import { api } from "@/lib/api";
import { canManageTeam, canWriteTeam } from "@/lib/auth";
import { connectToHub, disconnectHub } from "@/lib/signalr";
import { STATUS_COLUMNS } from "@/lib/utils";
import type { ActivityLog, Issue, IssueStatus, SprintHealthResponse, SprintSummary } from "@/types";

export function SmartScrumDashboard() {
  const router = useRouter();
  const { user, currentTeam, loading: authLoading, isAdmin } = useAuth();
  const [issues, setIssues] = useState<Issue[]>([]);
  const [activities, setActivities] = useState<ActivityLog[]>([]);
  const [sprint, setSprint] = useState<SprintSummary | null>(null);
  const [health, setHealth] = useState<SprintHealthResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [healthLoading, setHealthLoading] = useState(false);
  const [estimatingId, setEstimatingId] = useState<number | null>(null);
  const [modalIssue, setModalIssue] = useState<Issue | null | undefined>(undefined);
  const [draggingIssue, setDraggingIssue] = useState<Issue | null>(null);
  const [showMembers, setShowMembers] = useState(false);

  const canWrite = canWriteTeam(currentTeam?.currentUserRole, isAdmin);
  const canManage = canManageTeam(currentTeam?.currentUserRole, isAdmin);

  const sensors = useSensors(
    useSensor(PointerSensor, { activationConstraint: { distance: 8 } })
  );

  const loadData = useCallback(async () => {
    if (!currentTeam) return;
    try {
      const [issuesData, activityData, sprintData] = await Promise.all([
        api.getIssues(),
        api.getActivity(),
        api.getActiveSprint().catch(() => null),
      ]);
      setIssues(issuesData);
      setActivities(activityData);
      setSprint(sprintData);
      setHealth(null);
    } catch (err) {
      console.error("Failed to load data:", err);
    } finally {
      setLoading(false);
    }
  }, [currentTeam]);

  useEffect(() => {
    if (!authLoading && !user) {
      router.replace("/login");
    }
  }, [authLoading, user, router]);

  useEffect(() => {
    if (!currentTeam) return;

    setLoading(true);
    loadData();

    connectToHub(
      currentTeam.id,
      (activity) => {
        setActivities((prev) => [
          {
            id: Date.now(),
            message: activity.message,
            actionType: activity.actionType,
            issueId: activity.issueId,
            teamId: activity.teamId,
            userName: activity.userName,
            createdAt: activity.createdAt,
          },
          ...prev.slice(0, 49),
        ]);
      },
      () => loadData()
    ).catch(console.error);

    return () => {
      disconnectHub();
    };
  }, [currentTeam, loadData]);

  const handleDragStart = (event: DragStartEvent) => {
    if (!canWrite) return;
    const issue = issues.find((i) => i.id.toString() === event.active.id);
    setDraggingIssue(issue ?? null);
  };

  const handleDragEnd = async (event: DragEndEvent) => {
    setDraggingIssue(null);
    if (!canWrite) return;

    const { active, over } = event;
    if (!over) return;

    const issueId = parseInt(active.id as string);
    const newStatus = over.id as IssueStatus;
    const issue = issues.find((i) => i.id === issueId);
    if (!issue || issue.status === newStatus) return;

    setIssues((prev) =>
      prev.map((i) => (i.id === issueId ? { ...i, status: newStatus } : i))
    );

    try {
      await api.updateIssue(issueId, { status: newStatus });
    } catch {
      loadData();
    }
  };

  const handleEstimate = async (id: number) => {
    if (!canWrite) return;
    setEstimatingId(id);
    try {
      await api.estimateIssue(id);
      await loadData();
    } catch (err) {
      console.error("Estimate failed:", err);
    } finally {
      setEstimatingId(null);
    }
  };

  const handleSprintHealth = async () => {
    if (!sprint) return;
    setHealthLoading(true);
    try {
      const result = await api.getSprintHealth(sprint.id);
      setHealth(result);
    } catch (err) {
      console.error("Sprint health failed:", err);
    } finally {
      setHealthLoading(false);
    }
  };

  if (authLoading || !user) {
    return (
      <div className="flex h-screen items-center justify-center bg-slate-950">
        <div className="flex items-center gap-3 text-slate-400">
          <Bot className="animate-pulse text-indigo-400" size={24} />
          <span>Loading...</span>
        </div>
      </div>
    );
  }

  if (!currentTeam) {
    return (
      <div className="flex h-screen flex-col items-center justify-center gap-4 bg-slate-950">
        <Users size={32} className="text-slate-600" />
        <p className="text-slate-400">You are not assigned to any team yet.</p>
        <p className="text-xs text-slate-600">Ask an admin or team lead to add you.</p>
        <UserMenu />
      </div>
    );
  }

  if (loading) {
    return (
      <div className="flex h-screen items-center justify-center bg-slate-950">
        <div className="flex items-center gap-3 text-slate-400">
          <Bot className="animate-pulse text-indigo-400" size={24} />
          <span>Loading SmartScrum AI...</span>
        </div>
      </div>
    );
  }

  return (
    <div className="flex h-screen flex-col bg-slate-950 text-slate-100">
      <header className="flex items-center justify-between border-b border-slate-800 px-6 py-3">
        <div className="flex items-center gap-4">
          <div className="flex items-center gap-3">
            <div className="flex h-8 w-8 items-center justify-center rounded-lg bg-indigo-600">
              <LayoutDashboard size={16} />
            </div>
            <div>
              <h1 className="text-base font-bold tracking-tight">SmartScrum AI</h1>
              <p className="text-[10px] text-slate-500">AI-Powered Project Management</p>
            </div>
          </div>
          <TeamSwitcher />
          {canManage && (
            <button
              onClick={() => setShowMembers(true)}
              className="flex items-center gap-1.5 rounded-lg border border-slate-700 px-3 py-1.5 text-xs text-slate-400 hover:bg-slate-800 hover:text-slate-200"
            >
              <Users size={14} />
              Members
            </button>
          )}
        </div>
        <div className="flex items-center gap-4">
          <div className="flex items-center gap-2 text-xs text-violet-400">
            <Bot size={14} />
            <span>Gemini AI</span>
          </div>
          <UserMenu />
        </div>
      </header>

      <div className="flex flex-1 overflow-hidden">
        <main className="flex flex-1 flex-col overflow-hidden p-4">
          <SprintHealthPanel
            sprint={sprint}
            health={health}
            loading={healthLoading}
            onAnalyze={handleSprintHealth}
          />

          {!canWrite && (
            <div className="mt-2 rounded-lg border border-amber-500/30 bg-amber-500/10 px-3 py-2 text-xs text-amber-300">
              You have read-only access to this team (Viewer role).
            </div>
          )}

          <DndContext
            sensors={sensors}
            onDragStart={handleDragStart}
            onDragEnd={handleDragEnd}
          >
            <div className="mt-4 flex flex-1 gap-4 overflow-x-auto pb-2">
              {STATUS_COLUMNS.map((col) => (
                <KanbanColumn
                  key={col.key}
                  status={col.key}
                  label={col.label}
                  color={col.color}
                  issues={issues.filter((i) => i.status === col.key)}
                  onIssueClick={setModalIssue}
                  onEstimate={handleEstimate}
                  estimatingId={estimatingId}
                  onAddClick={() => canWrite && setModalIssue(null)}
                  canWrite={canWrite}
                />
              ))}
            </div>

            <DragOverlay>
              {draggingIssue && (
                <div className="rotate-2 opacity-90">
                  <IssueCard
                    issue={draggingIssue}
                    onClick={() => {}}
                    onEstimate={() => {}}
                  />
                </div>
              )}
            </DragOverlay>
          </DndContext>
        </main>

        <ActivityFeed activities={activities} />
      </div>

      {modalIssue !== undefined && canWrite && (
        <IssueModal
          issue={modalIssue}
          sprintId={sprint?.id}
          teamId={currentTeam.id}
          onClose={() => setModalIssue(undefined)}
          onSaved={loadData}
        />
      )}

      {showMembers && <TeamMembersPanel onClose={() => setShowMembers(false)} />}
    </div>
  );
}
