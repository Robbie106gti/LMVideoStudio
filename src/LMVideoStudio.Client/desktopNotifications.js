import {
  isPermissionGranted,
  requestPermission,
  sendNotification,
} from "@tauri-apps/plugin-notification";

const delivered = new Set();

function phaseLabel(phase) {
  return String(phase || "media job")
    .replaceAll("_", " ")
    .replace(/\b\w/g, (letter) => letter.toUpperCase());
}

async function deliver(jobId, phase, status) {
  if (typeof window === "undefined") return;
  if (typeof window.__TAURI_INTERNALS__ === "undefined" && typeof window.__TAURI__ === "undefined") return;
  if (!['completed', 'failed', 'cancelled'].includes(status)) return;

  const key = `${jobId}:${phase}:${status}`;
  if (delivered.has(key)) return;

  try {
    let granted = await isPermissionGranted();
    if (!granted) granted = (await requestPermission()) === "granted";
    if (!granted) return;

    const label = phaseLabel(phase);
    const body = status === "completed"
      ? `${label} completed.`
      : status === "cancelled"
        ? `${label} was cancelled.`
        : `${label} failed. Open Activity for details.`;

    sendNotification({ title: "LMVideoStudio", body });
    delivered.add(key);
    if (delivered.size > 500) delivered.delete(delivered.values().next().value);
  } catch {
    // Notifications are best-effort; the in-app Activity feed remains canonical.
  }
}

export function notifyTerminalJob(jobId) {
  return (phase) => (status) => {
    void deliver(jobId, phase, status);
  };
}
