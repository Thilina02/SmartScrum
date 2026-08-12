"use client";

import * as signalR from "@microsoft/signalr";
import { HUB_URL } from "@/lib/api";
import { getToken } from "@/lib/auth";
import type { ActivityLog } from "@/types";

export type ActivityHandler = (activity: Omit<ActivityLog, "id">) => void;
export type IssueUpdateHandler = (issueId: number) => void;

let connection: signalR.HubConnection | null = null;
let currentTeamId: number | null = null;

export async function connectToHub(
  teamId: number,
  onActivity: ActivityHandler,
  onIssueUpdated: IssueUpdateHandler
) {
  const token = getToken();

  if (connection?.state === signalR.HubConnectionState.Connected && currentTeamId === teamId) {
    return connection;
  }

  if (connection) {
    await connection.stop();
    connection = null;
  }

  connection = new signalR.HubConnectionBuilder()
    .withUrl(`${HUB_URL}?access_token=${token ?? ""}`)
    .withAutomaticReconnect()
    .build();

  connection.on("ActivityReceived", (data: Omit<ActivityLog, "id">) => {
    onActivity(data);
  });

  connection.on("IssueUpdated", (issueId: number) => {
    onIssueUpdated(issueId);
  });

  await connection.start();
  await connection.invoke("JoinTeam", teamId);
  currentTeamId = teamId;
  return connection;
}

export async function disconnectHub() {
  if (connection) {
    if (currentTeamId) {
      try {
        await connection.invoke("LeaveTeam", currentTeamId);
      } catch {
        // ignore
      }
    }
    await connection.stop();
    connection = null;
    currentTeamId = null;
  }
}
