# Store account setup path and lead times

Research for issue #4 (child of map #1). Researched 2026-12-08 from Apple Developer and Google Play Console help pages. None of the pages show a "last updated" date (Google pages show only a (c)2026 footer), so re-check before paying.

## Answer in brief

| | Apple Developer Program (individual) | Google Play Console (personal) |
|---|---|---|
| Cost | 99 USD per membership year, auto-renewing subscription | 25 USD one-time |
| Mac needed to enroll? | No. Enroll fully in the Apple Developer app on an iPhone | No |
| Phone needed | iPhone/iPad with Face ID/Touch ID/passcode, same device all through enrollment | A physical, non-rooted Android phone running Android 10+ (an iPhone does not qualify) |
| Published lead time | None stated for individuals; Apple says to contact support if no confirmation within 24 hours of purchase | None stated for identity review; "a few days" per Google search-result summary of its help |
| Testing gate | None | New personal accounts: closed test with at least 12 opted-in testers for 14 consecutive days, then apply for production (review usually 7 days or less) |

Critical path: Google. Minimum about 14 days of closed testing plus about 7 days review, after identity and Android-device verification. An iPhone-only owner cannot complete Google's device verification without borrowing a physical Android 10+ device.

## Apple Developer Program

Sources: https://developer.apple.com/programs/enroll/ , https://developer.apple.com/support/enrollment/ , https://developer.apple.com/support/app-account/

- Prerequisites: Apple Account with two-factor authentication; legal age of majority in your region; legal first/last name (no alias, nickname or company name; the name becomes the App Store seller name); verifiable email, phone and address (no P.O. boxes).
- iPhone enrollment path (no Mac): latest Apple Developer app, signed in to iCloud on an iPhone/iPad with Face ID, Touch ID or passcode, using the same device throughout. Steps: Account tab, sign in, accept Apple Developer Agreement, Enroll Now, Continue, enter legal name/phone, photograph government photo ID (passport accepted in most regions), choose Individual, accept the Program License Agreement, tap Subscribe.
- Payment: 99 USD per year, local currency shown at checkout. Annual auto-renewable subscription; Apple Account balance not accepted (except India). Pay with your own credit card, otherwise enrollment is delayed and a copy of government photo ID is requested.
- Lead time: not published for individuals. Only stated timing: contact Apple if no membership confirmation within 24 hours of purchase. Wrong legal name or a non-owned card are the documented delay causes.
- Individual vs organization: organizations need a legal entity (no DBAs, trade names or branches), a D-U-N-S number, a public functioning website, a domain-matching work email, and an authority check (Apple may ask for notarized documents). Sole proprietors must enroll as individual. Individual enrollees who later need an organization account must contact Apple Developer Support. Individuals show their personal legal name as seller.
- Tax and banking (App Store Connect, needed only to sell paid apps or IAP): the Account Holder signs the Paid Apps Agreement in the Business section, then submits tax forms (all developers complete a US tax form; W-9 for US, other forms by country), then banking info for an account belonging to the enrolled individual. Tax forms must be in before banking is processed. Source: https://developer.apple.com/help/app-store-connect/manage-tax-information/provide-tax-information/ and https://developer.apple.com/help/app-store-connect/manage-banking-information/enter-banking-information/ (via search result summaries; page text not fully read). Free apps do not need this.
- Caveat: building iOS apps from Unity still needs Xcode on macOS (or a cloud Mac build service) even though enrollment does not. This is outside this question and not verified here.

## Google Play Console

Sources: https://support.google.com/googleplay/android-developer/answer/6112435 , .../answer/13628312 , .../answer/10841920 , .../answer/14316361 , .../answer/14151465 , .../answer/13634885

- Signup: active Google Account, age 18+, accept the Developer Distribution Agreement, pay 25 USD one-time (Mastercard, Visa, Amex, Discover US only, Visa Electron non-US only; prepaid cards not accepted). Fee is not refunded if verification information is invalid.
- Personal vs organization: same core functionality, both can monetize via a payments profile. Organization is mandatory for financial products/services, health apps, VpnService apps and government apps. Organization needs a D-U-N-S number matching its Dun & Bradstreet profile, an official organization document and website verification. Personal accounts carry the testing gate and Android device verification; the testing-gate article does not mention organization accounts. A D-U-N-S number is free from Dun & Bradstreet and reportedly can take 30+ days (search summary, not read directly).
- Identity verification: link a Google payments profile at signup; submit an official government ID (personal); documents must exactly match the payments profile. Google does not state a processing time on the page; expect days. Verification can start up to 60 days before your individual deadline.
- Android device verification (personal accounts): required before any app can be made available. Needs a non-rooted physical Android phone/tablet on Android 10+; sign in to the Play Console mobile app as owner, scan the QR code from web Console, tap Verify. Under a minute. One device can verify several accounts. Phone number on the device is not collected.
- Closed testing gate (personal accounts created after 2023-11-13): at least 12 testers opted in to a closed test when applying for production access, continuously opted in for the preceding 14 days (opt-out then opt-in resets the count). Then Dashboard, Apply for production, answer three questionnaires (closed test, app, production readiness). Review usually 7 days or less, can be longer; insufficient testers or engagement may mean continuing the test. Google suggests recruiting from personal/professional networks and communities.
- Tax and payments (only for paid apps, IAP, subscriptions): create a payments profile (country and merchant ID cannot be changed later), add a bank account, enter tax info: W-9 for US merchants, W-8BEN for foreign merchants, matching IRS records; set sales tax; verify payment method (up to 5 days per search summary). Sources: https://support.google.com/googleplay/android-developer/answer/7161426 and .../answer/7163598 (via search summaries). Free apps need none of this beyond the signup payments profile.

## Decision-relevant points

1. Apple is quick and iPhone-only; Google is slow (about 3 weeks minimum after verification) and needs a borrowed physical Android 10+ device for the one-minute device check.
2. Start Google first so the 14-day test clock runs while the app is built; recruit 12+ testers early.
3. Choose personal accounts unless the app falls into an organization-only category or the seller name must not be a personal legal name; switching Apple individual to organization later requires Apple support, and Google D-U-N-S can take 30+ days.
4. Skip tax and banking setup until monetization is needed.

## Gaps

- No official lead time for Apple individual approval or Google identity review.
- Apple's "Enrolling in the app" help page was not fetched directly; the iPhone steps come from developer.apple.com/support/app-account/.
- Payments/tax Google and Apple pages were read via search summaries only.
