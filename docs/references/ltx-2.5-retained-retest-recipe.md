# LTX 2.5 retained retest recipe

**Status:** `retained_pending_hardware_upgrade`

**Qualified:** No — do not expose as a default provider yet.

**Last attempted:** 2026-08-22 on Windows, RX 9070 XT 16 GB, 32 GB system RAM.

This document preserves the portable parts of the LTX 2.5 experiment. Machine-local paths, credentials, generated media, and runtime logs intentionally remain outside Git.

## Retained model set

| Component | Source | File | SHA-256 |
|---|---|---|---|
| Distilled transformer, Q4_K_M | [Abiray/LTX-2.5-Distilled-GGUF](https://huggingface.co/Abiray/LTX-2.5-Distilled-GGUF) | `LTX-2.5-Distilled-Q4_K_M.gguf` | `0F51EB0D82B19BDDBFB3B0371A65217844EA03750F27DD733528F22152E0E0D0` |
| Gemma4 12B text encoder, INT8 ConvRot | [Lightricks/LTX-2.5](https://huggingface.co/Lightricks/LTX-2.5/tree/main) | `gemma4-12b-with-proj-ltx-2.5-comfy-int8-convrot.safetensors` | `6CE688A0AA98A5FA36A9F1E6C3F42152A498CC2B53EE8C15674C64244F91487F` |
| Video VAE, BF16 Conv | [Lightricks/LTX-2.5](https://huggingface.co/Lightricks/LTX-2.5/tree/main) | `ltx-2.5-video-vae-conv-bf16.safetensors` | `685B06EE3D9B2039647698FC4EA33175112462FC374E2777312C907897DFCE8D` |
| Audio VAE, BF16 | [Lightricks/LTX-2.5](https://huggingface.co/Lightricks/LTX-2.5/tree/main) | `ltx-2.5-audio-vae-bf16.safetensors` | `C52733D37F6A7FB7949C3DC0FB468C6CB2169E4D836983A73BABB9F0D54837A5` |
| 2x latent spatial upscaler, BF16 | [Lightricks/LTX-2.5](https://huggingface.co/Lightricks/LTX-2.5/tree/main) | `ltx-2.5-latent-spatial-upscaler-x2-bf16-1.0.safetensors` | `EB5A71FE4068EE87CCDB1C3AA635E547CA76BD2D30AE20AE889F2C325C0677E8` |

The official repository is gated. Accept its access terms and authenticate `hf` before downloading official components.

## Known-compatible runtime baseline

- ComfyUI `0.33.0`, commit `783545f689a0af730065994b46b382ae24844c99`
- PyTorch `2.9.1+rocm7.2.1`
- Comfy Kitchen `0.2.31`
- ComfyUI frontend `1.49.6`
- ComfyUI workflow templates `0.11.44`
- ComfyUI-GGUF custom node for `UnetLoaderGGUF`

Use an isolated environment. Do not upgrade or mutate a known-working shared ComfyUI installation just to reproduce this experiment.

## Portable download layout

Choose a fast model root outside the repository. Keep the Hugging Face cache outside Git as well.

```powershell
$ModelRoot = '<fast-model-root>\LTX-2.5'
$HfCache = '<model-cache-root>\huggingface'

$env:HF_HOME = $HfCache

hf download Abiray/LTX-2.5-Distilled-GGUF `
  LTX-2.5-Distilled-Q4_K_M.gguf `
  --local-dir "$ModelRoot\transformer"

hf download Lightricks/LTX-2.5 `
  text_encoders/gemma4-12b-with-proj-ltx-2.5-comfy-int8-convrot.safetensors `
  vae/ltx-2.5-video-vae-conv-bf16.safetensors `
  vae/ltx-2.5-audio-vae-bf16.safetensors `
  latent_upscale_models/ltx-2.5-latent-spatial-upscaler-x2-bf16-1.0.safetensors `
  --local-dir "$ModelRoot\support"
```

Verify every downloaded file against the hashes above before inference.

## Bounded qualification shot

Use this fixed shot before changing prompts or adding LoRAs:

> Medium shot in a warm modern cafe. A barista places a ceramic cup on the counter, steadily pours coffee from a glass carafe, sets the carafe down, then looks at the cup with a satisfied smile. One continuous action, locked tripod camera, realistic hands, stable face, stable background, natural warm colors, cinematic lighting. Soft cafe ambience and gentle pouring sound.

Negative prompt:

> blurry, low quality, distorted hands, extra fingers, unstable face, warped objects, camera shake, oversaturated colors, watermark, subtitles, text

Fixed settings:

- Seed: `42425`
- Duration: `5 seconds`
- FPS: `24`
- Base generation: `512x288`
- Latent upscale: exactly `2x`
- Delivery: `1024x576`
- Preserve the `16:9` aspect ratio throughout; do not stretch or independently rescale either axis.
- Distilled two-stage sampling from the reference workflow
- CFG: `1.0`
- No optional community LoRAs during qualification
- Tiled VAE decode: spatial `512/64`, temporal `128/32`

## 2026-08-22 result

The updated runtime fixed the older Gemma4 token-processing incompatibility. The official INT8 text encoder completed and the Q4 transformer was recognized, but sampling never started.

- Cold preparation was stopped after 23 minutes.
- Process commit reached approximately 22.5 GB.
- The text encoder and transformer overlapped in 32 GB system RAM and caused sustained paging.
- No output video was produced.
- The RX 9070 XT and ROCm backend were recognized correctly; VRAM was not the observed blocker.

## Retest gate

Retest only after one of these changes:

1. Upgrade to at least 64 GB system RAM.
2. Implement separate prompt-encoding and sampling processes so the encoder and transformer do not coexist in memory.
3. Qualify a more memory-efficient native LTX 2.5 runtime or model representation.

A successful retest must produce and validate one five-second MP4, record cold-load and warm-render times separately, verify exact `1024x576` geometry and 24 FPS, decode the entire file with FFmpeg, and visually review motion, hands, face stability, colors, and background consistency. Only then may this configuration move from `retained_pending_hardware_upgrade` to `qualified`.
