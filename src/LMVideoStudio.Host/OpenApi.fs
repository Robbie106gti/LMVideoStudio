namespace LMVideoStudio.Host

module OpenApi =
    let documentJson =
        """{
  "openapi": "3.0.3",
  "info": {
    "title": "LMVideoStudio Host API",
    "version": "0.1.0",
    "description": "Local REST + SSE on http://127.0.0.1:17170. Headless CLI: cli/lmvs/lmvs.ps1"
  },
  "servers": [{ "url": "http://127.0.0.1:17170" }],
  "paths": {
    "/models/video/status": {
      "get": { "summary": "Discover FastWan and LTX readiness independently without loading models", "responses": { "200": { "description": "Per-model readiness and reason" } } }
    },
    "/projects/{projectId}/blocks/{blockId}/video/cancel": {
      "post": { "summary": "Request cancellation of this block's active local-media render", "responses": { "202": { "description": "Cancellation requested" }, "404": { "description": "No active cancellable render" } } }
    },
    "/health": {
      "get": { "summary": "Host liveness", "responses": { "200": { "description": "OK" } } }
    },
    "/system/status": {
      "get": { "summary": "Bootstrap status (local AI, worker, FFmpeg)", "responses": { "200": { "description": "System status" } } }
    },
    "/api/v1/status": {
      "get": { "summary": "Combined status (CLI status command)", "responses": { "200": { "description": "health + system" } } }
    },
    "/settings/connected-accounts": {
      "get": { "summary": "OAuth connected accounts (YouTube, Meta)", "responses": { "200": { "description": "connection status" } } }
    },
    "/oauth/{provider}/start": {
      "get": { "summary": "Start OAuth PKCE flow (youtube or meta)", "responses": { "200": { "description": "authorization URL" } } }
    },
    "/oauth/callback": {
      "get": { "summary": "OAuth redirect callback", "responses": { "200": { "description": "HTML success page" } } }
    },
    "/projects/validate": {
      "post": {
        "summary": "Validate project JSON (CLI validate)",
        "requestBody": { "required": true, "content": { "application/json": { "schema": { "type": "object" } } } },
        "responses": { "200": { "description": "valid" }, "400": { "description": "invalid" } }
      }
    },
    "/api/v1/validate": {
      "post": {
        "summary": "Alias of /projects/validate",
        "responses": { "200": { "description": "valid" }, "400": { "description": "invalid" } }
      }
    },
    "/projects/{projectId}/preview": {
      "post": { "summary": "Start mockup preview job (CLI preview)", "responses": { "202": { "description": "job accepted" } } },
      "get": { "summary": "Preview artifact status", "responses": { "200": { "description": "ready" }, "404": { "description": "missing" } } }
    },
    "/api/v1/projects/{projectId}/preview": {
      "post": { "summary": "Alias of preview start", "responses": { "202": { "description": "job accepted" } } }
    },
    "/projects/{projectId}/bake": {
      "post": { "summary": "Start bake job (CLI bake)", "responses": { "202": { "description": "job accepted" } } },
      "get": { "summary": "Bake artifact status", "responses": { "200": { "description": "ready" }, "404": { "description": "missing" } } }
    },
    "/api/v1/projects/{projectId}/bake": {
      "post": { "summary": "Alias of bake start", "responses": { "202": { "description": "job accepted" } } }
    },
    "/projects/{projectId}/export/share-pack": {
      "post": { "summary": "Export YouTube + Reels share folder", "responses": { "200": { "description": "share pack created" } } }
    },
    "/projects/{projectId}/export/share-pack/upload": {
      "post": {
        "summary": "OAuth direct upload to YouTube or Meta",
        "requestBody": {
          "required": true,
          "content": {
            "application/json": {
              "schema": {
                "type": "object",
                "required": ["platform"],
                "properties": {
                  "platform": { "type": "string", "enum": ["youtube", "meta"] },
                  "title": { "type": "string" },
                  "description": { "type": "string" },
                  "pageId": { "type": "string" }
                }
              }
            }
          }
        },
        "responses": { "200": { "description": "upload started/completed" }, "400": { "description": "validation error" } }
      }
    },
    "/projects/{projectId}/blocks/{blockId}/generate": {
      "post": {
        "summary": "Generate thumbnail variants (variantCount 1 or 3)",
        "requestBody": { "content": { "application/json": { "schema": { "type": "object", "properties": { "variantCount": { "type": "integer" }, "prompt": { "type": "string" } } } } } },
        "responses": { "202": { "description": "generation started" } }
      }
    },
    "/projects/{projectId}/blocks/{blockId}/video/generate": {
      "post": {
        "summary": "Generate a video through the qualified FastWan default or an explicitly selected local-media provider",
        "requestBody": { "content": { "application/json": { "schema": { "type": "object", "properties": { "prompt": { "type": "string" }, "width": { "type": "integer" }, "height": { "type": "integer" }, "frames": { "type": "integer" }, "fps": { "type": "integer" }, "steps": { "type": "integer" }, "seed": { "type": "integer" }, "useInitImage": { "type": "boolean" }, "providerId": { "type": "string" }, "modelId": { "type": "string" } } } } } },
        "responses": { "202": { "description": "video generated and attached to the block" }, "400": { "description": "provider disabled, unavailable, or generation failed" } }
      }
    },
    "/jobs/{jobId}/events": {
      "get": { "summary": "SSE job progress", "responses": { "200": { "description": "text/event-stream" } } }
    }
  }
}"""
