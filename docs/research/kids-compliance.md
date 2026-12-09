# Kids-category compliance: Apple Kids Category, Google Play Families, COPPA

Research for issue #3 (child of map #1). Researched 2026-12-08.
Scope: 3D mobile kids game, Unity, no ads, one paid unlock plus paid skins (IAP), possibly Netcode for GameObjects multiplayer.
Sources are primary (Apple, Google, FTC, Federal Register). None of the Apple or Google pages carry a revision date; each was read on 2026-12-08 and should be re-checked before submission. Not legal advice.

## Bottom line

A no-ads game with a paid unlock and skins is the easy case for all three regimes, provided the app collects nothing and ships no third-party analytics/ads SDKs.

1. Put every purchase and every link-out behind a parental gate (Apple requires it in the Kids Category).
2. Ship zero third-party SDKs that touch the network, apart from the store billing libraries. Use store-provided analytics and crash data (App Store Connect, Play Console vitals).
3. Collect no personal information and no accounts. If so, COPPA parental-consent machinery is not triggered; a plain privacy policy is still required on both stores.
4. Avoid chat, user-generated content, friend lists and open matchmaking, or treat them as a separate compliance project.
5. Marketing and virality must be parent-facing; in-app share/review/social link-outs need a gate.

## Apple App Store

Source: App Review Guidelines, https://developer.apple.com/app-store/review/guidelines/ (no revision date on page; read 2026-12-08, first 100,000 of ~114,000 characters). Kids page: https://developer.apple.com/kids/.

- Opt-in category, age band chosen in App Store Connect: 5 and under, 6-8, 9-11 (kids page).
- 1.3: Kids apps "must not include links out of the app, purchasing opportunities, or other distractions to kids unless reserved for a designated area behind a parental gate." They may not send personally identifiable or device information to third parties.
- 1.3: Apps in the category "should not include third-party analytics or third-party advertising." Narrow exceptions: analytics that do not collect or transmit the IDFA or any identifiable information about children, their location, or their devices; contextual ads with human review of creatives. Kids page adds that no PII or device information should go to third parties even in adult-only sections unless the parent explicitly consents.
- 1.3: Once customers expect Kids Category behaviour, later updates must still comply even if you deselect the category.
- Parental gate (kids page): must require an adult-level task and prevent kids from buying IAP without permission and from following link-outs to websites, social networks or other apps. Ask to Buy is a separate system feature for IAP.
- 5.1.4: Apps in the category, or that can collect/share personal information (including chat ability, persistent identifiers) from a minor, must have a privacy policy and comply with children's privacy laws. A parental gate "is generally not the same as" parental consent under those laws. "For Kids"/"For Children" wording is reserved for the Kids Category (cannot be used outside it).
- 5.1.1: Privacy policy link required in App Store Connect and in-app, stating what is collected, retention/deletion, and how to revoke consent. Account creation requires in-app account deletion (avoid accounts and this is moot).
- 3.1.1: Unlocking features must use Apple IAP. A paid unlock plus skins is straightforward IAP (non-consumable).
- 1.2: User-generated content needs filtering, reporting, blocking, and published contact info. The text read has no explicit chat ban for Kids apps, but 1.3/5.1.4 data limits effectively rule out most online social features.
- Age rating (https://developer.apple.com/help/app-store-connect/reference/app-information/age-ratings-values-and-definitions): tiers are 4+, 9+, 13+, 16+, 18+ (values for iOS 26 and later). Questionnaire covers in-app controls (parental controls, age assurance), capabilities (unrestricted web access, UGC, social media, messaging/chat, shared location, advertising), and chance-based activities including loot boxes. Do not ship loot-box or random-paid skins; sell skins as fixed items. Kids band text on that page was not in the portion read.
- Privacy "nutrition label" must be filled out; with no collection it is "Data Not Collected".

## Google Play Families

Source: https://support.google.com/googleplay/android-developer/answer/9893335 (no revision date; read 2026-12-08). Data safety: https://support.google.com/googleplay/android-developer/answer/10787469. Ads SDK program: https://support.google.com/googleplay/android-developer/answer/9283445.

- Declare target age groups in Play Console "Target audience and content". Child-appealing imagery can lead Google to treat the app as child-directed regardless of declaration; misrepresentation risks removal.
- Keep Target audience, Data safety and IARC rating answers accurate.
- Apps solely for children: must not transmit AAID, SIM/Build serial, BSSID, MAC, SSID, IMEI, IMSI; must not request AD_ID permission on API 33+; no location permission or precise location; may only include APIs and SDKs approved for child-directed services. Check that Unity (and any package) does not add AD_ID to the merged manifest; remove it with a manifest merge rule.
- Mixed-audience (for example 6+ and adults): those identifiers must not be sent from children or unknown-age users; non-approved SDKs only behind a neutral age screen.
- Ads (not applicable to this game): only Families Self-Certified Ads SDKs (list includes AdMob, Unity Ads, etc. with minimum versions); no interest-based ads. The self-certification page covers ads SDKs only and says nothing on analytics or crash SDKs. For non-ad SDKs the policy sentence "approved for child-directed services" is the controlling text; the page I read did not define a list for them, so treat any analytics/crash SDK as a risk and verify each in the Play SDK Index.
- IAP: ad-format rule requires clear distinction between virtual coins and real money. Keep skins priced in real currency or clearly labelled.
- Social features: disclose in content rating; in-app online-safety reminder before freeform exchange; adult action (PIN, birthdate, ID) before children exchange personal information; adult controls over social features. Anonymous/random chat apps may not target children (extended Aug 26, 2026 per Google's policy deadlines page).
- Data safety form (required): must include data collected or shared by SDKs; privacy policy link required even if nothing is collected; asks about encryption in transit and deletion request path. Developer is solely responsible for accuracy.
- Optional "Committed to follow the Play Families Policy" badge in Data safety.
- Comply with COPPA, GDPR and other laws including for SDKs.

## COPPA (US)

Sources: FTC COPPA FAQ https://www.ftc.gov/business-guidance/resources/complying-coppa-frequently-asked-questions (no date; carries a banner that the Rule was amended April 22, 2025); FTC press release (Jan 16, 2025) https://www.ftc.gov/news-events/news/press-releases/2025/01/ftc-finalizes-changes-childrens-privacy-rule-limiting-companies-ability-monetize-kids-data; Federal Register 2025-05904 (API: published 2025-04-22, effective 2025-06-23).

- Applies to child-directed services collecting personal information from under-13s. "Personal information" includes persistent identifiers that recognise a user over time and across services (cookies, IP address, device identifiers), plus photos/audio of a child, and, after the 2025 amendment, biometric and government identifiers.
- A child-directed game is covered even with no sign-up if any SDK sends persistent identifiers. Persistent identifiers used solely for internal operations (with no other personal information collected) need no prior parental consent; the FAQ section defining this was cut off in the capture, so confirm in the Rule text before relying on it.
- Verifiable parental consent is needed before collecting personal information (methods include card transaction with notice, ID check, video call). Notice must name operators and explain collection, use, disclosure, and parent rights.
- 2025 amendments: separate opt-in consent for disclosure to third parties (including targeted ads); retention only as long as reasonably necessary; no indefinite retention; safe-harbor transparency. Effective 2025-06-23. Compliance deadline is one year after publication (FTC press release), that is about 2026-04-22 (derived date, I did not see it stated verbatim); it has already passed as of today, so new apps must meet the amended rule.
- FTC FAQ penalty figure shown ($53,088 per violation) is from an older inflation adjustment; treat as indicative only.
- Cheapest compliance path: collect nothing, hold no accounts, send no identifiers off device. Purchases run through Apple/Google, which hold the payment data, not the developer.

## Mapping to this game

| Feature | Apple Kids | Google Families | COPPA |
|---|---|---|---|
| Paid unlock (IAP) | OK via Apple IAP, behind parental gate | OK via Play Billing; clear real-money pricing | Store holds payment data |
| Skins (fixed items) | OK behind gate; avoid loot boxes | OK | OK |
| Third-party analytics | Avoid (1.3, 5.1.4) | Only approved SDKs; no AAID | Persistent IDs are personal info |
| Crash reporting | Treat as third-party analytics; use App Store Connect / Xcode data | Use Play Console vitals | Same |
| Ads | None (stated plan) | None | None |
| Accounts / chat / UGC | Avoid; triggers 1.2 and 5.1.4 | Needs adult action, safety reminders | Likely needs parental consent |
| Multiplayer (Netcode) | Allowed if no PII to third parties; relay/IP address exposure is the open risk | Same plus social-feature disclosures | IP address is a persistent identifier; local/same-room or no-relay modes are safest |
| Links (privacy policy, rating, other apps) | Behind gate | Fine | Notice link required |

## Marketing and virality implications

- No in-app share buttons, social links, "rate us" prompts, or cross-promo to other apps unless behind the parental gate (Apple 1.3). Review prompts via the system API are the simplest compromise but should still be gated or omitted.
- No behavioural retargeting or SDK-based attribution (install attribution SDKs transmit device identifiers). Use store-level metrics only.
- Virality has to be parent-to-parent: store listing, ASO, screenshots, press, a website, YouTube/creator demos aimed at parents, and a parent-only area behind the gate (for example "Tell a friend" opens a share sheet only after the gate).
- Do not use "For Kids"/"for children" in listing text unless in the Kids Category (Apple 5.1.4); Google may infer child-directed from art style regardless of declaration.
- Referral rewards for children (unlock skins for invites) invite COPPA data-collection and gate problems; avoid.

## Open questions to verify before submission

1. Which Unity packages (Unity Analytics, IAP package, Netcode/Relay/Lobby, Multiplayer Services) transmit identifiers; disable Unity Analytics/Gaming Services data collection and test with a network proxy.
2. Whether multiplayer via relay exposes IP addresses to a third party (Apple 1.3 "device information"); consider LAN/Bluetooth only, or confirm it with App Review in a pre-submission query.
3. Kids Category age-band-specific limits on the Apple age rating page (portion not read).
4. COPPA internal-operations exception wording in the amended Rule (capture was truncated), and the verbatim compliance date.
5. Apple and Google page revision dates (none published); recheck on submission day.
