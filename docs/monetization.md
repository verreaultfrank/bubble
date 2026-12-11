# Bubbling Bubble: Monetization

Decided in the grilling session for issue #16. Builds on the kids-compliance research (#3) and the IAP stack research (#7). The Producer owns this doc; the store-side setup is the Release Engineer's, the screens are the UI/UX work, and `PurchaseService` is in `Bubbling.Platform` (`docs/architecture.md`).

## Principles

- No ads, no subscriptions, no consumables, no randomised items, no accounts.
- Every purchase is a parent's decision: the child can only ask; a parent passes the Parental gate and sees clear terms before the store sheet.
- No pressure: no timers, no "limited offer" text, no repeated pop-ups.

## Catalog

Five non-consumable products, defined in code (Unity IAP, research #7). Prices are set in USD; both stores fill in other regions automatically.

| Product | Price (USD) | What it gives |
|---|---|---|
| Full game unlock | $2.99 | Every Level from Wind Level 1 on, including future Environments added in free updates. |
| Paid skin x 4 | $0.99 each | One Skin each. |

- **No bundle.** Skins added in later updates are sold one by one at the same price.
- **No launch discount.** A sale can be run later from the store consoles without a code change.
- Nothing else is sold (no tips, soundtrack or paid level packs). Paid content after launch is a later decision.
- Product IDs are chosen by the Release Engineer with the store setup.

## Skins

- **Default skin:** free, in the free part.
- **Paid skins:** 4 at launch. Anyone can buy them, with or without the Full game unlock.
- **Earned skins:** 2, unlocked at **30 and 90 Stars** (out of 108). Never sold.
- Skins are cosmetic only and share the player rig (`docs/art-style.md`).
- **Wardrobe:** earned skins show "Collect X ★"; paid skins show a parent lock icon, so the two never look alike.

## Paywall moment

- The paywall sits before Wind Level 1 (`docs/level-framework.md`).
- **Once**, right after Earth Level 6 is cleared, a calm "More planets await!" card shows Wind, Water, Fire and Final, with an "Ask a grown-up" button and a way to close it.
- After that, the same card opens only when the child taps the locked Wind planet on the map.
- The offer never appears at launch, in the main menu or during play.

## Buying flow

1. The child taps "Ask a grown-up" (on the paywall card or a locked skin).
2. The **Parental gate** opens.
3. On success, a short **parent page**: what is included, the localized store price, "One-time purchase. No ads, no subscription.", and Buy / Not now. For the unlock: "Unlock 24 more Levels in 4 worlds."
4. Buy opens the store's own purchase sheet.

The gate is asked again for every purchase, even if the parent passed it a moment ago.

## Parental gate

- A multiplication written only in words, e.g. "What is fourteen times three?": one factor from 11 to 19, the other from 3 to 9, random each time.
- Answered on a number keypad; no multiple choice.
- A wrong answer closes the gate and returns to the previous screen; the next attempt gets a new question. No lockout timer.
- No age question (it would collect age), and the gate never hints at the answer.
- Plainer, adult-looking style (`docs/art-style.md`).

## Parents area

One Parental gate at its door. Inside:

- Restore purchases
- Privacy policy (link-out)
- Support contact (link-out)
- Rate us (link-out)
- Reset progress

Sound and music settings stay outside the gate, for the child.

## Store behavior

- **Purchase check on every launch:** a silent fetch of purchases grants owned products. Entitlement always comes from the store, never from the save (`docs/architecture.md`).
- **Restore:** the gated button in the Parents area. Required by Apple guideline 3.1.1.
- **Pending purchases** (Apple Ask to Buy, Google pending payments): show one line, "Waiting for a grown-up". No other UI; the launch check grants the product once the store approves it. Google purchases are acknowledged within 3 days.
- **Family Sharing:** off.
- **Refunds and revocations:** follow the store. At the next launch check the product is locked again. The save keeps cleared Levels and Stars, but play past Earth is blocked until the unlock is bought again. An equipped refunded skin switches back to the default skin. No message to the child.

## Mixamo and paid skins

The open item from `docs/art-style.md`, checked during #16 (sources read 2026-12-10):

- Adobe's Mixamo FAQ calls characters and animations royalty-free for commercial projects, video games included.
- A 2022 community licensing FAQ (author not confirmed as Adobe staff) allows "DLC or add-on content" and forbids distributing raw character or animation files.
- Adobe has not confirmed paid in-app cosmetics in writing; treating them as add-on content is an inference. Ship skins only packed inside game builds, never as raw files.
- Using Mixamo needs an Adobe ID (13+). Login and download outages were reported from June 2025: keep local copies of every downloaded rig and animation.

## Open risks

- Unity IAP 5.4+ may send device identifiers (research #7, ADR 0006): a proxy test on a release build must show zero Unity requests before launch, otherwise fall back to native StoreKit 2 and Play Billing bridges.
