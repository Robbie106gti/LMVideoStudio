namespace LMVideoStudio.Host

open System
open System.IO
open LMVideoStudio.Domain

module BlockVideoGeneration =
    type GenerateVideoOptions =
        { Prompt: string option
          Width: int
          Height: int
          Frames: int
          Fps: int
          Steps: int
          Seed: int
          UseInitImage: bool
          ProviderId: string option
          ModelId: string option }

    type GenerateVideoOutput =
        { JobId: Guid
          VideoPath: string
          Project: Project }

    type BlockVideoGenerationService
        (
            store: ProjectStore.ProjectStore,
            provider: SdCppVideoProvider.IVideoProvider,
            gpu: GpuQueueService,
            events: JobEventHub,
            enabled: bool
        ) =

        let active = System.Collections.Concurrent.ConcurrentDictionary<Guid * Guid, System.Threading.CancellationTokenSource>()

        member _.Cancel(projectId: Guid, blockId: Guid) =
            match active.TryGetValue((projectId, blockId)) with
            | true, source when (provider :? LocalMediaVideoProvider.LocalMediaVideoProvider) ->
                try source.Cancel(); true
                with :? System.ObjectDisposedException -> false
            | _ -> false

        member private _.GenerateCore(projectId: Guid, blockId: Guid, options: GenerateVideoOptions, token: System.Threading.CancellationToken) =
            task {
                if not enabled then
                    return Error "AI video generation is disabled. Set LMVS_VIDEO_PROVIDER=local-media or sdcpp and start the selected loopback service."
                elif options.Width <= 0 || options.Height <= 0 || options.Fps <= 0 || options.Steps < 0 then
                    return Error "Video width, height, and fps must be positive; steps must be zero (automatic) or positive"
                else
                    match store.Load projectId with
                    | Error error -> return Error error
                    | Ok project ->
                        match project.Blocks |> List.tryFind (fun block -> block.Id = blockId) with
                        | None -> return Error $"Block not found: {blockId}"
                        | Some block ->
                            let prompt =
                                options.Prompt
                                |> Option.filter (not << String.IsNullOrWhiteSpace)
                                |> Option.orElse block.ImagePrompt
                                |> Option.orElse block.Title
                                |> Option.defaultValue "cinematic scene, subtle natural motion"

                            let initImage =
                                if not options.UseInitImage then None
                                else
                                    block.ThumbnailPath
                                    |> Option.bind (fun relative ->
                                        let path = Path.Combine(store.ProjectFolder projectId, relative.Replace('/', Path.DirectorySeparatorChar))
                                        if File.Exists path then Some(Convert.ToBase64String(File.ReadAllBytes path)) else None)

                            let jobId = Guid.NewGuid()
                            events.Publish(JobEvent.create jobId JobPhase.VideoGenerate "start" "Generating AI video…" JobStatus.Running)

                            let! generated =
                                gpu.RunJob(
                                    GpuJobKind.VideoGenerate,
                                    fun () ->
                                        let request: SdCppVideoProvider.GenerateVideoRequest =
                                            { Prompt = prompt
                                              Width = options.Width
                                              Height = options.Height
                                              Frames = options.Frames
                                              Fps = options.Fps
                                              Steps = options.Steps
                                              Seed = options.Seed
                                              InitImageBase64 = initImage
                                              ProviderId = options.ProviderId
                                              ModelId = options.ModelId }
                                        if token.IsCancellationRequested then task { return Error "Video generation cancelled" }
                                        else
                                            match provider with
                                            | :? LocalMediaVideoProvider.LocalMediaVideoProvider as local -> local.Generate(request, cancellationToken = token)
                                            | _ -> provider.Generate request
                                )

                            match generated with
                            | Error error ->
                                events.Publish(JobEvent.create jobId JobPhase.VideoGenerate "failed" error JobStatus.Failed)
                                return Error error
                            | Ok result ->
                                try
                                    let extension = if result.OutputFormat = "mp4" then "mp4" else "webm"
                                    let relative = $"assets/video/gen_{blockId:N}_{DateTimeOffset.UtcNow:yyyyMMddHHmmss}.{extension}"
                                    let destination = Path.Combine(store.ProjectFolder projectId, relative.Replace('/', Path.DirectorySeparatorChar))
                                    Directory.CreateDirectory(Path.GetDirectoryName destination) |> ignore
                                    File.WriteAllBytes(destination, Convert.FromBase64String result.VideoBase64)

                                    let updated =
                                        store.UpdateBlock(
                                            projectId,
                                            blockId,
                                            fun current ->
                                                let artifacts =
                                                    current.Artifacts
                                                    |> Option.defaultValue
                                                        { MockupVideoPath = None
                                                          BakeVideoPath = None
                                                          UpscaledImagePath = None }

                                                { current with Artifacts = Some { artifacts with BakeVideoPath = Some relative } }
                                        )

                                    match updated with
                                    | Error error -> return Error error
                                    | Ok saved ->
                                        events.Publish(JobEvent.create jobId JobPhase.VideoGenerate "completed" "AI video generated" JobStatus.Completed)
                                        return Ok { JobId = jobId; VideoPath = relative; Project = saved }
                                with ex ->
                                    events.Publish(JobEvent.create jobId JobPhase.VideoGenerate "save" ex.Message JobStatus.Failed)
                                    return Error ex.Message
            }

        member this.Generate(projectId: Guid, blockId: Guid, options: GenerateVideoOptions) =
            task {
                use source = new System.Threading.CancellationTokenSource()
                if not (active.TryAdd((projectId, blockId), source)) then
                    return Error "This block already has an active video render"
                else
                    try
                        return! this.GenerateCore(projectId, blockId, options, source.Token)
                    finally
                        active.TryRemove((projectId, blockId)) |> ignore
            }
