# External model and tool discovery intake

**Status:** proposed, documentation only
**Reviewed:** 2026-08-28

## Decision

Use external directories and graph tools only to discover local-media candidates. They do not qualify a model, runtime, provider, or commercial-use path. Start with one manual Connected Papers pilot; use Futurepedia only as an optional second discovery channel. Defer the other reviewed tools unless a specific research question needs them.

This proposal does not change LMVideoStudio's qualified provider stack, defaults, dependencies, automation, or runtime behavior. It does not authorize an account, subscription, API integration, security scan, model download, or model exposure.

The source video, [Websites Smart People Use That Average People Never Heard Of](https://www.youtube.com/watch?v=LUzZdtHhSqQ), supplied candidate names only. It is not evidence for any finding below. Privacy.com is explicitly out of scope.

## Recommended intake

Discovery and qualification remain separate:

1. Record a narrow research question and the existing qualified baseline it might improve.
2. Search a discovery source manually without confidential prompts, project data, credentials, or unpublished client information.
3. Limit the shortlist to three candidates and deduplicate it against existing plans and qualified profiles.
4. Replace every directory claim with authoritative evidence: the official paper, model card, source repository, release or revision, file manifest and checksums, runtime documentation, and current license/commercial-use terms.
5. Complete the no-download preflight below. Stop if any gate fails or evidence remains ambiguous.
6. Only in a separately approved qualification task, download exact pinned artifacts and run a bounded smoke test outside LMVideoStudio.
7. Review performance, memory, stability, and output quality. A candidate becomes selectable only through LMVideoStudio's existing explicit qualification and provider-contract process.

Connected Papers and Futurepedia can populate step 2. They can never satisfy steps 4 through 7.

## Current official-source findings

Pricing and availability are a point-in-time review as of 2026-08-28 and must be refreshed before purchase, account creation, API use, or integration.

| Tool | Officially described capability and access | Material limitations, privacy, or licensing | LMVideoStudio decision |
| --- | --- | --- | --- |
| Connected Papers | Builds visual similarity graphs from the Semantic Scholar corpus using co-citation and bibliographic coupling. Its official pricing page lists five free graphs per month and paid Academic and Business access. | The terms distinguish non-commercial Academic use from Business use and disclaim accuracy and availability. Search text, account and usage information may be collected; the privacy policy identifies service providers and analytics and states that data is stored in Microsoft Azure. | **Pilot manually.** Good for paper-neighborhood discovery. Use non-confidential queries and verify every result through the publisher, paper, model card, and repository. |
| Futurepedia | A HubSpot-owned AI education site and curated tool directory. The newsletter is advertised as free; its terms also describe paid services with fees shown at checkout and recurring renewals. | Its editorial policy describes human review but also affiliate/referral compensation. HubSpot terms and privacy terms apply. A directory listing is not proof of model origin, capability, license, safety, or hardware support. | **Optional discovery only.** Use it to collect candidate names, never as qualification evidence. No purchase or account is part of the pilot. |
| OpenCorporates | Provides company records from public sources with provenance through a versioned API. It offers share-alike access for qualifying open projects and separate commercial options. | API access requires an account/key and plan-dependent limits. Source records can be incomplete or stale; a null source-terms field does not mean unrestricted reuse. Current privacy and license terms require review before account or API use. | **Defer.** Potentially useful for confirming a vendor's legal entity, not its model capability, ownership, or license. |
| ImportYeti | Searches U.S. sea-freight bill-of-lading records obtained from public customs data. A free human-use account is offered; data/API purchases are separate. | It omits air and land freight, may omit confidential records and older data, and disclaims completeness. Its terms prohibit bots and automated scraping without separate rights. | **Defer.** Low relevance; at most, manual vendor-provenance context for a specific question. Never capability evidence. |
| PublicWWW | Searches indexed public web-page source code. The official pricing page lists limited free results and paid Pro, Business, and Enterprise tiers; paid tiers list API-related access. | The terms prohibit scraping and allow automated access only through the API. Indexed third-party code remains third-party content, and the service warns against sending sensitive commercial information. | **Defer.** At most, manual evidence that public sites expose a technology pattern. It cannot establish model quality, provenance, or permission to reuse code. |
| Windy | Offers weather forecast visualization and API access. The API terms describe a free development-only Trial and paid Professional use. | The Trial is not for production; session limits and restrictions on extracting, storing, or redistributing underlying weather data apply. API registration involves keys, app/project identifiers, request and activity data. | **Exclude from this intake.** Relevant only to a future weather-specific media feature, not local-model qualification. |
| Shodan | Indexes internet-connected services and exposes search/API capabilities; on-demand scanning and some datasets require paid access or credits. | It is a security-relevant service with account, key, quota, and usage terms. Search results can expose third-party systems; active scanning is outside this proposal. | **Exclude from the pilot.** Any future use must be lawful, defensive, and limited to assets the user owns or is explicitly authorized to assess. No third-party search or scan is authorized here. |
| WiGLE | Catalogues user-contributed wireless-network observations and exposes an API for mapping/research use. | Its published data license is for individual, non-commercial use and restricts distribution and commercial benefit. Location and wireless-network observations are sensitive. | **Exclude from the pilot and commercial workflow.** Any future use must be lawful, defensive, and explicitly authorized; no third-party scanning or mapping is authorized here. |
| FBI Vault | Publishes selected FBI records released under FOIA and other public-release processes. | The FBI warns that historical files may not meet current processing standards, may have poor image quality, and can contain disturbing or outdated material. Records may be redacted and are not technical model evidence. | **Exclude from this intake.** It may be a primary source for a narrowly scoped historical question, not local-media qualification. |

## Bounded pilot

**Research question:** Which publicly documented local video-inference methods published in the previous 12 months might improve generation speed or memory use on a Windows system with a 16 GB AMD GPU without weakening the existing qualified FastWan profile?

**Budget and method:**

- One researcher, at most 90 minutes.
- One Connected Papers graph seeded from an official, relevant inference paper already identified through a publisher or author repository.
- Optionally, one manual Futurepedia search only to compare discovery coverage.
- At most three candidate records. No login if the public experience is sufficient; no paid tier, trial, API, browser extension, automation, or confidential query.
- Deliver only a Markdown shortlist with citations and an evidence-gap verdict: `reject`, `hold`, or `eligible for separate preflight`.
- Do not download weights, clone code, install a runtime or driver, modify LMVideoStudio, expose a provider/model, or generate media.

The pilot succeeds if it answers the question with authoritative citations and either identifies at least one candidate eligible for a separate preflight or records a defensible clean no-op. Finding a new model is not required.

## Qualification gates

A candidate is not eligible for download or implementation until all applicable gates are recorded:

- **Identity:** canonical organization, repository/model-card URL, immutable revision or release, exact artifact names, and publisher-provided checksums or a plan to record local hashes.
- **Authority:** an official paper/model card and official repository support every material capability claim; directory, video, social, and benchmark-summary claims are treated only as leads.
- **Terms:** current model, code, dataset, and runtime licenses are identified separately, including commercial-use, attribution, geography, output, and redistribution conditions. Ambiguity is a stop condition, not an inferred permission.
- **Hardware/runtime:** documented Windows and AMD compatibility, supported precision/quantization, minimum RAM/VRAM, expected temporary storage, required drivers, and known unsupported kernels are explicit.
- **Security and provenance:** release artifacts come from canonical sources; executable or pickle-based artifacts are identified; revision and hashes can be pinned; no unreviewed install script receives elevated privileges.
- **Baseline relevance:** the candidate has a credible path to improve a named metric or capability over the existing qualified profile. Directory popularity alone does not qualify it.
- **Bounded validation:** a separately approved smoke test has fixed prompt/seed/settings, timeout, memory ceiling, output location, cleanup path, and technical plus visual review criteria.
- **Integration:** qualification does not silently change defaults. Provider selection, readiness checks, errors, status reporting, and model exposure must follow the existing explicit provider contract.

## Storage and download preflight

No artifact is downloaded during discovery. Before a later approved download:

1. Resolve the exact destination and cache policy; do not rely on an unresolved environment variable or default cache.
2. Record every required model/runtime file, expected byte size, immutable revision, source URL, license, and expected checksum where published.
3. Verify free space on the destination volume for all artifacts plus unpacking/conversion workspace and output; require at least the larger of 20% headroom or the documented peak temporary requirement.
4. Verify system RAM, VRAM, GPU architecture, driver/runtime version, and quantization support against official documentation before transfer.
5. Use a resumable, checksum-verifiable download from the canonical publisher. Treat checksum mismatch, unexpected file growth, authorization prompts, or destination drift as failure.
6. Define deletion and cache-retention behavior before starting. Do not delete a qualified or recently used model merely to make room for an unqualified candidate.

## Explicit stop conditions

Stop and record `reject` or `hold` when any of these applies:

- no canonical paper, model card, repository, release, or artifact provenance;
- missing, conflicting, or ambiguous model/code/data/commercial-use terms;
- the discovery service requires a purchase, subscription, API key, sensitive query, automated collection, or terms outside this approval;
- the candidate requires unsupported Windows/AMD kernels, exceeds measured disk/RAM/VRAM limits, or lacks a bounded fallback;
- the candidate duplicates an existing qualified profile without a measurable expected advantage;
- required files, revisions, sizes, or checksums cannot be pinned before transfer;
- the proposed test needs administrator access, a driver/runtime change, external upload, cloud inference, or a third-party security/wireless scan;
- output review cannot be performed with a fixed comparable prompt and recorded settings;
- evidence quality is insufficient after the 90-minute pilot budget.

## Risks and controls

- **Marketing and popularity bias:** candidate directories optimize discovery, not technical truth. Keep the authority chain and three-candidate cap.
- **Stale terms or pricing:** recheck official pages at the moment an account, purchase, download, or commercial decision is proposed.
- **Confidentiality leakage:** use generic research questions and never submit client names, media, prompts, credentials, unpublished plans, or local paths.
- **Supply-chain risk:** pin canonical revisions and hashes before execution; separate model, code, and dataset licenses.
- **Benchmark mismatch:** compare on the actual Windows/AMD target with fixed settings and output review, not vendor-reported numbers alone.
- **Tool-scope drift:** security, wireless, corporate, shipping, weather, and historical-record tools remain excluded unless a separately approved question genuinely requires them.

## Non-goals

- Implementing a discovery-tool, model, provider, API, scraper, or security integration.
- Installing software, runtimes, drivers, browser extensions, or dependencies.
- Opening accounts, accepting new terms, subscribing, purchasing, or starting trials.
- Downloading, converting, exposing, benchmarking, or generating with a new model.
- Changing the current qualified providers, defaults, cache contents, automation, or model-retention policy.
- Scanning, searching, mapping, or assessing third-party internet or wireless assets.

## Acceptance criteria

- The video is identified as untrusted discovery material, and all findings cite official sources.
- Connected Papers and Futurepedia are explicitly discovery-only; authoritative qualification evidence is enumerated.
- The pilot has one question, a time/candidate cap, a no-download boundary, a clean-no-op outcome, and explicit stop conditions.
- Qualification includes provenance, checksum, license/commercial terms, hardware/runtime fit, storage preflight, output review, and integration gates.
- Existing qualified providers and defaults remain untouched.
- The change is documentation only and passes repository whitespace/link review.

## Rollback and removal

This proposal creates no account, model, runtime, cache entry, integration, automation, or generated output. Rollback is deletion of this document and any later pilot shortlist. If a later candidate is rejected, remove its unqualified research record or mark it rejected; do not alter the qualified provider stack or delete retained model artifacts as part of discovery cleanup.

## Official sources

### Discovery candidates

- Connected Papers: [about and methodology](https://www.connectedpapers.com/about), [pricing](https://www.connectedpapers.com/pricing), [terms](https://www.connectedpapers.com/terms), and [privacy](https://www.connectedpapers.com/privacy)
- Futurepedia: [about](https://www.futurepedia.io/about-us), [editorial guidelines](https://www.futurepedia.io/editorial-guidelines), [terms](https://www.futurepedia.io/terms-of-service), and [newsletter access](https://www.futurepedia.io/subscribe)

### Deferred or excluded candidates

- OpenCorporates: [API overview](https://api.opencorporates.com/) and [API reference](https://api.opencorporates.com/documentation/API-Reference)
- ImportYeti: [service](https://www.importyeti.com/), [FAQ](https://www.importyeti.com/faqs), [terms](https://www.importyeti.com/policies/terms), and [privacy](https://www.importyeti.com/policies/privacy)
- PublicWWW: [pricing](https://publicwww.com/prices.html) and [terms](https://publicwww.com/terms.html)
- Windy: [API](https://api.windy.com/), [Forecast API terms](https://account.windy.com/agreements/windy-forecast-api-terms-of-use), and [privacy](https://account.windy.com/agreements/privacy-policy)
- Shodan: [service overview](https://help.shodan.io/the-basics/what-is-shodan), [developer API](https://developer.shodan.io/), [API requirements](https://developer.shodan.io/api/requirements), [plans](https://book.shodan.io/getting-started/platform/), [terms](https://static.shodan.io/legal/terms.html), and [privacy](https://account.shodan.io/privacy)
- WiGLE: [FAQ](https://wigle.net/faq), [data license](https://wigle.net/eula.html), [privacy](https://wigle.net/privacy), and [API](https://api.wigle.net/swagger)
- FBI Vault: [about](https://vault.fbi.gov/about-vault) and [FOIA disclaimer](https://vault.fbi.gov/foia-disclaimer-text)
