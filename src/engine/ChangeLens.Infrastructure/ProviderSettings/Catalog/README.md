# Bundled provider model catalog

`model-catalog.json` is the model catalog that ChangeLens ships inside `ChangeLens.Infrastructure` for the
AI provider settings dialog. The engine loads it from the assembly at runtime. It never downloads the catalog at
startup or during an analysis run.

## Source

The snapshot is filtered from the public [models.dev](https://models.dev) data at
`https://models.dev/api.json`, retrieved on **2026-12-14** (UTC).

The OpenCode provider list is also intersected with the public Zen catalog at
`https://opencode.ai/inference/v1/models` from the same date.

The source data is licensed under the MIT license. The full notice is reproduced at the end of this file.

## Snapshot shape

The top level records `version`, `source`, `retrievedAt`, `providers`, and `incompatibleModels`.

For each model, only these fields are kept:

- provider (the key under `providers`)
- exact service model identifier (`id`)
- display name (`name`)
- input modalities (`inputModalities`)
- output modalities (`outputModalities`)
- structured-output capability (`structuredOutput`) when the source declares it
- context-window tokens (`contextWindowTokens`)
- maximum output tokens (`maxOutputTokens`)
- separate input-token ceiling (`inputLimitTokens`) when the source declares it

Every URL, package, environment variable, family name, routing field, price, and description is discarded. A family
name never identifies a model.

`incompatibleModels` lists, per provider, the model identifiers that were dropped for a capability incompatibility.
The list lets the shared validator reject a manually entered identifier that the catalog already knows cannot serve a
ChangeLens analysis request.

## Filtering rules

Only providers that ChangeLens supports are imported:

| models.dev provider | ChangeLens provider |
| --- | --- |
| `openai` | `openai` |
| `anthropic` | `anthropic` |
| `google` | `gemini` |
| `deepseek` | `deepseek` |
| `openrouter` | `openrouter` |
| `opencode` | `opencode` |

`local` has no catalog.

For OpenCode, keep only entries that are also chat models in the Zen catalog and are not zero-cost. Zero-cost chat
models are reserved for the OpenCode app. Keep the exact Zen service identifier without any OpenCode client prefix.

A model is listed only when all of these hold:

- It accepts `text` input and produces `text` output.
- `structuredOutput` is not explicitly `false`.
- Its limits are well-formed positive integers, with output at most context and input (when present) at most context.
- `contextWindowTokens` is at least the configured evidence binder window. The shipped value is 170,000 tokens from
  `ChangeLens:Analysis:EvidenceBinder:ContextWindowTokens`.
- When `inputLimitTokens` is present, it has room for the evidence binder's reserved input budget. With the shipped
  settings the binder input budget is 224,500 characters, which is 69,077 tokens at 3.25 characters per token.

A missing `structuredOutput` flag is not evidence of incompatibility, so the model stays listed. Unreadable or
incompatible records are dropped, never repaired.

## Refreshing the snapshot

The snapshot is refreshed **when preparing each app release**, not on application startup and not by a background job.
There is no regeneration script. Follow these steps manually:

1. Download `https://models.dev/api.json` and `https://opencode.ai/inference/v1/models` on the release preparation day.
2. Import only the six provider mappings in the table above, keeping only the fields listed in this README.
3. Intersect the `opencode` provider with the Zen catalog chat models and drop zero-cost entries.
4. Apply the filtering rules above and record capability-incompatible identifiers under `incompatibleModels`.
5. Write the compact JSON file with the current `version`, the fixed `source` value, and the new `retrievedAt` UTC date.
6. Run the engine tests: `dotnet test src/engine/ChangeLens.slnx --configuration Debug`.

## License

MIT License

Copyright (c) 2025 models.dev

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
