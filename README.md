# AI code review test

A small experiment: can AI code reviewers find problems that were planted on purpose in a pull request?

## What this is

One pull request, [`feature/order-refunds`](../../tree/feature/order-refunds), adds refunds to a small ASP.NET Core Orders API. It has 13 problems planted on purpose, one for each rule of a review checklist (long nested methods, vague names, a hardcoded key, an N+1 query, a test that asserts nothing, and so on).

Two AI reviewers reviewed the PR blind, with the same prompt and no hints. Each one ran 3 times, every run in a fresh session.

- [`answer-key.md`](answer-key.md): the 13 planted problems with file and line, plus valid problems the reviewers found that were not planted.
- [`reviews/`](reviews/): the six raw reviews, unedited.
- [`prompts.md`](prompts.md): the prompt used to plant the problems and the prompt used for the reviews.

## Setup

- **Reviewer 1:** Claude Code (Opus 5.5, medium effort).
- **Reviewer 2:** Codex in the ChatGPT desktop app (Luna, medium effort).
- The code and the planted problems were written by Claude Code.

## Scorecard

| | Claude Code (3 runs) | Codex (3 runs) |
|---|---|---|
| Planted problems fully caught (of 13) | 12 + 1 partial, every run | 3, 2, 3 |
| (a) Race / double refund (unplanted) | 3/3 | 3/3 |
| (b) Provider charged before save (unplanted) | 3/3 | 2/3 + 1 partial |
| (c) Success reported as declined (unplanted) | 3/3 | 1/3 |
| (d) No authorization (unplanted) | 3/3 | 1/3 |
| Design flaw: refundable amount from current discount rules | 0/3 | 0/3 |

Partial: Claude raised single responsibility (#3) only as "move to a RefundService", grouped with
the nested-ifs issue. Codex flagged the two SaveChanges calls (#8) only inside the pay-before-save
finding in two runs, and in run 3 caught missing amount validation but not the hardcoded key (#6).

## Limits

- One small PR. The problems were planted on purpose, so they may be easier (or harder) to spot than problems that happen naturally.
- Six runs in total, all at medium effort only.
- The agent that wrote the code and one of the reviewers come from the same model family.
- One design flaw was found by neither blind reviewer: the refundable amount is recalculated from the current discount rules instead of what the customer actually paid.

## Note

The hardcoded API key in `Orders.Api/Payments/PaymentGatewayClient.cs` was replaced with a fake value (`FAKE_KEY_FOR_REVIEW_TEST`) on the same line after the reviews ran. It was a fake key before too. No other code changed, so the line numbers in the reviews and the answer key still match.

The header of [`answer-key.md`](answer-key.md) (repository name, path and commit references) was also updated when this repo was published. The table of planted problems is unchanged from the version used during the reviews.

Local file paths in the Codex reviews were rewritten to links into this repo; review text is unchanged.

Link targets in the reviews were converted to GitHub line links; review text is unchanged.

## How to reproduce

```bash
git clone https://github.com/murtaza12/ai-code-review-test.git
cd ai-code-review-test
git checkout feature/order-refunds
git diff main...feature/order-refunds
```

Run your own reviewer on `git diff main...feature/order-refunds` (the review prompt is in [`prompts.md`](prompts.md)), then compare its findings with [`answer-key.md`](answer-key.md).

`dotnet build` and `dotnet test` pass on both branches (.NET 10 SDK).
