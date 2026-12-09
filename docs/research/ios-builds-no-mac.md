# Research: iOS builds without a Mac

Ticket: verreaultfrank/bubble#5 (child of #1). Researched 2026-12-08.
Context: Unity 6.3 LTS, Windows dev machine, no Mac, public GitHub repo.

## Question

What are the viable ways to produce signed iOS builds of a Unity 6.3 game and ship to TestFlight and the App Store without a Mac? Compare cost, setup effort, and signing/provisioning handling.

## Answer in brief

**Recommended: GitHub Actions + GameCI.** Unity builds the Xcode project on a free Linux runner, and a macOS runner signs and uploads it with fastlane. For a public repo, standard runners (macOS included) are free and unlimited. Signing is automated with fastlane `match` and an App Store Connect API key, so no Mac keychain is needed. The only unavoidable cost is the Apple Developer Program fee ($99/yr).

**Fallback: Unity Build Automation.** It has a free monthly Mac allowance, but its documented signing flow assumes a Mac (Keychain Access), and its docs don't confirm TestFlight upload. **Xcode Cloud** is unproven for no-Mac use, because Apple's pages say workflows are configured "in Xcode".

## Constraint that applies to every option

- Xcode only runs on macOS, and App Store uploads must come from an Xcode-built archive. Apple requires apps uploaded to App Store Connect to be built with Xcode 26 or later (iOS 26 SDK), effective April 28, 2026. [Apple: upcoming requirements](https://developer.apple.com/news/upcoming-requirements/) (Apple's page; one forum thread cites April 1, so recheck before release).
- A paid Apple Developer Program membership is required: $99/yr, region-dependent. Enrollment does not need a Mac. It can be done on web, or in the Apple Developer app on an iPhone or iPad. If using the app, the same device must be used for the whole flow. [Apple: enrollment help](https://developer.apple.com/support/enrollment/)

## Option 1: GitHub Actions + GameCI (recommended)

How it works, per [GameCI iOS deployment docs](https://game.ci/docs/github/deployment/ios):

1. A build job on `ubuntu-latest` runs `game-ci/unity-builder@v4` with `targetPlatform: iOS`. This generates an **Xcode project** (not an IPA) and uploads it as an artifact. [GameCI builder docs](https://game.ci/docs/github/builder) show iOS as a valid `targetPlatform` and mention building an iOS Xcode project on Linux.
2. A release job on `macos-latest` downloads the artifact, selects Xcode, and runs fastlane (`build`, `beta` to TestFlight, `release` to App Store).

**Cost**
- Standard GitHub-hosted runners are free and unlimited on public repos, macOS included. [GitHub: runners reference](https://docs.github.com/en/actions/reference/runners/github-hosted-runners). Labels: `macos-latest`/`macos-15`/`macos-26` (arm64, 3 vCPU, 7 GB), plus Intel variants.
- For reference, if the repo goes private: macOS 3/4-core is $0.062/min, Linux 2-core $0.006/min. [GitHub: Actions billing](https://docs.github.com/en/billing/managing-billing-for-your-products/managing-billing-for-github-actions/about-billing-for-github-actions) (checked 2026-12-08; the page mentioned no 2026 changes). Larger runners are billed even on public repos.
- Unity license: Personal needs a one-time manual activation file stored in the `UNITY_LICENSE` secret, plus `UNITY_EMAIL` and `UNITY_PASSWORD`. Pro uses `UNITY_SERIAL`. [GameCI builder docs](https://game.ci/docs/github/builder)

**Signing/provisioning**
- fastlane `match` (type `appstore`) creates and stores the distribution cert and profile, encrypted, in a private GitHub repo. Authentication uses an App Store Connect API key (`APPSTORE_KEY_ID`, `APPSTORE_ISSUER_ID`, `APPSTORE_P8`), so there is no interactive 2FA. Cert generation itself runs in a manual GitHub workflow on a macOS runner, so no Mac is needed. [GameCI iOS deployment docs](https://game.ci/docs/github/deployment/ios)
- Certificates expire after 1 to 2 years, and you rerun the cert workflow to renew them (same page).
- Secrets needed: App Store Connect key trio, `GH_PAT`, `MATCH_REPOSITORY`, `MATCH_PASSWORD`, `MATCH_DEPLOY_KEY`, team ID, bundle ID (same page).

**Setup effort:** Medium. Roughly a day: Gemfile and Fastfile, API key, private certs repo, Unity license secret, bundle ID and App Store Connect app record. It is a documented, copy-paste path.

**Caveats**
- A public repo means workflow logs and the workflow files are public. Keep every secret in GitHub Secrets and keep the match repo private.
- Apple rate-limits frequent uploads, so GameCI recommends manual (`workflow_dispatch`) release triggers.
- The GameCI iOS page references Xcode 16.4, which is below Apple's April 2026 Xcode 26 requirement. Pin Xcode 26+ in the workflow. I did not verify which Xcode versions are installed on the current runner images; check the [runner-images](https://github.com/actions/runner-images) READMEs.
- I did not verify whether GameCI publishes Linux editor images with the iOS module for Unity 6.3. Check [game-ci/docker](https://github.com/game-ci/docker) before committing to this path.
- macOS runners can queue slowly under high demand (GitHub runners reference).

## Option 2: Unity Build Automation (UBA)

- **Cost:** Billed under Unity DevOps. As of March 1, 2026, every org gets 100 free Mac (Standard) minutes per month, 200 Windows and 100 Linux minutes, and 2 free concurrent builds. Overage: Mac Standard $0.07/min, Premium $0.12/min, Ultra $0.20/min. Storage overage is $0.10/GB. [Unity support: DevOps charges](https://support.unity.com/hc/en-us/articles/34748492914964-Understanding-Unity-DevOps-charges), [Unity: pricing and usage](https://docs.unity.com/en-us/build-automation/pricing-and-usage). Per-plan details were not on the pages I could read, so check "Manage organization > Usage allowance" in the Unity dashboard.
- **Signing:** You upload a provisioning profile (`.mobileprovision`), a `.p12` and its password to the build target. [Unity: sign an iOS application](https://docs.unity.com/en-us/build-automation/sign-build-artifacts/sign-an-ios-application). The documented steps to create the CSR and export the `.p12` use Keychain Access (macOS only). The page gives steps for a development profile only and says nothing about TestFlight upload. A no-Mac workaround would be generating the CSR and `.p12` with `openssl` and creating the cert in the Apple developer portal. I have not verified this against Unity's docs.
- **Effort:** Low for builds, but signing and TestFlight upload are unconfirmed, so the full release path is uncertain.
- **Verdict:** Reasonable as a fallback, or for test builds. The 100 free minutes may cover a handful of iOS builds per month. It adds a second vendor with no advantage over GameCI for a public repo.

## Option 3: Xcode Cloud

- **Cost:** 25 compute hours/month are included with the Apple Developer Program. Paid tiers: 100 h $49.99, 250 h $99.99, 1,000 h $399.99, 10,000 h $3,999.99 per month. [Apple: Xcode Cloud](https://developer.apple.com/xcode-cloud/)
- **Signing:** Handled by Apple (cloud-managed signing) and the best signing story in principle. This is from my background knowledge, not verified in a fetched primary source.
- **Blockers:** Apple's get-started page requires Xcode 15+ and says you "configure your first workflow in Xcode". It does not say a Mac is required, but Xcode implies one. I could not verify whether App Store Connect's web UI can create workflows. Xcode Cloud also has no Unity-specific support: it builds an Xcode project, so the generated Unity Xcode project would have to be committed to the repo, or a `ci_post_clone.sh` would have to produce it, which is unproven. Apple's docs on custom scripts: [writing custom build scripts](https://developer.apple.com/documentation/xcode/writing-custom-build-scripts).
- **Verdict:** Not recommended without a Mac, because the first workflow setup is unverified without one. A friend's or rented Mac for a one-time setup could change that.

## Other options (not researched in depth)

- Rented cloud Macs (e.g. MacStadium, AWS EC2 Mac) and other CI vendors with macOS runners (e.g. Codemagic) were not investigated against primary sources. They are paid and add little over free public-repo macOS runners, except as a way to get an interactive Mac for debugging.

## Comparison

| | GitHub Actions + GameCI | Unity Build Automation | Xcode Cloud |
|---|---|---|---|
| Recurring cost (public repo) | $0 (plus Apple $99/yr) | $0 for ~100 Mac min/mo, then $0.07/min | $0 for 25 h/mo |
| Works with no Mac | Yes, documented | Builds yes; signing steps assume a Mac | Unverified, likely needs Xcode |
| Signing automation | fastlane match + ASC API key | Manual .p12 + profile upload | Apple-managed |
| TestFlight upload | Yes (fastlane `beta` lane) | Not confirmed | Yes |
| Setup effort | Medium | Low to medium | High, uncertain |
| Unity-native | Yes | Yes | No |

## Open items to confirm during implementation

1. A Linux Unity 6.3 editor image with the iOS module exists in GameCI.
2. The macOS runner image has Xcode 26+ (Apple's upload requirement).
3. Personal license activation in CI works for Unity 6.3 (one-time manual activation file).
4. Apple's minimum-SDK requirement is unchanged at release time.
