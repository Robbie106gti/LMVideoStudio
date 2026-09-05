# Local media service

LMVideoStudio defaults image generation to the Agent System Kit loopback service at `http://127.0.0.1:18761`. Images require `lemonade/image.z-image`. Video remains explicit and opt-in: set `LMVS_VIDEO_PROVIDER=local-media` to use the qualified FastWan default or select LTX 2.3 per render. The host starts only the provider process owned by a submitted job.

If the service, provider, or profile is unavailable, generation fails clearly. It does not fall back. Start the shared service separately and set `LMVS_LOCAL_MEDIA_OUTPUT_ROOT` to the same output root used by that service. When unset, LMVideoStudio uses its project store root.

Video generation defaults to provider `stable_diffusion_cpp_video` and logical model `video.fastwan2.2-ti2v-5b`. LTX renders route to `native_ltx_video/video.ltx-2.3-distilled` without changing the default. Qualified native profiles are FastWan 1280×704 or 704×1280 at 61 frames, 12 fps and 9 steps; and LTX 2.3 at 512×288/121 frames/24 fps/8 steps, 512×288/241 frames/24 fps/8 steps, or 768×448/121 frames/24 fps/8 steps. Unsupported dimensions fail before generation.

Set `LMVS_IMAGE_PROVIDER=lemonade` or `worker` only to choose a compatibility path explicitly. Set `LMVS_VIDEO_PROVIDER=sdcpp` only for the legacy FastWan service; per-render model selection requires `local-media`.

Job protocol: `GET /health`, capability discovery, `POST /v1/media/jobs` (202), status polling, and idempotent cancellation. Returned output paths must stay beneath the current project root; no media output is served over HTTP.

Video uses its own explicit operation and profile under the same job lifecycle. It does not reuse image profiles or introduce VACE implicitly. ComfyUI job IDs are cancelled through its prompt-specific cancellation route, and completed MP4 output is validated before LMVideoStudio attaches it to the block.

## Render readiness and cancellation

`GET /models/video/status` checks FastWan and LTX independently without loading models. The timeline checks availability on entry and offers a refresh button. Unavailable presets stay disabled with an explanation. `POST /projects/{id}/blocks/{blockId}/video/cancel` requests cancellation of that block's active render; local-media forwards cancellation to its owned job. A polling timeout also cancels the submitted job. Legacy direct-sdcpp cancellation remains unsupported.

The media host must receive `--local-config <machine-local-config>` to register LTX. A configured model path alone does not register the provider. Keep launchers pointed at the intended checkout, and let the shared video wrapper choose delivery dimensions unless explicitly overridden.

## Optional persistent Radeon finishing

Set `LMVS_RADEON_FINISHING=auto` or `required`, `LMVS_RADEON_FINISH_SCRIPT` to the qualified shared Radeon wrapper, and `LMVS_RADEON_FINISHER_EXE` to its persistent worker. Select `LMVS_RADEON_PROFILE=fastwan-landscape` or `youtube-short` for native FastWan source geometry and 1080p delivery. `LMVS_FSR_FRAME_GENERATION=true` enables 12-to-24-FPS finishing. These profiles require a wrapper supporting `-WorkerExe`. The existing `4k` and `1080p` profiles retain their sidecar path; LTX's native geometry is not a FastWan finishing profile.
