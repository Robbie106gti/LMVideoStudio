import { notifyTerminalJob } from "../desktopNotifications.js";

export function isTerminal(status) {
    if ((status === "completed") ? true : (status === "failed")) {
        return true;
    }
    else {
        return status === "cancelled";
    }
}

export function notify(jobId, phase, status) {
    if (isTerminal(status)) {
        notifyTerminalJob(jobId)(phase)(status);
    }
}
