using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace Orders.Api.Payments;

public sealed class PaymentGatewayClient(HttpClient http) : IPaymentGateway
{
    private const string ApiKey = "FAKE_KEY_FOR_REVIEW_TEST";

    public async Task<PaymentRefundResult> RefundAsync(string paymentReference, decimal amount, CancellationToken ct = default)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "v1/refunds")
        {
            Content = JsonContent.Create(new { payment = paymentReference, amount }),
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", ApiKey);

        using var response = await http.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            return new PaymentRefundResult(false, null);
        }

        var body = await response.Content.ReadFromJsonAsync<RefundBody>(ct);
        return new PaymentRefundResult(true, body?.Id);
    }

    private sealed record RefundBody(string Id);
}
