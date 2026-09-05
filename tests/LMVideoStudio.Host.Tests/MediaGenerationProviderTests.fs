namespace LMVideoStudio.Host.Tests

open System
open System.Net
open System.Net.Http
open System.IO
open System.Text.Json
open Xunit
open FsUnit.Xunit
open LMVideoStudio.Host

module MediaGenerationProviderTests =
    let private png =
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mP8z8BQDwAEhQGAhKmMIQAAAABJRU5ErkJggg=="

    let private request: PythonWorkerProvider.GenerateImageRequest =
        { Prompt = "cinematic fox"
          Width = 1024
          Height = 1024
          Steps = 9
          Seed = 42
          ImageBase64 = None
          Strength = 0.35 }

    [<Fact>]
    let ``Auto image mode uses Lemonade only when exact model is downloaded`` () =
        task {
            let paths = ResizeArray<string>()
            let mutable generationBody = ""

            let handler =
                TestMocks.StubHttpHandler(fun req ->
                    paths.Add req.RequestUri.AbsolutePath

                    match req.Method.Method, req.RequestUri.AbsolutePath with
                    | "GET", "/api/v1/health" ->
                        TestMocks.jsonResponse HttpStatusCode.OK """{"status":"ok"}"""
                    | "GET", "/api/v1/models" ->
                        TestMocks.jsonResponse HttpStatusCode.OK """{"data":[{"id":"user.Z-Image-Turbo-Q6","downloaded":true}]}"""
                    | "POST", "/api/v1/images/generations" ->
                        generationBody <- req.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                        TestMocks.jsonResponse HttpStatusCode.OK $"""{{"data":[{{"b64_json":"{png}"}}]}}"""
                    | "POST", "/api/v1/unload" ->
                        TestMocks.jsonResponse HttpStatusCode.OK """{"status":"success"}"""
                    | _ -> TestMocks.jsonResponse HttpStatusCode.NotFound "{}")

            use client = new HttpClient(handler, disposeHandler = true)
            use worker = TestMocks.createWorkerProvider()
            use provider =
                MediaGenerationProvider.MediaGenerationProvider(
                    { Mode = MediaGenerationProvider.ImageProviderMode.Auto
                      LemonadeBaseUrl = "http://lemonade.test"
                      LemonadeModel = "user.Z-Image-Turbo-Q6"
                      LocalMedia = { BaseUrl = "http://127.0.0.1:18761"; ProviderId = "stable_diffusion_cpp"; ModelId = "image.z-image"; OutputRoot = "" } },
                    worker,
                    client
                )

            let! generated = provider.GenerateImage { request with Steps = 25 }

            match generated with
            | Error error -> failwith error
            | Ok result ->
                result.Provider |> should equal "lemonade"
                result.Image.ImageBase64 |> should equal png

            paths
            |> Seq.toList
            |> should equal [ "/api/v1/health"; "/api/v1/models"; "/api/v1/images/generations"; "/api/v1/unload" ]

            use payload = JsonDocument.Parse generationBody
            payload.RootElement.GetProperty("steps").GetInt32() |> should equal 9
        }

    [<Fact>]
    let ``Auto image mode preserves worker fallback when Lemonade model is absent`` () =
        task {
            let handler =
                TestMocks.StubHttpHandler(fun req ->
                    if req.RequestUri.AbsolutePath.EndsWith("/health") then
                        TestMocks.jsonResponse HttpStatusCode.OK """{"status":"ok"}"""
                    else
                        TestMocks.jsonResponse HttpStatusCode.OK """{"data":[{"id":"SD-Turbo","downloaded":true}]}""")

            use client = new HttpClient(handler, disposeHandler = true)
            use worker = TestMocks.createWorkerProvider()
            use provider =
                MediaGenerationProvider.MediaGenerationProvider(
                    { Mode = MediaGenerationProvider.ImageProviderMode.Auto
                      LemonadeBaseUrl = "http://lemonade.test"
                      LemonadeModel = "user.Z-Image-Turbo-Q6"
                      LocalMedia = { BaseUrl = "http://127.0.0.1:18761"; ProviderId = "stable_diffusion_cpp"; ModelId = "image.z-image"; OutputRoot = "" } },
                    worker,
                    client
                )

            let! generated = provider.GenerateImage request

            match generated with
            | Error error -> failwith error
            | Ok result -> result.Provider |> should equal "worker"
        }

    [<Fact>]
    let ``Auto image mode preserves worker img2img when Lemonade is ready`` () =
        task {
            let handler =
                TestMocks.StubHttpHandler(fun req ->
                    if req.RequestUri.AbsolutePath.EndsWith("/health") then
                        TestMocks.jsonResponse HttpStatusCode.OK """{"status":"ok"}"""
                    else
                        TestMocks.jsonResponse HttpStatusCode.OK """{"data":[{"id":"user.Z-Image-Turbo-Q6","downloaded":true}]}""")

            use client = new HttpClient(handler, disposeHandler = true)
            use worker = TestMocks.createWorkerProvider()
            use provider =
                MediaGenerationProvider.MediaGenerationProvider(
                    { Mode = MediaGenerationProvider.ImageProviderMode.Auto
                      LemonadeBaseUrl = "http://lemonade.test"
                      LemonadeModel = "user.Z-Image-Turbo-Q6"
                      LocalMedia = { BaseUrl = "http://127.0.0.1:18761"; ProviderId = "stable_diffusion_cpp"; ModelId = "image.z-image"; OutputRoot = "" } },
                    worker,
                    client
                )

            let! generated = provider.GenerateImage { request with ImageBase64 = Some png }

            match generated with
            | Error error -> failwith error
            | Ok result -> result.Provider |> should equal "worker"
        }

    [<Fact>]
    let ``Explicit Lemonade image mode fails closed when model is absent`` () =
        task {
            let handler =
                TestMocks.StubHttpHandler(fun req ->
                    if req.RequestUri.AbsolutePath.EndsWith("/health") then
                        TestMocks.jsonResponse HttpStatusCode.OK """{"status":"ok"}"""
                    else
                        TestMocks.jsonResponse HttpStatusCode.OK """{"data":[]}""")

            use client = new HttpClient(handler, disposeHandler = true)
            use worker = TestMocks.createWorkerProvider()
            use provider =
                MediaGenerationProvider.MediaGenerationProvider(
                    { Mode = MediaGenerationProvider.ImageProviderMode.Lemonade
                      LemonadeBaseUrl = "http://lemonade.test"
                      LemonadeModel = "user.Z-Image-Turbo-Q6"
                      LocalMedia = { BaseUrl = "http://127.0.0.1:18761"; ProviderId = "stable_diffusion_cpp"; ModelId = "image.z-image"; OutputRoot = "" } },
                    worker,
                    client
                )

            let! generated = provider.GenerateImage request

            match generated with
            | Ok _ -> failwith "Expected explicit Lemonade mode to fail"
            | Error error -> error.Contains("not downloaded") |> should equal true
        }

module LocalMediaClientTests =
    [<Fact>]
    let ``Local media discovers a qualified explicit profile then submits polls and cancels v1 jobs`` () =
        task {
            let paths = ResizeArray<string>()
            let handler =
                TestMocks.StubHttpHandler(fun req ->
                    paths.Add($"{req.Method.Method} {req.RequestUri.AbsolutePath}")
                    match req.Method.Method, req.RequestUri.AbsolutePath with
                    | "GET", "/health" -> TestMocks.jsonResponse HttpStatusCode.OK """{"status":"ok"}"""
                    | "GET", "/v1/media/capabilities" -> TestMocks.jsonResponse HttpStatusCode.OK """{"providers":[{"provider_id":"stable_diffusion_cpp","models":[{"model_id":"image.z-image","qualified":true,"status":"available"}]}]}"""
                    | "POST", "/v1/media/jobs" -> TestMocks.jsonResponse HttpStatusCode.Accepted """{"job_id":"job-1","state":"queued","output":"project/assets/out.png","error_code":null}"""
                    | "GET", "/v1/media/jobs/job-1" -> TestMocks.jsonResponse HttpStatusCode.OK """{"job_id":"job-1","state":"completed","output":"project/assets/out.png","error_code":null}"""
                    | "POST", "/v1/media/jobs/job-1/cancel" -> TestMocks.jsonResponse HttpStatusCode.OK """{"job_id":"job-1","state":"cancelled","output":"project/assets/out.png","error_code":"cancelled"}"""
                    | _ -> TestMocks.jsonResponse HttpStatusCode.NotFound "{}")
            use http = new HttpClient(handler, disposeHandler = true)
            use client = LocalMediaClient.Client({ BaseUrl = "http://127.0.0.1:18761"; ProviderId = "stable_diffusion_cpp"; ModelId = "image.z-image"; OutputRoot = "" }, http, TimeSpan.Zero)
            let! health = client.HealthCheck()
            health.Ready |> should equal true
            let! completed = client.SubmitAndPoll("key", "private", "project/assets/out.png", ignore)
            match completed with | Ok job -> job.State |> should equal "completed" | Error error -> failwith error
            let! cancelled = client.Cancel "job-1"
            match cancelled with | Ok job -> job.State |> should equal "cancelled" | Error error -> failwith error
            paths |> Seq.toList |> should equal [ "GET /health"; "GET /v1/media/capabilities"; "POST /v1/media/jobs"; "GET /v1/media/jobs/job-1"; "POST /v1/media/jobs/job-1/cancel" ]
        }

    [<Fact>]
    let ``Local media submits explicit video operation and generation controls`` () =
        task {
            let mutable body = ""
            let handler =
                TestMocks.StubHttpHandler(fun req ->
                    body <- req.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                    TestMocks.jsonResponse HttpStatusCode.Accepted """{"job_id":"video-1","state":"running","output":"lmvs/video.mp4","error_code":null}""")
            use http = new HttpClient(handler, disposeHandler = true)
            use client = LocalMediaClient.Client({ BaseUrl = "http://127.0.0.1:18761"; ProviderId = "comfyui"; ModelId = "video.wan2.2-ti2v-5b"; OutputRoot = "I:/AI/Outputs" }, http, TimeSpan.Zero)
            let! submitted = client.SubmitMedia("video-key", "video.generate", "ocean sunrise", "lmvs/video.mp4", 512, 288, 20, 42, frames = 49, fps = 24)
            match submitted with | Ok job -> job.JobId |> should equal "video-1" | Error error -> failwith error
            use doc = JsonDocument.Parse body
            doc.RootElement.GetProperty("operation").GetString() |> should equal "video.generate"
            doc.RootElement.GetProperty("input").GetProperty("frames").GetInt32() |> should equal 49
            doc.RootElement.GetProperty("model_id").GetString() |> should equal "video.wan2.2-ti2v-5b"
        }

    [<Fact>]
    let ``Local media submits an explicit LTX provider and qualified native profile`` () =
        task {
            let mutable body = ""
            let handler =
                TestMocks.StubHttpHandler(fun req ->
                    body <- req.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                    TestMocks.jsonResponse HttpStatusCode.Accepted """{"job_id":"ltx-1","state":"running","output":"lmvs/ltx.webm","error_code":null}""")
            use http = new HttpClient(handler, disposeHandler = true)
            use client = LocalMediaClient.Client({ BaseUrl = "http://127.0.0.1:18761"; ProviderId = "stable_diffusion_cpp_video"; ModelId = "video.fastwan2.2-ti2v-5b"; OutputRoot = "I:/AI/Outputs" }, http, TimeSpan.Zero)
            let! submitted =
                client.SubmitMedia(
                    "ltx-key",
                    "video.generate",
                    "fox in snow",
                    "lmvs/ltx.webm",
                    512,
                    288,
                    8,
                    42,
                    frames = 241,
                    fps = 24,
                    providerId = "native_ltx_video",
                    modelId = "video.ltx-2.3-distilled"
                )
            match submitted with | Ok job -> job.JobId |> should equal "ltx-1" | Error error -> failwith error
            use doc = JsonDocument.Parse body
            doc.RootElement.GetProperty("provider_id").GetString() |> should equal "native_ltx_video"
            doc.RootElement.GetProperty("model_id").GetString() |> should equal "video.ltx-2.3-distilled"
            (doc.RootElement.GetProperty("input").GetProperty("width").GetInt32(),
             doc.RootElement.GetProperty("input").GetProperty("height").GetInt32(),
             doc.RootElement.GetProperty("input").GetProperty("frames").GetInt32(),
             doc.RootElement.GetProperty("input").GetProperty("fps").GetInt32(),
             doc.RootElement.GetProperty("input").GetProperty("steps").GetInt32())
            |> should equal (512, 288, 241, 24, 8)
        }

module LocalMediaVideoProviderTests =
    [<Fact>]
    let ``Local media video provider saves and returns the shared video result`` () =
        task {
            let root = Path.Combine(Path.GetTempPath(), "lmvs-media-test-" + Guid.NewGuid().ToString("N"))
            Directory.CreateDirectory root |> ignore
            let mutable relative = ""
            try
                let handler =
                    TestMocks.StubHttpHandler(fun req ->
                        match req.Method.Method, req.RequestUri.AbsolutePath with
                        | "GET", "/health" -> TestMocks.jsonResponse HttpStatusCode.OK """{"status":"ok"}"""
                        | "GET", "/v1/media/capabilities" -> TestMocks.jsonResponse HttpStatusCode.OK """{"providers":[{"provider_id":"stable_diffusion_cpp_video","models":[{"model_id":"video.fastwan2.2-ti2v-5b","qualified":true,"status":"available"}]}]}"""
                        | "POST", "/v1/media/jobs" ->
                            let body = req.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                            use doc = JsonDocument.Parse body
                            doc.RootElement.GetProperty("input").GetProperty("init_image").GetString()
                            |> should equal "dGh1bWJuYWls"
                            relative <- doc.RootElement.GetProperty("output").GetProperty("path").GetString()
                            let full = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar))
                            Directory.CreateDirectory(Path.GetDirectoryName full) |> ignore
                            File.WriteAllBytes(full, [| 0x1Auy; 0x45uy; 0xDFuy; 0xA3uy |])
                            TestMocks.jsonResponse HttpStatusCode.Accepted $"""{{"job_id":"video-1","state":"completed","output":"{relative}","error_code":null}}"""
                        | _ -> TestMocks.jsonResponse HttpStatusCode.NotFound "{}")
                use http = new HttpClient(handler, disposeHandler = true)
                use provider = new LocalMediaVideoProvider.LocalMediaVideoProvider({ BaseUrl = "http://127.0.0.1:18761"; ProviderId = "stable_diffusion_cpp_video"; ModelId = "video.fastwan2.2-ti2v-5b"; OutputRoot = root }, http, TimeSpan.Zero)
                let! result = provider.Generate({ Prompt = "ocean"; Width = 1280; Height = 704; Frames = 61; Fps = 12; Steps = 9; Seed = 42; InitImageBase64 = Some "dGh1bWJuYWls"; ProviderId = None; ModelId = None })
                match result with
                | Error error -> failwith error
                | Ok video ->
                    video.OutputFormat |> should equal "webm"
                    video.FrameCount |> should equal 61
                    String.IsNullOrWhiteSpace relative |> should equal false
            finally
                if Directory.Exists root then Directory.Delete(root, true)
        }

    [<Fact>]
    let ``Local media video provider routes an explicit LTX profile`` () =
        task {
            let root = Path.Combine(Path.GetTempPath(), "lmvs-ltx-test-" + Guid.NewGuid().ToString("N"))
            Directory.CreateDirectory root |> ignore
            try
                let handler =
                    TestMocks.StubHttpHandler(fun req ->
                        match req.Method.Method, req.RequestUri.AbsolutePath with
                        | "POST", "/v1/media/jobs" ->
                            let body = req.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                            use doc = JsonDocument.Parse body
                            doc.RootElement.GetProperty("provider_id").GetString() |> should equal "native_ltx_video"
                            doc.RootElement.GetProperty("model_id").GetString() |> should equal "video.ltx-2.3-distilled"
                            let input = doc.RootElement.GetProperty "input"
                            (input.GetProperty("width").GetInt32(), input.GetProperty("height").GetInt32(), input.GetProperty("frames").GetInt32(), input.GetProperty("fps").GetInt32(), input.GetProperty("steps").GetInt32())
                            |> should equal (512, 288, 241, 24, 8)
                            input.TryGetProperty("init_image") |> fst |> should equal false
                            let relative = doc.RootElement.GetProperty("output").GetProperty("path").GetString()
                            let full = Path.Combine(root, relative.Replace('/', Path.DirectorySeparatorChar))
                            Directory.CreateDirectory(Path.GetDirectoryName full) |> ignore
                            File.WriteAllBytes(full, [| 0x1Auy; 0x45uy; 0xDFuy; 0xA3uy |])
                            TestMocks.jsonResponse HttpStatusCode.Accepted $"""{{"job_id":"ltx-video-1","state":"completed","output":"{relative}","error_code":null}}"""
                        | _ -> TestMocks.jsonResponse HttpStatusCode.NotFound "{}")
                use http = new HttpClient(handler, disposeHandler = true)
                use provider = new LocalMediaVideoProvider.LocalMediaVideoProvider({ BaseUrl = "http://127.0.0.1:18761"; ProviderId = "stable_diffusion_cpp_video"; ModelId = "video.fastwan2.2-ti2v-5b"; OutputRoot = root }, http, TimeSpan.Zero)
                let! result =
                    provider.Generate(
                        { Prompt = "cinematic ocean"
                          Width = 512
                          Height = 288
                          Frames = 241
                          Fps = 24
                          Steps = 8
                          Seed = 42
                          InitImageBase64 = None
                          ProviderId = Some "native_ltx_video"
                          ModelId = Some "video.ltx-2.3-distilled" }
                    )
                match result with
                | Error error -> failwith error
                | Ok video -> video.FrameCount |> should equal 241
            finally
                if Directory.Exists root then Directory.Delete(root, true)
        }

module SdCppVideoProviderTests =
    let private video = Convert.ToBase64String([| 0x1Auy; 0x45uy; 0xDFuy; 0xA3uy |])

    [<Fact>]
    let ``Direct stable diffusion provider rejects per-request model routing`` () =
        task {
            let mutable called = false
            let handler = TestMocks.StubHttpHandler(fun _ -> called <- true; TestMocks.jsonResponse HttpStatusCode.OK "{}")
            use client = new HttpClient(handler, disposeHandler = true)
            use provider = SdCppVideoProvider.SdCppVideoProvider("http://127.0.0.1:1234", client)
            let! result =
                provider.Generate(
                    { Prompt = "ocean"
                      Width = 512
                      Height = 288
                      Frames = 121
                      Fps = 24
                      Steps = 8
                      Seed = 42
                      InitImageBase64 = None
                      ProviderId = Some "native_ltx_video"
                      ModelId = Some "video.ltx-2.3-distilled" }
                )
            match result with
            | Ok _ -> failwith "Expected explicit model routing to be rejected"
            | Error error -> error.Contains("LMVS_VIDEO_PROVIDER=local-media", StringComparison.Ordinal) |> should equal true
            called |> should equal false
        }

    [<Fact>]
    let ``Video provider requires advertised vid_gen capability`` () =
        task {
            let handler =
                TestMocks.StubHttpHandler(fun _ ->
                    TestMocks.jsonResponse HttpStatusCode.OK """{"supported_modes":["img_gen"]}""")

            use client = new HttpClient(handler, disposeHandler = true)
            use provider = SdCppVideoProvider.SdCppVideoProvider("http://127.0.0.1:1234", client)
            let! health = provider.HealthCheck()

            health.Ready |> should equal false
            health.SupportedModes |> should equal [ "img_gen" ]
            health.ModelName |> should equal None
        }

    [<Fact>]
    let ``Video provider submits and polls native async contract`` () =
        task {
            let paths = ResizeArray<string>()
            let mutable submissionBody = ""

            let handler =
                TestMocks.StubHttpHandler(fun req ->
                    paths.Add req.RequestUri.AbsolutePath

                    match req.Method.Method, req.RequestUri.AbsolutePath with
                    | "GET", "/sdcpp/v1/capabilities" ->
                        TestMocks.jsonResponse HttpStatusCode.OK """{"supported_modes":["img_gen","vid_gen"]}"""
                    | "POST", "/sdcpp/v1/vid_gen" ->
                        submissionBody <- req.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                        TestMocks.jsonResponse HttpStatusCode.Accepted """{"id":"job_1","status":"queued","poll_url":"/sdcpp/v1/jobs/job_1"}"""
                    | "GET", "/sdcpp/v1/jobs/job_1" ->
                        TestMocks.jsonResponse HttpStatusCode.OK $"""{{"id":"job_1","status":"completed","result":{{"output_format":"webm","mime_type":"video/webm","fps":16,"frame_count":33,"b64_json":"{video}"}}}}"""
                    | _ -> TestMocks.jsonResponse HttpStatusCode.NotFound "{}")

            use client = new HttpClient(handler, disposeHandler = true)
            use provider = SdCppVideoProvider.SdCppVideoProvider("http://127.0.0.1:1234", client, TimeSpan.Zero)

            let! result =
                provider.Generate(
                    { Prompt = "fox walking"
                      Width = 832
                      Height = 480
                      Frames = 34
                      Fps = 16
                      Steps = 28
                      Seed = 42
                      InitImageBase64 = None
                      ProviderId = None
                      ModelId = None }
                )

            match result with
            | Error error -> failwith error
            | Ok output ->
                output.FrameCount |> should equal 33
                output.MimeType |> should equal "video/webm"
                output.VideoBase64 |> should equal video

            paths |> Seq.toList |> should equal [ "/sdcpp/v1/capabilities"; "/sdcpp/v1/vid_gen"; "/sdcpp/v1/jobs/job_1" ]

            use payload = JsonDocument.Parse submissionBody
            payload.RootElement.GetProperty("video_frames").GetInt32() |> should equal 33
            payload.RootElement.GetProperty("init_image").ValueKind |> should equal JsonValueKind.Null
            payload.RootElement.GetProperty("strength").GetDouble() |> should equal 0.60
            let sample = payload.RootElement.GetProperty "sample_params"
            sample.GetProperty("scheduler").GetString() |> should equal "smoothstep"
            sample.GetProperty("sample_steps").GetInt32() |> should equal 28
            sample.GetProperty("flow_shift").GetDouble() |> should equal 5.0
            sample.GetProperty("guidance").GetProperty("txt_cfg").GetDouble() |> should equal 5.0
        }

    [<Fact>]
    let ``Video provider selects distilled defaults for an advertised FastWan model`` () =
        task {
            let mutable submissionBody = ""

            let handler =
                TestMocks.StubHttpHandler(fun req ->
                    match req.Method.Method, req.RequestUri.AbsolutePath with
                    | "GET", "/sdcpp/v1/capabilities" ->
                        TestMocks.jsonResponse
                            HttpStatusCode.OK
                            """{"supported_modes":["vid_gen"],"model":{"name":"FastWan2.2-TI2V-5B-q6_k.gguf"}}"""
                    | "POST", "/sdcpp/v1/vid_gen" ->
                        submissionBody <- req.Content.ReadAsStringAsync().GetAwaiter().GetResult()
                        TestMocks.jsonResponse HttpStatusCode.Accepted """{"id":"job_fast","status":"queued","poll_url":"/sdcpp/v1/jobs/job_fast"}"""
                    | "GET", "/sdcpp/v1/jobs/job_fast" ->
                        TestMocks.jsonResponse HttpStatusCode.OK $"""{{"id":"job_fast","status":"completed","result":{{"output_format":"webm","mime_type":"video/webm","fps":24,"frame_count":121,"b64_json":"{video}"}}}}"""
                    | _ -> TestMocks.jsonResponse HttpStatusCode.NotFound "{}")

            use client = new HttpClient(handler, disposeHandler = true)
            use provider = SdCppVideoProvider.SdCppVideoProvider("http://127.0.0.1:1234", client, TimeSpan.Zero)

            let! result =
                provider.Generate(
                    { Prompt = "cable car moves uphill"
                      Width = 640
                      Height = 352
                      Frames = 121
                      Fps = 24
                      Steps = 0
                      Seed = 42
                      InitImageBase64 = None
                      ProviderId = None
                      ModelId = None }
                )

            match result with
            | Error error -> failwith error
            | Ok output -> output.FrameCount |> should equal 121

            use payload = JsonDocument.Parse submissionBody
            let sample = payload.RootElement.GetProperty "sample_params"
            sample.GetProperty("scheduler").GetString() |> should equal "lcm"
            sample.GetProperty("sample_steps").GetInt32() |> should equal 9
            sample.GetProperty("flow_shift").GetDouble() |> should equal 3.0
            sample.GetProperty("guidance").GetProperty("txt_cfg").GetDouble() |> should equal 1.0
        }

    [<Theory>]
    [<InlineData("http://localhost:1234")>]
    [<InlineData("http://192.168.1.5:1234")>]
    [<InlineData("https://127.0.0.1:1234")>]
    let ``Video provider rejects non explicit HTTP IPv4 loopback`` url =
        (fun () -> SdCppVideoProvider.SdCppVideoProvider(url) |> ignore)
        |> should throw typeof<ArgumentException>

module RenderReadinessRegressionTests =
    [<Fact>]
    let ``LTX availability does not depend on FastWan availability`` () = task {
        let handler = TestMocks.StubHttpHandler(fun req ->
            if req.RequestUri.AbsolutePath = "/health" then TestMocks.jsonResponse HttpStatusCode.OK """{"status":"ok"}"""
            else TestMocks.jsonResponse HttpStatusCode.OK """{"providers":[{"provider_id":"native_ltx_video","models":[{"model_id":"video.ltx-2.3-distilled","qualified":true,"status":"available"}]}]}""")
        use http = new HttpClient(handler)
        use client = new LocalMediaClient.Client({ BaseUrl = "http://127.0.0.1:18761"; ProviderId = "native_ltx_video"; ModelId = "video.ltx-2.3-distilled"; OutputRoot = "" }, http)
        let! health = client.HealthCheck()
        Assert.True health.Ready
    }

    [<Fact>]
    let ``Render timeout cancels only its submitted job`` () = task {
        let paths = ResizeArray<string>()
        let handler = TestMocks.StubHttpHandler(fun req ->
            paths.Add req.RequestUri.AbsolutePath
            TestMocks.jsonResponse (if req.RequestUri.AbsolutePath.EndsWith("/cancel") then HttpStatusCode.OK else HttpStatusCode.Accepted)
                """{"job_id":"owned-job","state":"running","output":"out.webm","error_code":null}""")
        use http = new HttpClient(handler)
        use client = new LocalMediaClient.Client({ BaseUrl = "http://127.0.0.1:18761"; ProviderId = "native_ltx_video"; ModelId = "video.ltx-2.3-distilled"; OutputRoot = "" }, http, TimeSpan.Zero, TimeSpan.Zero)
        let! result = client.SubmitAndPollMedia("key", "video.generate", "fox", "out.webm", 512, 288, 8, 42, ignore)
        Assert.True(Result.isError result)
        Assert.Equal<string list>(["/v1/media/jobs"; "/v1/media/jobs/owned-job/cancel"], List.ofSeq paths)
    }

    [<Fact>]
    let ``Submission reports sanitized provider error code`` () = task {
        let handler = TestMocks.StubHttpHandler(fun _ -> TestMocks.jsonResponse HttpStatusCode.ServiceUnavailable """{"error_code":"model_unavailable"}""")
        use http = new HttpClient(handler)
        use client = new LocalMediaClient.Client({ BaseUrl = "http://127.0.0.1:18761"; ProviderId = "native_ltx_video"; ModelId = "video.ltx-2.3-distilled"; OutputRoot = "" }, http)
        let! result = client.SubmitMedia("key", "video.generate", "fox", "out.webm", 512, 288, 8, 42)
        Assert.Equal(Error "Local media submit failed: HTTP 503: model_unavailable", result)
    }
    [<Fact>]
    let ``User cancellation cancels only its submitted job`` () = task {
        use cancellation = new System.Threading.CancellationTokenSource()
        let paths = ResizeArray<string>()
        let handler = TestMocks.StubHttpHandler(fun req ->
            paths.Add req.RequestUri.AbsolutePath
            cancellation.Cancel()
            TestMocks.jsonResponse (if req.RequestUri.AbsolutePath.EndsWith("/cancel") then HttpStatusCode.OK else HttpStatusCode.Accepted)
                """{"job_id":"owned-job","state":"running","output":"out.webm","error_code":null}""")
        use http = new HttpClient(handler)
        use client = new LocalMediaClient.Client({ BaseUrl = "http://127.0.0.1:18761"; ProviderId = "native_ltx_video"; ModelId = "video.ltx-2.3-distilled"; OutputRoot = "" }, http, TimeSpan.Zero, TimeSpan.FromMinutes 5.0)
        let! result = client.SubmitAndPollMedia("key", "video.generate", "fox", "out.webm", 512, 288, 8, 42, ignore, cancellationToken = cancellation.Token)
        Assert.True(Result.isError result)
        Assert.Equal<string list>(["/v1/media/jobs"; "/v1/media/jobs/owned-job/cancel"], List.ofSeq paths)
    }
