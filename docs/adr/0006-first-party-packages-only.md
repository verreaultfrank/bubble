# 0006: Unity first-party packages only; pinned versions

**Status:** Accepted (grilling #14, 2026-12-10)

## Context

Kids-category rules (#3) forbid third-party SDKs that send identifiers. The IAP research (#7) found that even Unity IAP 5.4+ may send device identifiers. Every dependency is also something agents must understand. Agent sessions run on different machines and must use the same editor for the pre-push gate (#6).

## Decision

- Allowed: Unity first-party packages and Unity IAP. Anything else (Asset Store items, open-source libraries, DI frameworks such as VContainer or Zenject, DOTween, UniTask, Odin) needs its own ADR covering its network and identifier behavior, licence and why we cannot write it ourselves.
- The editor is pinned at **6000.3.30f1** and every package version is pinned in `Packages/manifest.json`. Upgrades happen only through a Technical Director Ticket that runs the PrePush suite and gets an Editor QA pass.
- English only at launch. The Unity Localization package is added only when a second language is decided.

## Consequences

- We write small helpers ourselves (tweens, pooling, timers).
- No package drifts in through a feature PR; reviewers reject unexplained manifest changes.
- The Unity IAP identifier risk from #7 remains open and is verified by the Release Engineer with a proxy test.
