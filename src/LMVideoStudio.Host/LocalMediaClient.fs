namespace LMVideoStudio.Host

open System
open System.Net.Http
open System.Text
open System.Text.Json
open System.Threading.Tasks
open System.Collections.Generic

module LocalMediaClient =
    type Config = { BaseUrl: string; ProviderId: string; ModelId: string; OutputRoot: string }
    type Health = { Ready: bool; Error: string option }
    type Job = { JobId: string; State: string; Output: string; ErrorCode: string option }

    let private validateBaseUrl value =
        let mutable uri = Unchecked.defaultof<Uri>
        if not (Uri.TryCreate(value, UriKind.Absolute, &uri)) || uri.Scheme <> Uri.UriSchemeHttp || uri.Host <> "127.0.0.1" || uri.IsDefaultPort || not (String.IsNullOrEmpty uri.UserInfo) || not (String.IsNullOrEmpty uri.Query) || not (String.IsNullOrEmpty uri.Fragment) then
            invalidArg "LMVS_LOCAL_MEDIA_BASE_URL" "Local media service URL must be explicit HTTP IPv4 loopback with a port"
        value.TrimEnd('/')

    type Client(config: Config, ?httpClient: HttpClient, ?pollInterval: TimeSpan, ?pollTimeout: TimeSpan) =
        let url = validateBaseUrl config.BaseUrl
        let http = defaultArg httpClient (new HttpClient())
        let interval = defaultArg pollInterval (TimeSpan.FromSeconds 1.0)
        let timeout = defaultArg pollTimeout (TimeSpan.FromMinutes 30.0)
        let parseJob (body: string) =
            use doc = JsonDocument.Parse body
            let root = doc.RootElement
            { JobId = root.GetProperty("job_id").GetString()
              State = root.GetProperty("state").GetString()
              Output = root.GetProperty("output").GetString()
              ErrorCode =
                match root.TryGetProperty "error_code" with
                | true, value when value.ValueKind = JsonValueKind.String -> Option.ofObj(value.GetString())
                | _ -> None }
        member _.Config = config
        member _.HealthCheck() : Task<Health> =
            task {
                try
                    use! response = http.GetAsync($"{url}/health")
                    if not response.IsSuccessStatusCode then
                        return { Ready = false; Error = Some $"Local media health returned HTTP {(int response.StatusCode)}" }
                    else
                        let! healthBody = response.Content.ReadAsStringAsync()
                        use health = JsonDocument.Parse healthBody
                        let healthy = match health.RootElement.TryGetProperty "status" with | true, value -> value.GetString() = "ok" | _ -> false
                        if not healthy then return { Ready = false; Error = Some "Local media health did not report status 'ok'" }
                        else
                            use! response = http.GetAsync($"{url}/v1/media/capabilities")
                            if not response.IsSuccessStatusCode then return { Ready = false; Error = Some $"Local media capabilities returned HTTP {(int response.StatusCode)}" }
                            else
                                let! body = response.Content.ReadAsStringAsync()
                                use doc = JsonDocument.Parse body
                                let available =
                                    match doc.RootElement.TryGetProperty "providers" with
                                    | true, providers when providers.ValueKind = JsonValueKind.Array -> providers.EnumerateArray() |> Seq.exists (fun provider ->
                                        match provider.TryGetProperty "provider_id", provider.TryGetProperty "models" with
                                        | (true, providerId), (true, models) when providerId.GetString() = config.ProviderId && models.ValueKind = JsonValueKind.Array -> models.EnumerateArray() |> Seq.exists (fun model ->
                                            match model.TryGetProperty "model_id", model.TryGetProperty "qualified", model.TryGetProperty "status" with
                                            | (true, modelId), (true, qualified), (true, status) -> modelId.GetString() = config.ModelId && qualified.GetBoolean() && status.GetString() = "available"
                                            | _ -> false)
                                        | _ -> false)
                                    | _ -> false
                                return if available then { Ready = true; Error = None } else { Ready = false; Error = Some (if config.ProviderId = "native_ltx_video" then "LTX is not registered or has missing components" else "FastWan service is stopped or its model is unavailable") }
                with _ -> return { Ready = false; Error = Some "Local media service is stopped or not responding" }
            }
        member _.SubmitMedia(key: string, operation: string, prompt: string, output: string, width: int, height: int, steps: int, seed: int, ?frames: int, ?fps: int, ?initImage: string, ?providerId: string, ?modelId: string) : Task<Result<Job,string>> =
            task {
                try
                    let input = Dictionary<string, obj>()
                    input["prompt"] <- prompt
                    input["width"] <- width
                    input["height"] <- height
                    input["steps"] <- steps
                    input["seed"] <- seed
                    frames |> Option.iter (fun value -> input["frames"] <- value)
                    fps |> Option.iter (fun value -> input["fps"] <- value)
                    initImage |> Option.iter (fun value -> input["init_image"] <- value)
                    let payload = JsonSerializer.Serialize {| idempotency_key = key; provider_id = defaultArg providerId config.ProviderId; model_id = defaultArg modelId config.ModelId; operation = operation; input = input; output = {| path = output |} |}
                    use content = new StringContent(payload, Encoding.UTF8, "application/json")
                    use! response = http.PostAsync($"{url}/v1/media/jobs", content)
                    let! body = response.Content.ReadAsStringAsync()
                    if (int response.StatusCode) = 202 then return Ok(parseJob body)
                    else
                        let code =
                            try
                                use error = JsonDocument.Parse body
                                match error.RootElement.TryGetProperty "error_code" with
                                | true, value when value.ValueKind = JsonValueKind.String ->
                                    let value = value.GetString()
                                    if System.Text.RegularExpressions.Regex.IsMatch(value, "^[a-z_]{1,80}$") then ": " + value else ""
                                | _ -> ""
                            with _ -> ""
                        return Error $"Local media submit failed: HTTP {(int response.StatusCode)}{code}"
                with ex -> return Error $"Local media submit failed: {ex.Message}"
            }
        member this.Submit(key: string, prompt: string, output: string) : Task<Result<Job,string>> =
            this.SubmitMedia(key, "image.generate", prompt, output, 1024, 1024, 9, 42)
        member _.Get(id: string) : Task<Result<Job,string>> =
            task {
                try
                    use! response = http.GetAsync($"{url}/v1/media/jobs/{Uri.EscapeDataString id}")
                    let! body = response.Content.ReadAsStringAsync()
                    return if response.IsSuccessStatusCode then Ok(parseJob body) else Error $"Local media poll failed: HTTP {(int response.StatusCode)}"
                with ex -> return Error $"Local media poll failed: {ex.Message}"
            }
        member _.Cancel(id: string) : Task<Result<Job,string>> =
            task {
                try
                    use content = new StringContent("{}", Encoding.UTF8, "application/json")
                    use! response = http.PostAsync($"{url}/v1/media/jobs/{Uri.EscapeDataString id}/cancel", content)
                    let! body = response.Content.ReadAsStringAsync()
                    return if response.IsSuccessStatusCode then Ok(parseJob body) else Error $"Local media cancel failed: HTTP {(int response.StatusCode)}"
                with ex -> return Error $"Local media cancel failed: {ex.Message}"
            }
        member this.SubmitAndPoll(key: string, prompt: string, output: string, onState: string -> unit) : Task<Result<Job,string>> =
            this.SubmitAndPollMedia(key, "image.generate", prompt, output, 1024, 1024, 9, 42, onState)
        member this.SubmitAndPollMedia(key: string, operation: string, prompt: string, output: string, width: int, height: int, steps: int, seed: int, onState: string -> unit, ?frames: int, ?fps: int, ?initImage: string, ?providerId: string, ?modelId: string, ?cancellationToken: System.Threading.CancellationToken) : Task<Result<Job,string>> =
            task {
                let token = defaultArg cancellationToken System.Threading.CancellationToken.None
                let! submitted = this.SubmitMedia(key, operation, prompt, output, width, height, steps, seed, ?frames = frames, ?fps = fps, ?initImage = initImage, ?providerId = providerId, ?modelId = modelId)
                match submitted with
                | Error error -> return Error error
                | Ok initial ->
                    onState initial.State
                    let deadline = DateTimeOffset.UtcNow + timeout
                    let mutable current = initial
                    let mutable failure: string option = None
                    while (current.State = "queued" || current.State = "running") && DateTimeOffset.UtcNow < deadline && failure.IsNone && not token.IsCancellationRequested do
                        if interval > TimeSpan.Zero then do! Task.Delay interval
                        let! polled = this.Get current.JobId
                        match polled with | Ok next -> current <- next; onState next.State | Error error -> failure <- Some error
                    match failure, current.State with
                    | Some error, _ -> return Error error
                    | None, "completed" -> return Ok current
                    | None, ("failed" | "cancelled") -> return Error(current.ErrorCode |> Option.defaultValue $"Local media job {current.State}")
                    | None, _ ->
                        let! cancelled = this.Cancel current.JobId
                        return Error (match cancelled with
                                      | Ok _ -> if token.IsCancellationRequested then "Video generation cancelled" else "Local media job exceeded poll timeout; cancellation requested"
                                      | Error _ -> "Local media job exceeded poll timeout; cancellation could not be confirmed")
            }
        interface IDisposable with member _.Dispose() = http.Dispose()
