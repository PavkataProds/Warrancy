using System.Diagnostics;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace WarrancyApplication.Services;

public class SupportTicketApiClient : BaseApiClient
{
    public SupportTicketApiClient() : base()
    {
    }

    public class SubmitTicketRequest
    {
        public string Message { get; set; } = string.Empty;
        public string? AppVersion { get; set; }
        public string? Platform { get; set; }
        public Stream? ScreenshotStream { get; set; }
        public string? ScreenshotFileName { get; set; }
    }

    public class SubmitTicketResponse
    {
        public Guid TicketId { get; set; }
    }

    public class CooldownResponse
    {
        public bool CanSubmit { get; set; }
        public int RemainingSeconds { get; set; }
    }

    /// <summary>
    /// Submit a support ticket with optional screenshot.
    /// </summary>
    public async Task<(Guid? ticketId, int remainingSeconds, string? error)> SubmitTicketAsync(SubmitTicketRequest request)
    {
        try
        {
            Debug.WriteLine("[Frontend] Submitting support ticket...");
            await EnsureAuthenticatedAsync();

            using var form = new MultipartFormDataContent();
            form.Add(new StringContent(request.Message), "message");

            if (!string.IsNullOrEmpty(request.AppVersion))
                form.Add(new StringContent(request.AppVersion), "appVersion");

            if (!string.IsNullOrEmpty(request.Platform))
                form.Add(new StringContent(request.Platform), "platform");

            if (request.ScreenshotStream != null)
            {
                var fileName = request.ScreenshotFileName ?? "screenshot.png";
                var streamContent = new StreamContent(request.ScreenshotStream);
                streamContent.Headers.ContentType = new System.Net.Http.Headers.MediaTypeHeaderValue(
                    fileName.EndsWith(".png", StringComparison.OrdinalIgnoreCase) ? "image/png" : "image/jpeg");
                form.Add(streamContent, "screenshot", fileName);
                Debug.WriteLine($"[Frontend] Attaching screenshot: {fileName} ({request.ScreenshotStream.Length} bytes)");
            }

            var response = await _client.PostAsync("api/supporttickets", form);
            var responseContent = await response.Content.ReadAsStringAsync();

            Debug.WriteLine($"[Frontend] Support ticket response: {response.StatusCode}");

            if (response.IsSuccessStatusCode)
            {
                var result = JsonSerializer.Deserialize<SubmitTicketResponse>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Ticket created: {result?.TicketId}");
                return (result?.TicketId, 0, null);
            }
            else if ((int)response.StatusCode == 429)
            {
                var cooldown = JsonSerializer.Deserialize<CooldownResponse>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Rate limited. Remaining: {cooldown?.RemainingSeconds}s");
                return (null, cooldown?.RemainingSeconds ?? 0, "rate_limited");
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                Debug.WriteLine("[Frontend] Unauthorized when submitting support ticket");
                await HandleUnauthorizedAsync();
                return (null, 0, "unauthorized");
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error submitting ticket: {response.StatusCode} - {responseContent}");
                return (null, 0, responseContent);
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in SubmitTicketAsync: {ex.Message}");
            return (null, 0, ex.Message);
        }
    }

    /// <summary>
    /// Check the cooldown status before showing the submit button state.
    /// </summary>
    public async Task<CooldownResponse?> GetCooldownAsync()
    {
        try
        {
            Debug.WriteLine("[Frontend] Checking support ticket cooldown...");
            await EnsureAuthenticatedAsync();

            var response = await _client.GetAsync("api/supporttickets/cooldown");
            var responseContent = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode)
            {
                var cooldown = JsonSerializer.Deserialize<CooldownResponse>(responseContent, _jsonOptions);
                Debug.WriteLine($"[Frontend] Cooldown status: CanSubmit={cooldown?.CanSubmit}, Remaining={cooldown?.RemainingSeconds}s");
                return cooldown;
            }
            else if (response.StatusCode == HttpStatusCode.Unauthorized)
            {
                await HandleUnauthorizedAsync();
                return null;
            }
            else
            {
                Debug.WriteLine($"[Frontend] Error checking cooldown: {response.StatusCode}");
                return null;
            }
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[Frontend] Exception in GetCooldownAsync: {ex.Message}");
            return null;
        }
    }
}
