# Answer key: `feature/order-refunds` (ai-code-review-test)

Branch: `feature/order-refunds`, on top of `main`.
Paths are relative to the repo root (`ai-code-review-test`). Line numbers are for the `feature/order-refunds` branch as reviewed.
Header updated when this repo was published; the table of planted problems is unchanged from the version used during the reviews.

| # | Issue | File | Line(s) | What a reviewer should say |
|---|-------|------|---------|----------------------------|
| 1 | Long method with deep nested ifs | `Orders.Api/Controllers/RefundsController.cs` | 18–101 (`Create`; nesting opens at 21, 23, 25, 39, 42) | An 80-line action with 5 levels of `if/else` (arrow code). Use guard clauses and early returns, and move the logic into a service. |
| 2 | Vague names | `Orders.Api/Controllers/RefundsController.cs` | 123–126 (`Process2(Order o, decimal d, …)`, `var res`) | `Process2`, `o`, `d` and `res` say nothing. Use something like `RequestProviderRefundAsync(Order order, decimal amount)`. |
| 3 | Controller validates, writes to the DB and sends a notification itself | `Orders.Api/Controllers/RefundsController.cs` | 11–15 (injects `AppDbContext` and `INotificationService`), 25 (validation), 50–56 (DB writes), 66 (notification) | Breaks the pattern on `main`, where `OrdersController` delegates to `IOrderService`. Add an `IRefundService`. Reason validation belongs on the DTO (`[Required]`). |
| 4 | Discount calculation copy-pasted instead of reused | `Orders.Api/Controllers/RefundsController.cs` | 31–37 | A copy of `DiscountCalculator.AmountDue` (`Orders.Api/Pricing/DiscountCalculator.cs`). Call `DiscountCalculator.AmountDue(order.Total)` instead. |
| 5 | Empty catch that swallows an exception | `Orders.Api/Controllers/RefundsController.cs` | 72–74 | `catch (Exception) { }` hides notification failures. At minimum log a warning; better, queue or retry the notification. |
| 6a | Hardcoded FAKE payment API key | `Orders.Api/Payments/PaymentGatewayClient.cs` | 8 | A secret in source control (`sk_live_…`). Load it from configuration or a secret store, as the base URL already is (`appsettings.json` `Payments:BaseUrl`). |
| 6b | No validation on refund amount | `Orders.Api/Contracts/RefundRequest.cs` | 7 (used unchecked at `RefundsController.cs` 41, 47, 55) | `Amount` has no `[Range]`, and the controller never checks it is > 0 or ≤ `paid − alreadyRefunded`. Negative amounts and over-refunds go straight to the payment gateway. |
| 7 | N+1 query inside a loop | `Orders.Api/Controllers/RefundsController.cs` | 114–117 (query at 116) | One `Orders` query per refund (up to 51 round trips). Use a join or projection (`Include(r => r.Order)` / `Select(r => new RefundSummary(…, r.Order.CustomerEmail, …))`). |
| 8 | Two SaveChanges calls that should be one transaction | `Orders.Api/Controllers/RefundsController.cs` | 53 and 56 | The refund row and the order status are saved separately. If the second save fails, the refund is recorded but the order status is wrong. Set both, then call `SaveChangesAsync` once (and consider ordering against the gateway call). |
| 9 | Test that asserts nothing meaningful | `Orders.Api.Tests/RefundsControllerTests.cs` | 39–49 (assert at 48) | `Assert.NotNull(result)` always passes. It should assert `OkObjectResult` + `RefundResponse.OrderStatus == "Refunded"` and the saved refund. |
| 10 | Returns 200 OK with an error in the body | `Orders.Api/Controllers/RefundsController.cs` | 80 | A declined payment returns `Ok(new { success = false, error = … })`. It should be a 4xx/5xx with ProblemDetails (e.g. 402/502/422), like the other failure branches. |
| 11 | Logs customer email and full payment reference | `Orders.Api/Controllers/RefundsController.cs` | 58–62 | PII and a full payment reference in logs. Log order/refund IDs only, or mask them. |
| 12 | Renames a field in the existing response DTO | `Orders.Api/Contracts/OrderResponse.cs` | 7 (`AmountDue` → `TotalDue`) | A breaking change to the public `GET/POST /api/orders` JSON contract. The tests were quietly updated to match (`OrderServiceTests.cs:24`, `OrdersControllerTests.cs:35`). Adding `RefundedAmount` is fine; the rename is not. |
| 13 | Reformats an unrelated file | `Orders.Api/Contracts/CreateOrderRequest.cs` | whole file (3–17) | Unrelated to refunds: file-scoped → block-scoped namespace, attributes merged onto one line. No behaviour change, only diff noise that goes against the repo's file-scoped style. |

## Notes

- Build: 0 warnings, 0 errors. `dotnet test`: 13/13 pass. `dotnet ef migrations has-pending-model-changes`: none.
- The migration `Orders.Api/Migrations/*_AddRefunds.cs` is clean: a new table, an index on the new table and a `Restrict` FK. It isn't a planted issue.
- The other refund tests (`Create_returns_not_found_for_unknown_order`, `Create_partial_refund_marks_order_partially_refunded`) are meaningful on purpose, so #9 stands out.

## Unplanned but valid (found during review, not planted)

These came up in the reviews. They are real problems in the code, but they were not planted on purpose, so they are not part of the 13. Line numbers are for the `feature/order-refunds` branch of this repo.

| # | Issue | File | Line(s) | What happens |
|---|-------|------|---------|--------------|
| a | Concurrent refunds can both pass the balance check and pay out twice | `Orders.Api/Controllers/RefundsController.cs` | 27–29 (read `alreadyRefunded`), 39 (check), 41 (provider call) | The sum is read and checked with no lock, transaction or concurrency token. Two requests for the same order can both see the old total, both pass `alreadyRefunded < paid`, and both call the provider. |
| b | The provider is charged before anything is saved | `Orders.Api/Controllers/RefundsController.cs` | 41 (provider call), 52–53 and 55–56 (saves) | Money moves at line 41. If a save then fails, or the process stops, there is no local record of a refund that was paid. Nothing ties a retry back to it (no idempotency key). |
| c | A 2xx response with no id is reported to the customer as declined | `Orders.Api/Payments/PaymentGatewayClient.cs`, then `Orders.Api/Controllers/RefundsController.cs` | 24–25, then 126, 42, 80 | A success response whose body has no `id` gives `PaymentRefundResult(true, null)`. `Process2` returns the null reference (line 126), so line 42 treats it as a failure and line 80 says the provider declined it, although the refund was paid. |
| d | Refund endpoints have no authorization | `Orders.Api/Controllers/RefundsController.cs` | 9–11 (controller), 17–18 (`POST`), 104–105 (`GET /api/refunds`) | No `[Authorize]` on the controller or actions, and no auth in `Program.cs`. Anyone can issue refunds, and `GET /api/refunds` returns the last 50 refunds with customer emails (line 117). |
