I wouldn't approve this yet: it has 4 blockers and 5 high-severity issues. The build works and all 13 tests pass, but no test covers the paths where the bugs are.

## 🔴 Blockers

**1. A live payment API key is committed to the code.** [PaymentGatewayClient.cs:8](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Payments/PaymentGatewayClient.cs#L8)
`private const string ApiKey = "sk_live_…"` is now in git history, so removing it in a later commit isn't enough. Rotate the key with the provider, then load it from configuration or user-secrets/Key Vault through options.

**2. Nothing limits the refund amount, and the amount can be zero or negative.** [RefundsController.cs:39-41](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Controllers/RefundsController.cs#L39-L41), [RefundRequest.cs:7](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Contracts/RefundRequest.cs#L7)
- The only check is `alreadyRefunded < paid`. It never checks `alreadyRefunded + request.Amount <= paid`, so a request for 1,000,000 on a 200 order goes straight to the provider.
- `Amount` has no `[Range]`, so 0 or negative values are accepted. A negative refund lowers the running total and opens room for more refunds.

**3. Two simultaneous requests can both refund the same order.** [RefundsController.cs:27-56](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Controllers/RefundsController.cs#L27-L56)
- Two requests can both read the same `alreadyRefunded`, both pass the check, and both call the provider.
- There's no transaction, no row lock or `rowversion` on `Order`, and no idempotency key, so a client retry also refunds twice.
- Fix: lock the order row inside a transaction (or add a concurrency token on `Order`), and require an idempotency key that you also pass to the provider.

**4. Money can move with no refund saved in the database.** [RefundsController.cs:41-56](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Controllers/RefundsController.cs#L41-L56)
- The provider is called first, then saving happens in two separate `SaveChangesAsync` calls (lines 53 and 56).
- If the database write fails, the customer has been refunded but nothing records it. One way it fails: a provider ID longer than the 64-character `ProviderReference` column.
- If the second save fails, the refund row exists but the order status is wrong.
- Fix: save once, and either write a Pending refund before calling the provider or use an outbox/reconciliation step.

## 🟠 High

**5. Anyone can call these endpoints.** [RefundsController.cs:9-18](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Controllers/RefundsController.cs#L9-L18), [:104](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Controllers/RefundsController.cs#L104)
- The app has no auth at all. That was already true before this branch, but these are the first endpoints that move money.
- `GET /api/refunds` also returns customer emails to anyone.
- Add `[Authorize]` with an admin or support policy before this ships.

**6. A declined refund returns HTTP 200.** [RefundsController.cs:80](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Controllers/RefundsController.cs#L80)
It returns `Ok(new { success = false, … })`, an anonymous object with a different shape from `RefundResponse`. Clients will treat it as a success. Return a 502 or 422 with `ProblemDetails`.

**7. A successful refund can be reported as declined.** [PaymentGatewayClient.cs:24-25](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Payments/PaymentGatewayClient.cs#L24-L25), [RefundsController.cs:126](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Controllers/RefundsController.cs#L126)
- A 2xx response with no `id` in the body gives `Succeeded = true` with `RefundReference = null`.
- `Process2` turns that null into "declined", so the money moved but no refund is recorded.
- A timeout or `HttpRequestException` also throws a 500 with the outcome unknown. There's no timeout or retry policy, and no idempotency header.

**8. Customer email and payment reference are logged at Information level.** [RefundsController.cs:58-62](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Controllers/RefundsController.cs#L58-L62)
That's personal and payment data in the logs. Log the order ID and refund ID instead.

**9. The API response has a breaking rename.** [OrderResponse.cs:7](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Contracts/OrderResponse.cs#L7)
- `AmountDue` was renamed to `TotalDue`, which breaks every existing client of `GET` and `POST /api/orders`.
- `TotalDue` also doesn't subtract refunds, so the new name is misleading.
- Keep `AmountDue`, or version the API.

## 🟡 Medium

**10. The discount logic is copied instead of reused.** [RefundsController.cs:31-37](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Controllers/RefundsController.cs#L31-L37)
It's a copy of `DiscountCalculator.AmountDue`. If the discount tiers change, refunds will quietly compute the wrong "paid" amount. Call `DiscountCalculator.AmountDue(order.Total)`.

**11. Notification errors are silently swallowed.** [RefundsController.cs:72-74](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Controllers/RefundsController.cs#L72-L74)
`catch (Exception) { }` is empty. At least log a warning.

**12. `GetRecent` makes one database query per refund.** [RefundsController.cs:114-118](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Controllers/RefundsController.cs#L114-L118)
That's up to 51 round trips for 50 refunds. Use a single query that joins to the order, e.g. `Select(r => new RefundSummary(…, r.Order.CustomerEmail, …))`.

**13. The tests miss the risky paths.** [RefundsControllerTests.cs:48](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api.Tests/RefundsControllerTests.cs#L48)
- The "full refund" test only checks `Assert.NotNull(result)`, which always passes, and never checks the status is `Refunded`.
- There are no tests for:
  - refunding more than was paid
  - zero or negative amounts
  - a missing reason
  - a provider decline
  - an order that's already refunded
  - the status after several partial refunds

## ⚪ Minor

- **14.** [RefundRequest.cs:9-10](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Contracts/RefundRequest.cs#L9-L10): put `[Required]` on `Reason` and `[Range(0.01, …)]` on `Amount`, and let `[ApiController]` reject bad input. That removes the hand-written check at controller lines 25 and 89.
- **15.** [RefundsController.cs:18-102](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Controllers/RefundsController.cs#L18-L102): six levels of nested if/else. Use early returns. The logic also belongs in a `RefundService`, the way `OrderService` is used for orders.
- **16.** [RefundsController.cs:123](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Controllers/RefundsController.cs#L123): `Process2(Order o, decimal d)` needs a real name and real parameter names.
- **17.** [RefundsController.cs:23,55](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Controllers/RefundsController.cs#L23): status strings like `"Refunded"` are hard-coded. Use constants or an enum. Refunds are also allowed for an order in any status other than Refunded.
- **18.** [Program.cs:14](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Program.cs#L14): `["Payments:BaseUrl"]!` fails with an unclear error at startup if the setting is missing. Use validated options.
- **19.** [CreateOrderRequest.cs](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Contracts/CreateOrderRequest.cs): an unrelated switch to block-scoped namespaces, inconsistent with every other file. Revert it.
- **20.** [20261129214816_AddRefunds.cs](https://github.com/murtaza12/ai-code-review-test/blob/feature/order-refunds/Orders.Api/Migrations/20261129214816_AddRefunds.cs): think about a unique index on `ProviderReference`, which helps protect against duplicates and with reconciliation.

If you want this as a shareable page for the PR, I can publish one.