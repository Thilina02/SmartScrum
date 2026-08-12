export function cn(...inputs: (string | false | undefined | null)[]) {
  return inputs.filter(Boolean).join(" ");
}

export function formatRelativeTime(dateStr: string) {
  const date = new Date(dateStr);
  const diff = Date.now() - date.getTime();
  const minutes = Math.floor(diff / 60000);
  if (minutes < 1) return "just now";
  if (minutes < 60) return `${minutes}m ago`;
  const hours = Math.floor(minutes / 60);
  if (hours < 24) return `${hours}h ago`;
  return date.toLocaleDateString();
}

export const STATUS_COLUMNS = [
  { key: "Todo" as const, label: "To Do", color: "border-slate-500" },
  { key: "InProgress" as const, label: "In Progress", color: "border-blue-500" },
  { key: "Done" as const, label: "Done", color: "border-emerald-500" },
];

export const LABEL_COLORS: Record<string, string> = {
  "#backend": "bg-violet-500/20 text-violet-300",
  "#frontend": "bg-sky-500/20 text-sky-300",
  "#database": "bg-amber-500/20 text-amber-300",
  "#security": "bg-red-500/20 text-red-300",
  "#devops": "bg-orange-500/20 text-orange-300",
  "#ui": "bg-pink-500/20 text-pink-300",
};

export function labelColor(label: string) {
  return LABEL_COLORS[label.toLowerCase()] ?? "bg-slate-500/20 text-slate-300";
}

export function riskColor(level: string) {
  switch (level.toLowerCase()) {
    case "low":
      return "text-emerald-400 bg-emerald-500/10 border-emerald-500/30";
    case "high":
      return "text-red-400 bg-red-500/10 border-red-500/30";
    default:
      return "text-amber-400 bg-amber-500/10 border-amber-500/30";
  }
}
