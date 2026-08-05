# Provider-Neutral Media Consumer Plan

**Status:** Approved direction; planning only. FastWan remains the qualified default. MiniMax H3 and LTX 2.3/2.2 are future optional providers and are not implemented by this plan.

**Goal:** Let Codex and LMVideoStudio submit image or video jobs with runtime generation controls, discover the selected provider's real capabilities, preserve native audio deliberately, and apply Radeon finishing only when the requested delivery format requires it.

**Contract owner:** Agent System Kit owns the loopback local-media v1 contract and provider adapters. LMVideoStudio owns project/block intent, its public API and UI, artifact containment, project persistence, finishing policy, and export.

ComfyUI may be used outside the application to prototype and compare workflows,
but LMVideoStudio must not require it or persist its workflow schema. LM Studio
and Open WebUI are likewise diagnostic or future comparison tools rather than
core application dependencies; the smaller loopback services remain the
preferred predictable runtime boundary.

## Preserve the current baseline

The current media branch is working evidence, not disposable migration noise:

- Lemonade is the default **text** provider and Ollama is an explicit compatibility choice. This lifecycle stays separate from media generation.
- Images default to the Agent System Kit local-media service, with explicit Lemonade/worker compatibility modes.
- Video can use the shared `stable_diffusion_cpp_video/video.fastwan2.2-ti2v-5b` profile. The legacy direct stable-diffusion.cpp path remains explicit.
- FastWan's qualified defaults are 1280x704, 61 frames, 12 fps, 9 LCM steps, CFG 1, flow shift 3, and 0.60 image strength.
- The in-progress persistent Radeon worker, colour contract, FidelityFX upscaling/frame generation, scene-cut handling, and AMF encoding remain the finishing baseline.

This plan must be implemented additively. It must not replace, stash, or reinterpret those findings.

## Current integration map

```text
LMVideoStudio UI / Codex caller
  -> LMVideoStudio Host block image/video routes
     -> text: LocalAiProvider (Lemonade default; Ollama explicit)
     -> image: MediaGenerationProvider
        -> Agent System Kit LocalMediaClient or explicit compatibility provider
     -> video: BlockVideoGeneration
        -> SdCppVideoProvider.IVideoProvider
           -> LocalMediaVideoProvider -> Agent System Kit v1
           -> direct stable-diffusion.cpp compatibility path
  -> project-contained generated artifact
  -> BakeJobService
     -> conditional Radeon finishing
     -> FFmpeg/AMF assembly and export
```

Implemented behavior already accepts runtime `width`, `height`, `frames`, `fps`, `steps`, and `seed` at the Host video route. The client currently hard-codes the qualified five-second FastWan values. The local-media image adapter also loses the caller's render dimensions/steps/seed by using a fixed 1024x1024, 9-step, seed-42 submission. Capability discovery is reduced to a ready boolean, and generated artifacts retain a path but no provider/output facts needed for automatic finishing.

## Smallest stable LMVideoStudio request

Keep LMVideoStudio's public request provider-neutral. Provider-specific prompt compilation and defaults belong behind the Agent System Kit provider/model profile.

```json
{
  "prompt": "subject action only",
  "width": 1280,
  "height": 704,
  "frames": 61,
  "fps": 12,
  "steps": 9,
  "seed": 42,
  "audio": { "mode": "preserve" },
  "finishing": {
    "mode": "auto",
    "targetWidth": 1080,
    "targetHeight": 1920,
    "targetFps": 24
  }
}
```

Presence rules:

- `width`, `height`, `frames`, `fps`, `steps`, and `seed` remain optional at the public LMVideoStudio route so existing callers keep today's FastWan defaults. When present, LMVideoStudio forwards the exact validated values.
- `audio.mode` is `preserve`, `generate`, `replace`, `mute`, or `mix_environment`. Unsupported modes fail capability validation; they never silently become `mute`.
- `finishing.mode` is `auto`, `off`, or `required`. Generation values describe the requested model output; target values describe delivery output.
- Provider and model remain configuration-selected by default. An eventual explicit override must name both IDs and must match an advertised, qualified profile.
- Image jobs use the same runtime width/height/steps/seed fields. Video-only fields are absent, not zero.

## Required additive Agent System Kit v1 extensions

LMVideoStudio must not infer MiniMax, LTX, or FastWan behavior from model-name strings. Before consuming richer behavior, the contract owner should add optional, backward-compatible metadata:

- Per model: operations, modalities, supported/default width and height, resolution multiple, duration/frame limits, FPS choices, frame-count rule, steps range/default, input-reference modes, native-audio support, audio format, qualification state, and qualification evidence version.
- Per completed job: actual width, height, frame count, FPS, duration, container, video codec, whether audio is present, audio sample rate/channels, provider/model/profile revision, and warnings.
- Optional request input: structured `audio` intent. Unknown fields must either be explicitly rejected by the advertised contract revision or preserved by intermediaries; silent dropping is not acceptable.
- Stable capability-validation errors for unsupported dimensions, frame count, FPS, steps, reference mode, audio mode, and incompatible combinations.

The shared service continues to own provider-specific normalization such as FastWan's `4n+1` frame rule and future H3 timing/reference prompt compilation. LMVideoStudio owns user-visible validation against advertised limits and displays the normalized/actual result.

## Conditional finishing decision

Persist a small generated-media receipt beside the project artifact using optional fields so older project files remain readable. The receipt contains the requested values, actual output facts, provider/model/profile revision, native-audio facts, and applied finishing stages.

`auto` finishing compares the receipt with delivery targets:

1. Preserve or intentionally transform native audio according to `audio.mode`.
2. Run stabilization only when selected by the delivery preset or an explicit user choice; capability metadata does not claim that a clip is shaky.
3. Run frame generation only when actual FPS is below target FPS and the ratio/profile is qualified.
4. Run upscaling only when actual dimensions are below target dimensions and the scale/profile is qualified.
5. Run colour conversion only from recorded/qualified input colour facts; otherwise report the assumed compatibility profile.
6. Encode/mux once at the end. `required` fails if a required Radeon stage is unavailable; `auto` reports a visible skip/fallback.

Native 24-fps output at delivery resolution therefore bypasses unnecessary frame generation/upscaling, while qualified 12-fps FastWan output can still use the current 12-to-24 Radeon path.

## Work items and gates

### LMVS-1 — Consumer compatibility tests and neutral names

- Add fake-service tests for current v1, additive capability fields, unknown fields, malformed limits, unavailable/unqualified profiles, cancellation, and contained output.
- Introduce provider-neutral Host names (`MediaVideoProvider`/`MediaGenerationRequest`) while retaining the current interface/configuration as compatibility aliases during migration.
- Gate: no route, project, or environment-variable break; old service to new LMVideoStudio remains green.

### LMVS-2 — Runtime image and video inputs

- Replace the client's fixed video payload with a typed runtime options value while retaining today's values as the FastWan preset.
- Forward the real image render profile dimensions, steps, and seed through `SubmitMedia` instead of the fixed convenience call.
- Validate positive dimensions/FPS, supported steps, overflow, aspect/resolution multiples, and advertised frame rules before queueing.
- Gate: fake-provider tests prove exact values arrive at Agent System Kit; no model or GPU run is required.

### LMVS-3 — Capability discovery and generated-media receipts

- Parse and expose the selected provider/model's normalized capabilities without paths, weight details, prompts, or credentials.
- Add an LMVideoStudio status/API DTO suitable for Codex and the UI.
- Persist an optional generated-media receipt and actual output facts after containment and media validation.
- Gate: old projects load unchanged; unknown provider metadata is tolerated; absent metadata produces an explicit `unknown`, not a fabricated zero/default.

### LMVS-4 — Audio intent and conditional finishing

- Add the audio and finishing policy fields to the public Host request.
- Preserve an existing native audio stream by default when the provider reports one; support replacement/mixing only through a separately qualified audio path.
- Refactor `BakeJobService` to choose finishing stages from actual output facts plus delivery targets, while retaining explicit legacy Radeon profiles.
- Gate: fixture media covers audio preservation, mute, below/at-target FPS, below/at-target resolution, `auto`, `off`, and `required`; only one final encode/mux occurs.

### LMVS-5 — Codex/UI controls and rollout

- Expose provider/model readiness and supported runtime controls in LMVideoStudio without exposing model paths.
- Let Codex call the same Host route; do not add a second script-only generation contract.
- Keep FastWan selected by default. Show H3 or LTX only after Agent System Kit advertises a qualified profile on the current hardware/runtime.
- Gate: current five-second FastWan action remains one click; custom dimensions/frames/FPS/steps round-trip visibly; unsupported inputs fail before GPU work.

## Cross-repository rollout

1. Agent System Kit documents and tests optional capability/result/audio extensions while preserving current v1 clients.
2. LMVideoStudio accepts both current and extended responses and keeps existing FastWan behavior.
3. Agent System Kit starts emitting richer metadata for the qualified FastWan adapter.
4. LMVideoStudio enables runtime controls and receipt-driven finishing behind an opt-in setting, then makes them default after fixture and live FastWan qualification.
5. Only then may a separately qualified MiniMax H3 adapter be exposed; LTX follows the same gate in a later phase.

Rollback disables the new LMVideoStudio setting and retains the current provider IDs, routes, environment variables, artifacts, and explicit direct-provider paths. It never deletes models or rewrites project media.

## Explicit non-goals

- No MiniMax H3 or LTX adapter, workflow, weights, download, or GPU trial.
- No model/download manager implementation in this phase; only capability and provenance fields needed by its future UI.
- No change to Lemonade/Ollama text-provider selection or lifecycle.
- No automatic provider/model fallback.
- No replacement of the current Radeon-finisher work.
- No LAN/cloud endpoint, model path exposure, or provider-process ownership.
- No ComfyUI, LM Studio, or Open WebUI runtime dependency.

## Verification evidence required before completion

- Focused Host/client tests for exact request serialization and mixed contract versions.
- Project serialization compatibility for receipts absent/present/unknown.
- Fake media files proving audio and conditional-finishing decisions.
- PowerShell plan-only checks for selected Radeon stages; no GPU job required for contract work.
- One later authorized FastWan live run covering default and one custom runtime preset, with dedicated/shared VRAM and end-to-end timing recorded by the qualification owner.
- `dotnet test`, the repository's relevant preflight, and `git diff --check` after implementation changes.
