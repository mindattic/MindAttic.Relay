---
codex: 1
project: MindAttic.Relay
code: M.RLY
layer: stories
status: living
updated: 2026-10-27
---
<!-- GENERATED from MindAttic.Tickets/data/Tickets.db by `tickets db render`. Do not edit: this file is rewritten from the database; change stories and tickets with the tickets CLI. -->

# MindAttic.Relay — User Stories
> ✅ done (shipped & tested) · 🟡 partial · ⬜ planned. Every ✅ cites the test.

## Priority backlog
_Nothing recorded yet._

## Tickets
> Permanent log of every change and fix — this repo's ticket system. Rows are append-only: never
> delete or reword one; only move its Status (open → closed / wont-do) and fill in Ref. Status is
> a word, not a glyph, so tickets don't count toward the story index. Keep this section last.

| ID | Date | Type | Status | Summary | Ref |
|---|---|---|---|---|---|
| M.RLY-T1 | 2026-10-27 | docs | closed | Scaffold the MindAttic.Relay repo (agent standard files, ticket code M.RLY) and write docs/design/relay.md: the architecture every MindAttic app and machine uses to message each other (NATS + JetStream, subjects, envelope headers, security, delivery rules, outbox, versioning) and how the hub-and-spoke plan maps onto it | ba9744e |
| M.RLY-T2 | 2026-10-27 | feature | open | RELAY | — |
| M.RLY-T3 | 2026-10-27 | feature | open | Relay server: install a pinned NATS server with JetStream as a Windows service on each machine (loopback-only, TLS, local CA, credentials required), with `relay install\|status\|uninstall` | — |
| M.RLY-T4 | 2026-10-27 | feature | open | MindAttic.Relay.Contracts: Protocol Buffers message definitions with generated C# types, the envelope header names (Nats-Msg-Id, Relay-Type, Relay-Version, Relay-Source, Relay-Correlation, Relay-Sent) and the subject naming rules, as a NuGet package | — |
| M.RLY-T5 | 2026-10-27 | feature | open | MindAttic.Relay.Client: the one client every app uses (PublishAsync, SubscribeAsync with durable consumers and ack-after-handler, RequestAsync, ServeAsync, key-value access), DI via AddMindAtticRelay(), tested against a real embedded nats-server | — |
| M.RLY-T6 | 2026-10-27 | feature | open | Relay security: operator/account/user credentials with per-app subject permissions, credentials stored in MindAttic.Vault, `relay creds issue\|revoke\|list`, TLS everywhere, operator key backup | — |
| M.RLY-T7 | 2026-10-27 | feature | open | MindAttic.Relay.Outbox: save a database change and its outgoing message in one EF Core transaction, then a background dispatcher publishes it with Nats-Msg-Id = the outbox row id and marks it sent | — |
| M.RLY-T8 | 2026-10-27 | feature | open | First users: move AppBus between Orchestrator.Desktop and Tickets.Desktop onto Relay (ticket changed as an event, open-ticket and show-worker as commands), named pipes kept only as a fallback until both apps ship | — |
| M.RLY-T9 | 2026-10-27 | feature | open | Second user: KdpPublish announces `prose.book.published` (slug, ASIN, Amazon URL, KDP title id) through the outbox in the same transaction that writes the ASIN to the book record; Prose Hub and Writer refresh on it instead of on re-read | — |
| M.RLY-T10 | 2026-10-27 | feature | open | Across machines: a hub Relay server accepts leaf connections that spokes dial out (TLS, or WebSocket on 443), each spoke keeps its own JetStream domain so it works offline, the hub sources spoke streams and spokes mirror hub key-value buckets; prototype first, then `relay join\|leave` | — |
| M.RLY-T11 | 2026-10-27 | feature | open | Device credentials and auth callout: a hub service issues each enrolled device a short-lived NATS user credential, and decides per-connection permissions with an expiry (the mechanism hub-and-spoke grants use) | — |
| M.RLY-T12 | 2026-10-27 | feature | open | Relay monitoring: `relay tail <subject>`, `relay dead-letters [--replay]`, stream and consumer lag, and a Relay page in Orchestrator.Desktop showing servers, links, streams, lag and dead letters | — |
| M.RLY-T13 | 2026-10-27 | feature | open | Hub 0.1: hub seams in Orchestrator Core (IClaims, IPolicySource, IMeterSink, IOrgDirectory, ISessionDirectory) with Local implementations over today's code and OrchestratorSettings.Hub (Mode Off by default); no behaviour change | — |
| M.RLY-T14 | 2026-10-27 | feature | open | Hub 0.2: Orchestrator and Tickets hub messages defined in MindAttic.Relay.Contracts (presence, meter reading, session info, lease, policy snapshot, attach) instead of a separate Hub.Contracts library with its own protocol and envelope | — |
| M.RLY-T15 | 2026-10-27 | feature | open | Hub 1.3: MindAttic.Orchestrator.Hub service on the hub machine: MindAttic.Authentication member sign-in, device enrollment page using Relay device credentials, a devices table, served as Relay commands (no custom WebSocket control socket) | — |
| M.RLY-T16 | 2026-10-27 | feature | open | Hub 1.4: spoke side of joining: the daemon supervises the machine's Relay leaf link (Relay join), publishes presence each tick, and its state survives offline in the spoke's JetStream domain (replaces HubLink, its control socket and hub_outbox) | — |
| M.RLY-T17 | 2026-10-27 | feature | open | Hub 1.5: `orchestrator hub host\|join\|status\|leave\|devices` as thin wrappers over `relay join\|leave\|status` plus the hub service, and a dashboard hub chip (Off, Connected, Offline since) | — |
| M.RLY-T18 | 2026-10-27 | feature | open | Hub 2.6: presence and meters over Relay: spokes publish CLI roster, masked sessions, meter readings and agent summaries; the hub merges meters per login and serves org presence and usage as Relay commands | — |
| M.RLY-T19 | 2026-10-27 | feature | open | Hub 2.7: org view in the dashboard and `/org usage` across machines, remote people read-only; members and orgs live at the hub and reach spokes through the mirrored `roster` KV bucket (`hub import-org` seeds it) | — |
| M.RLY-T20 | 2026-10-27 | feature | open | Hub 3.8: terminal streams over Relay: the spoke publishes masked TermHost frames on `term.<device>.<session>.out`, viewers attach by command (replay from TermHost's ring), input on `.in` only for interact; no gateway outbound mode and no hub StreamRelay process | — |
| M.RLY-T21 | 2026-10-27 | feature | open | Hub 3.9: grants and audit at the hub, enforced by Relay auth callout (expiring per-viewer permissions on term subjects), with the spoke re-checking the hub's signed decision; `gateway grant\|revoke\|audit` go to the hub when joined | — |
| M.RLY-T22 | 2026-10-27 | feature | open | Hub 3.10: owner consent for interact: a first-use toast per grant on the owner's machine, watch-only on 30 s timeout; the spoke only reads `.in` for a consented grant | — |
| M.RLY-T23 | 2026-10-27 | feature | open | Hub 3.11: Team Wall and TermViewer through Relay (`--hub`), listing org sessions from the presence bucket beside peer-to-peer remotes | — |
| M.RLY-T24 | 2026-10-27 | feature | open | Hub 4.12: Tickets over Relay: the hub's TicketsDb is the store of record, every change is a `tix.ticket.changed` event on the TIX stream, each spoke's durable consumer keeps `data/Tickets.db` as a replica for the hooks; ticket commands (notes, status, assign, approve) are Relay commands; DB git sync only on the hub | — |
| M.RLY-T25 | 2026-10-27 | feature | open | Hub 4.13: ticket leases on Relay: `tix.cmd.claim` runs Allocate on the hub; leases live in the `leases` KV bucket where each renewal and completion is a revision-conditional update (the revision is the fence); offline grace before requeue | — |
| M.RLY-T26 | 2026-10-27 | feature | open | Hub 4.14 (MindAttic.Tickets): the tickets CLI and Tickets Desktop send writes as Relay commands to the hub when the machine has joined; read-only with a clear message when the hub can't be reached | — |
| M.RLY-T27 | 2026-10-27 | feature | open | Hub 5.15: central pacing policy in the hub's `policy` KV bucket (cutoffs, allowances, pace target, routing, weekly reserve), mirrored to every spoke so the last policy holds offline, then the defaults | — |
| M.RLY-T28 | 2026-10-27 | feature | open | Hub 5.16: per-login allowance split across devices when one Claude login is live on several machines, published as `AllowanceShare` entries in the policy bucket | — |
| M.RLY-T29 | 2026-10-27 | feature | open | Hub 5.17: opt-in remote dispatch (a spoke serves `orch.cmd.dispatch.<device>` only when its owner set AcceptDispatch) plus cross-machine rebalance and API-key failover to key-holder spokes only | — |
| M.RLY-T30 | 2026-10-27 | feature | open | Hub 6.18: operations: deploy the hub service and the hub Relay server, JetStream and hub DB backups, operator and certificate key rotation, device revocation UI, rate limits on sign-in and enrollment, optional cloud relay for members off the tailnet, version-skew and chaos tests | — |
| M.RLY-T31 | 2026-10-27 | docs | closed | docs/design/relay.md cites the foundation tickets one number low (written before the epic took M.RLY-T2): server is T3, contracts T4, client T5, security T6, outbox T7, AppBus T8, KdpPublish T9, leaf nodes T10, device credentials T11, monitoring T12 | 3891ecd |
| M.RLY-T32 | 2026-10-31 | docs | closed | Update USER_STORIES.md | — |
| M.RLY-T33 | 2026-11-02 | docs | closed | Adopt MindAttic.Agency docs-site pipeline, publish README to GitHub Pages (HOUSE-LAW-14) | — |
| M.RLY-T34 | 2026-11-02 | fix | closed | Bughunt sweep, two passes: find and fix real bugs across tracked source (user request 2026-11-02) | — |
| M.RLY-T35 | 2026-11-02 | fix | closed | Command pointer in .agent/commands said a literal $source instead of its legacy path (install.ps1 escaping bug fixed in MAT-T84); point it at the real source, or the global command when the project copy is gone | — |
| M.RLY-T36 | 2026-11-10 | chore | closed | Crash recovery: commit the command-catalog sync (.agent/commands/*.md) and regenerated docs/USER_STORIES.md left uncommitted by the session crash | — |
| M.RLY-T37 | 2026-11-10 | chore | closed | Adopt the shared docs-site pipeline: turn on GitHub Pages | — |
| M.RLY-T38 | 2026-11-17 | docs | closed | Update USER_STORIES.md | — |
| M.RLY-T39 | 2026-11-22 | feature | open | relay install: download the pinned nats-server release (version recorded in repo), verify SHA-256, install as an auto-start Windows service | — |
| M.RLY-T40 | 2026-11-22 | feature | open | Generate nats-server config: loopback-only listener, JetStream store under %ProgramData%\MindAttic\Relay, localhost monitoring, local CA and server cert, bootstrap operator/account/relay-admin credentials; idempotent re-run | — |
| M.RLY-T41 | 2026-11-22 | feature | open | relay status (running, version, JetStream usage, connections) and relay uninstall (keeps data unless --purge), plus tests that unauthenticated and non-TLS connections are refused | — |
| M.RLY-T42 | 2026-11-22 | feature | open | MindAttic.Relay.Client project: NATS.Net wrapper, connection with Vault credential, reconnect with backoff, non-blocking when offline, AddMindAtticRelay(appName), test harness starting a throwaway nats-server | — |
| M.RLY-T43 | 2026-11-22 | feature | open | Operator key creation with offline backup, per-organisation account, runbook for backing up and restoring the operator key | — |
| M.RLY-T44 | 2026-11-22 | feature | open | Orchestrator side: publish tix.ticket.changed.<id>, serve orch.cmd.show-worker via MindAttic.Relay.Client, pipe fallback behind a setting (Core/Status/AppBus.cs, AppBusHub.cs) | — |
| M.RLY-T45 | 2026-11-22 | feature | open | Tickets.Desktop side: subscribe to ticket changes, serve tix.cmd.open-ticket, send show-worker command, fall back to pipes behind the setting (Desktop/Bus/AppBus.cs, AppBusClient.cs) | — |
| M.RLY-T46 | 2026-11-22 | feature | open | Throwaway prototype: two nats servers hub/leaf, spoke offline an hour, events on both sides, restore, nothing lost or doubled, KV mirror offline; automated test | — |
| M.RLY-T47 | 2026-11-22 | feature | open | relay tail, relay streams (sizes, consumer lag) and relay dead-letters [--replay] reading the localhost monitoring endpoint | — |
| M.RLY-T48 | 2026-11-22 | feature | open | Relay page in Orchestrator.Desktop showing servers, links, streams, lag, dead letters and a plain-words health line (cross-repo) | — |
| M.RLY-T49 | 2026-11-22 | feature | open | Create MindAttic.Relay.Contracts project with per-app .proto files (prose, kdp, orch, tix, relay) and Grpc.Tools codegen for the first four messages, with round-trip tests | — |
| M.RLY-T50 | 2026-11-22 | feature | open | Subjects builders and validators for <app>.<noun>.<event>[.<key>], <app>.cmd.<verb>, term.<device>.<session>.<channel>; reject bad tokens and email patterns, with tests | — |
| M.RLY-T51 | 2026-11-22 | feature | open | RelayHeaders constants and RelayEnvelope record read/written to NATS headers, with version-skip handling (unknown type / newer version = skip) and tests; NuGet packaging to workspace feed | — |
| M.RLY-T52 | 2026-11-22 | feature | open | Define async IClaims, IPolicySource, IMeterSink, IOrgDirectory, ISessionDirectory in Orchestrator Core at today's function boundaries | — |
| M.RLY-T53 | 2026-11-22 | feature | open | Local* implementations over Allocate/Dispatcher, settings, UsageCutoffs, WeeklyAllowances, OrgRouting, MemberRoster, TermSessions; wire call sites, no behaviour change | — |
| M.RLY-T54 | 2026-11-22 | feature | open | OrchestratorSettings.Hub (Mode Off, OfflineGraceMinutes 120, AcceptDispatch false) and a test that Off builds only Local* seams | — |
| M.RLY-T55 | 2026-11-22 | feature | open | ASP.NET Core MindAttic.Orchestrator.Hub service with MindAttic.Authentication sign-in (password, TOTP), /health, own process | — |
| M.RLY-T56 | 2026-11-22 | feature | open | devices table, enrollment pages, enroll/refresh/revoke via Relay device credentials, served as orch.cmd.* commands, with tests | — |
| M.RLY-T57 | 2026-11-22 | feature | open | Hub TicketsDb as store of record publishing tix.ticket.changed on the TIX stream for every change | — |
| M.RLY-T58 | 2026-11-22 | feature | open | Spoke durable consumer applying events into data/Tickets.db, local writes refused in Join, first-join rebuild keeping .prejoin, sync skipped in Join | — |
| M.RLY-T59 | 2026-11-22 | feature | open | tix.cmd.* services for notes, status, assign, approve authorized by member role and org; replica convergence test | — |
| M.RLY-T60 | 2026-11-22 | feature | open | tix.cmd.claim running Allocate at hub, writing assignments/ticket_work and creating lease key in leases KV bucket | — |
| M.RLY-T61 | 2026-11-22 | feature | open | Revision-conditional renewals on presence tick, complete refused if revision moved, expiry after 3 ticks, offline grace requeue, spoke abort on lost lease | — |
| M.RLY-T62 | 2026-11-22 | feature | open | orchestrator next --claim in Join via Relay with 10 s timeout and plain message; tests for duplicates, grace, stale complete | — |
| M.RLY-T63 | 2026-11-22 | feature | open | deploy.ps1 publishing the hub service and hub Relay server with hub-first upgrade ordering | — |
| M.RLY-T64 | 2026-11-22 | feature | open | Hub DB and JetStream/KV backups (relay backup) with a restore drill | — |
| M.RLY-T65 | 2026-11-22 | feature | open | Rotation of operator signing keys and hub certificate without re-enrolling, device revocation UI, sign-in/enrollment rate limits, hub-move runbook and optional cloud relay | — |
| M.RLY-T66 | 2026-11-22 | feature | open | Version-skew (N-1 vs N contracts) and chaos tests (hub kill, spoke sleep, clock skew) | — |
| M.RLY-T67 | 2026-11-22 | feature | open | PublishAsync (JetStream, envelope headers, Nats-Msg-Id) and SubscribeAsync (durable consumer, ack-after-handler, bounded redelivery, dead-letter, relay_processed idempotency helper) with integration tests | — |
| M.RLY-T68 | 2026-11-22 | feature | open | RequestAsync with timeout and plain-words failure, ServeAsync service registration with stats, KeyValue get/put/conditional update/watch, with integration tests incl. reconnect after server restart | — |
| M.RLY-T69 | 2026-11-22 | feature | open | relay creds issue <app> writing per-app user credentials with subject permission profiles (orch, tix, prose, kdp, relay-admin) into MindAttic.Vault, and relay creds list; replace bootstrap credentials | — |
| M.RLY-T70 | 2026-11-22 | feature | open | relay creds revoke via account revocation list (live connections drop), plus tests for permission limits, revoked disconnect, no credentials on disk, non-TLS refused | — |
| M.RLY-T71 | 2026-11-22 | feature | open | Document the 'new cross-app messages go through Relay' standard and add tests on both sides against a throwaway server | — |
| M.RLY-T72 | 2026-11-22 | feature | open | Generate hub config (leaf listener, cert) and spoke config (one remote, pinned hub key, own JetStream domain, source/mirror streams and KV, compression off) | — |
| M.RLY-T73 | 2026-11-22 | feature | open | relay join <hub> / relay leave commands and link state, last seen and lag in relay status; NAT spoke joins over tailnet | — |
| M.RLY-T74 | 2026-11-22 | feature | open | Decide and record NKey-in-Vault vs CNG-signed challenge for device identity and implement device key handling | — |
| M.RLY-T75 | 2026-11-22 | feature | open | Enrollment API binding device public key to a member, issuing expiring credentials with auto-refresh, and revoking devices | — |
| M.RLY-T76 | 2026-11-22 | feature | open | Auth callout service returning per-connection permissions with expiry from hub state; tests for revoked device, expired grant, callout down | — |
| M.RLY-T77 | 2026-11-22 | docs | closed | 2026-11-22 morning | — |
