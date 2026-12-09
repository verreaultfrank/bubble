# IAP stack for a kids Unity game: paid unlock plus skins

Research for issue #7 (child of map #1). Researched 2026-12-08.
Scope: Unity 6.3 LTS kids game, one-time full-game unlock (non-consumable) plus fixed-price cosmetic skins (non-consumable), no ads, no accounts.
Inputs: constraints from `research/kids-compliance` (parental gate on every IAP, no accounts, no third-party SDKs sending identifiers).
Sources are first-party docs (Unity, Apple, Google, RevenueCat). Unity docs carry `last_updated` stamps (given per source); Apple and Google pages carry none. Not legal advice.

## Recommendation

**Use Unity IAP (`com.unity.purchasing` 5.x) with a locally defined catalog, no Unity Gaming Services (UGS) initialisation, no sign-in, no Remote Catalog, no D2C/webshop. Do not use RevenueCat. Do not write native StoreKit/Billing plugins.**

Why:
1. It is the first-party Unity wrapper over StoreKit 2 and Google Play Billing, so no extra network party sees purchase data. Unity documents that a project selling only through native stores with a local catalog "can skip" linking a cloud project (and can skip sign-in).
2. RevenueCat is a backend service in the purchase path. Its value (cross-platform entitlements, server validation, subscriptions) is unneeded for two non-consumable product types, and it adds a third party that receives purchase history for a Kids Category app (see "RevenueCat" below).
3. Native plugins duplicate what Unity IAP already wraps and add maintenance for no compliance gain.

## Unity IAP facts

- Current package: 5.x. Dated changelog (https://docs.unity3d.com/Packages/com.unity.purchasing@5.3/changelog/CHANGELOG.html): 5.0.0 (2025-08-07), 5.1.0 (2025-12-12), 5.2.0 (2026-02-23), 5.3.1 (2026-05-27). What's-new page (https://docs.unity.com/en-us/iap/whats-new.md, last_updated 2026-12-04) documents 5.4 and 5.5 (5.5 adds `PurchasingController`, recommended for new projects; `StoreController` remains supported). The 5.4/5.5 changelog entries were not in the changelog page read, so the exact latest version and dates were not confirmed. Pin a version explicitly at install time.
- Unity recommends Unity 6.0+ and supports 2022.3 as minimum (set-up page, last_updated 2026-11-12). 6.3 LTS is covered by "6.0 or later".
- Apple: StoreKit 2 since 5.0; min iOS 15 (StoreKit 1 fallback below that since 5.1.0). Google: Play Billing Library 8.0.0 in 5.0, 8.3.0 in 5.2.0-pre.1, 9.0.0 in 5.4 (upgrade guide https://docs.unity.com/en-us/iap/upgrade-to-iap-v5). Unity's own page lists these in different places; confirm the bundled version from the installed package's changelog.
- Codeless IAP is closed to new projects from 5.4.4 and the IAP Catalog editor button is removed; local catalog authoring in the Editor window is being migrated to the Remote Catalog (whats-new page). Define the two product types in code with a `CatalogProvider` / list of `ProductDefinition` (shown in the upgrade guide) rather than the Editor catalog, to avoid depending on a deprecating path. Whether a code-defined catalog fully avoids UGS in 5.5 should be checked in a spike (open question 1).

## Parental gate integration

- Neither Apple nor Unity IAP provides a parental gate. Apple requires you to build one (kids page: adult-level task, covers IAP and links); Ask to Buy is a separate system feature, not a substitute.
- Place the gate in your UI before calling the Unity IAP purchase method (`PurchaseProduct` / `PurchasingController.PurchaseProduct`). Also gate the Restore button (it can raise an App Store sign-in prompt) and any "open store page/privacy policy/other app" link.
- Gate must precede, not follow, the store sheet: the store sheet is the purchase commitment.
- Android: Google Play's own purchase approvals (Family Link) are a separate parent-side control that applies to Play billing and is not an API you call (https://support.google.com/families/answer/7039872). Apple's Guideline 1.3 gate requirement is the binding one; keep the same gate on Android for parity.
- Deferred purchases: Unity IAP exposes `OnPurchaseDeferred` (e.g. Ask to Buy approval) and `DeferredOrder`; show a waiting state, do not unlock (https://docs.unity.com/en-us/iap/purchases.md, last_updated 2026-02-18). Handle `OnPurchasePending` arriving at any later time, including after an app restart.

## Restore purchases

- Apple Guideline 3.1.1: "you should make sure you have a restore mechanism for any restorable in-app purchases" (https://developer.apple.com/app-store/review/guidelines/, undated, read 2026-12-08). Expose a Restore Purchases button (gated).
- Unity IAP 5: restore is `FetchPurchases()` (or `CheckEntitlement`), results arrive via `OnPurchasesFetched`; confirmed non-consumables are returned and should be marked entitled. `RestoreTransactions` moved to `StoreController`/`PurchaseService`; 5.0.2 made restore report through `OnPurchasesFetched` (upgrade guide; purchases page; changelog).
- Calling `FetchPurchases()` on each launch re-establishes entitlement without accounts, because the stores hold non-consumable ownership per store account. No server needed. Cross-store (iOS to Android) restore is not possible without accounts; accept this and say so in store text.
- Unity's note that anonymous sign-in loses purchase history on reinstall applies to the Unity Authentication/Remote Catalog flow only; with native-store restore and no UGS sign-in it does not apply.

## Receipt validation

- Unity (https://docs.unity.com/en-us/iap/receipt-validation.md, last_updated 2026-10-27): Apple local validation is done automatically by StoreKit 2; Google local validation uses `GooglePlayTangle.cs` generated from the Google Play license key; remote validation is "recommended for all transactions" but is "essential" for server-delivered content, and Unity provides no built-in remote validation service. Apple client-side receipt validation APIs are deprecated in v5 (upgrade guide).
- Fit for this game: unlocks and skins are shipped in the app, so local validation is the documented suitable case. Residual risk is tampering by rooted/jailbroken users, an acceptable loss for a small paid kids game with no server economy. A server would also be a data processor (COPPA/Families surface). Do not add one.
- Do not link a Unity cloud project just to get "verified" transaction reporting: Unity uses the Google key and project link only for reporting verification (https://docs.unity.com/en-us/iap/add-a-google-license-key-to-your-project.md, last_updated 2026-10-27). The Android warning about a missing key from 5.4.4 can be hidden by an Editor setting on that page.

## Kids-policy interaction (the main risk)

- From IAP 5.4, Unity IAP "processes Developer Data as part of the Developer Data framework" and the developer must manage consent via `UnityConsent` (whats-new, last_updated 2026-12-04; https://docs.unity.com/en-us/cloud/developer-data/user-consent.md, last_updated 2026-12-04). Unity's consent doc does not mention children/COPPA. Unity's data-safety page lists Diagnostics as collecting crash logs, app diagnostics and "device or other identifiers" marked Required, purpose Analytics, and says diagnostics collection is configured per build and does not use `UnityConsent` (https://docs.unity.com/en-us/cloud/developer-data/google-data-safety.md, last_updated 2025-06-25; user-consent page). That conflicts with the kids-compliance rule "no third-party SDK sending identifiers", so:
  - Verify with a network proxy on a release build that the app makes no Unity-service requests, with Diagnostics disabled per build (https://docs.unity.com/en-us/cloud/developer-data/configure-diagnostics-editor.md was not read).
  - Do not call `UnityServices.InitializeAsync()` and do not install the Authentication package.
  - Apple 1.3 treats Unity as a third party; "no third-party analytics" must be demonstrably true on the wire.
- Do not build randomised paid items (Apple 3.1.1 requires odds disclosure; Apple's age-rating questionnaire flags loot boxes, per kids-compliance). Skins are fixed-price non-consumables.
- Unity IAP D2C/Stripe/Coda/webshop (5.4+) opens external payment and links out: disable, since a link-out is forbidden outside a gate (Apple 1.3) and payment data would go to another party.

## RevenueCat (rejected, with evidence)

- Unity SDK needs Unity 2022.3.33+, Android target API 35+, EDM4U/Swift Package Manager setup, and has Unity IAP 5 coexistence caveats (duplicate BillingClient class errors; https://www.revenuecat.com/docs/getting-started/installation/unity, undated). RevenueCat also documents that if you finish transactions yourself on Android it will not consume/acknowledge them.
- Data: its App Privacy page states it collects purchase history and that a custom app user ID is optional with anonymous IDs supported; it does not say whether IDFA/device identifiers or IP address are collected, and says nothing about kids/COPPA (https://www.revenuecat.com/docs/platform-resources/apple-platform-resources/apple-app-privacy, undated). The Android data-safety equivalent returned 404. I found no first-party kids-category guidance; the only statements are RevenueCat staff replies on community forums (2021, 2023), which are anecdotal and not primary.
- Cost: free below $2.5K monthly tracked revenue, then 1% (https://www.revenuecat.com/pricing/, read 2026-12-08). Not a deciding factor; the data flow is.
- Revisit only if the game gains subscriptions, cross-platform account-free entitlement sync (not possible without accounts anyway), or a web shop.

## Native (StoreKit 2 + Play Billing) alternative

- Viable and the most minimal data flow, but requires writing and maintaining iOS Swift and Android Kotlin bridges, plus handling pending purchases, acknowledgement and restore yourself. Google requires acknowledging within three days or the purchase is refunded (https://developer.android.com/google/play/billing/integrate, undated) and `enablePendingPurchases()` at client init; Unity IAP already implements these (`ConfirmPurchase`). Not worth it unless the proxy test shows Unity IAP sends data that cannot be disabled; that is the fallback.

## What each store needs

Apple (App Store Connect)
- Paid Apps Agreement, banking and tax set up, before IAP can be tested/sold (store-accounts research covers account setup; not re-verified here).
- Create IAP products: type Non-Consumable for the full unlock and each skin; localised name/description, price, review screenshot, and submit with a build.
- A Restore button (3.1.1). Parental gate in front of purchase and restore (1.3). Kids Category age band chosen. Privacy policy URL and "Data Not Collected" nutrition label (only valid if proxy test passes). Link-outs gated.
- Alternative to paid-download unlock: a free app with a non-consumable "full game" IAP is allowed (3.1.1 "unlocking a full version"). The trial convention ("XX-day Trial" non-consumable at tier 0) is documented but optional.

Google Play (Play Console)
- Merchant account / payments profile; create managed one-time in-app products for the unlock and each skin; acknowledge purchases within 3 days.
- Target audience declared (children), Families Policy: no AD_ID permission and no advertising/device identifiers sent; check the merged manifest (Unity services can add them). Data safety form and privacy policy link required. IAP age ratings can be set on SKUs (Play Console / Publishing API) so approvals show in family purchase flows (https://support.google.com/googleplay/answer/7039872 region pages; secondary detail, verify in console).
- License key only needed for Unity local receipt validation (`GooglePlayTangle`) on Android.

## Decision summary

| Question | Answer |
|---|---|
| Stack | Unity IAP 5.x, native stores only, code-defined catalog |
| UGS / sign-in / Remote Catalog / D2C | Off |
| Products | Non-consumables: `full_unlock`, one per skin |
| Parental gate | Own implementation before purchase, restore, any link |
| Restore | Gated button calling `FetchPurchases()`; also on launch |
| Validation | Local only (StoreKit 2 automatic; Google tangle) |
| RevenueCat / backend | No |

## Open questions to verify before building

1. Spike: install `com.unity.purchasing` in the project, build a release iOS/Android player and proxy its traffic; confirm there are zero Unity-service requests with no `UnityServices.InitializeAsync()` and Diagnostics off. Confirm a code-defined catalog works in the chosen version (5.4/5.5 docs steer new projects toward the Remote Catalog).
2. Confirm whether installing IAP adds `com.unity.services.core` and its identifier/advertising permissions to the merged Android manifest (5.0.1 changelog mentions `com.unity.services.core` 1.14.0 as a dependency).
3. Apple Kids Category stance on Unity as a third party when no requests are sent (pre-submission query to App Review if in doubt).
4. Latest IAP 5.x changelog entries beyond 5.3.1 and the Play Billing version they ship (9.0.0 per upgrade guide).
5. RevenueCat Android data-safety page (404) and IP/identifier statements, only if the decision is reopened.
6. Re-check dates: Apple and Google pages are undated; re-read on submission day.
