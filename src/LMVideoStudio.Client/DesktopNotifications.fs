module LMVideoStudio.Client.DesktopNotifications

open Fable.Core

[<Import("notifyTerminalJob", from="./desktopNotifications.js")>]
let notifyTerminalJob: string -> string -> string -> unit = jsNative

let isTerminal status =
    status = "completed" || status = "failed" || status = "cancelled"

let notify jobId phase status =
    if isTerminal status then
        notifyTerminalJob jobId phase status
