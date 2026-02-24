using System.Diagnostics;

namespace WarrancyApplication.Services;

public interface IServerHealthService
{
    Task<bool> IsServerReachableAsync(CancellationToken cancellationToken = default);
}

public sealed class ServerHealthService : BaseApiClient, IServerHealthService
{
    public async Task<bool> IsServerReachableAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            Debug.WriteLine("========================================");
            Debug.WriteLine("[ServerHealth] Starting health check");
            Debug.WriteLine($"[ServerHealth] Base URL: {_client.BaseAddress}");
            Debug.WriteLine($"[ServerHealth] Full URL: {_client.BaseAddress}api/health");
            
            // IMPORTANT: Run health check on background thread to avoid Android NetworkOnMainThreadException
            return await Task.Run(async () =>
            {
                try
                {
                    // A health probe is meant to answer "is the server process reachable", not "did my route/auth succeed".
                    // Treat ANY HTTP response as reachable. Only network/transport failures mean "down".
                    using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    timeoutCts.CancelAfter(TimeSpan.FromSeconds(3));

                    using var request = new HttpRequestMessage(HttpMethod.Get, "api/health");
                    Debug.WriteLine($"[ServerHealth] Sending request...");
                    
                    var stopwatch = System.Diagnostics.Stopwatch.StartNew();
                    using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeoutCts.Token);
                    stopwatch.Stop();

                    Debug.WriteLine($"[ServerHealth] ? SUCCESS - HTTP {(int)response.StatusCode} {response.StatusCode}");
                    Debug.WriteLine($"[ServerHealth] Response time: {stopwatch.ElapsedMilliseconds}ms");
                    Debug.WriteLine($"[ServerHealth] Server is REACHABLE");
                    Debug.WriteLine("========================================");
                    return true;
                }
                catch (TaskCanceledException ex)
                {
                    Debug.WriteLine("========================================");
                    Debug.WriteLine($"[ServerHealth] ? TIMEOUT after 3 seconds");
                    Debug.WriteLine($"[ServerHealth] Exception: {ex.GetType().Name}");
                    Debug.WriteLine($"[ServerHealth] Message: {ex.Message}");
                    Debug.WriteLine($"[ServerHealth] Server is UNREACHABLE (timeout)");
                    Debug.WriteLine("========================================");
                    return false;
                }
                catch (HttpRequestException ex)
                {
                    Debug.WriteLine("========================================");
                    Debug.WriteLine($"[ServerHealth] ? HTTP ERROR");
                    Debug.WriteLine($"[ServerHealth] Exception: {ex.GetType().Name}");
                    Debug.WriteLine($"[ServerHealth] Message: {ex.Message}");
                    Debug.WriteLine($"[ServerHealth] Inner: {ex.InnerException?.Message}");
                    Debug.WriteLine($"[ServerHealth] Server is UNREACHABLE (connection failed)");
                    Debug.WriteLine("========================================");
                    return false;
                }
            }, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException ex)
        {
            // Outer cancellation token was cancelled (e.g., user navigated away)
            Debug.WriteLine("========================================");
            Debug.WriteLine($"[ServerHealth] ? OPERATION CANCELLED");
            Debug.WriteLine($"[ServerHealth] Exception: {ex.GetType().Name}");
            Debug.WriteLine($"[ServerHealth] Message: {ex.Message}");
            Debug.WriteLine($"[ServerHealth] Server health check was cancelled");
            Debug.WriteLine("========================================");
            return false;
        }
        catch (Exception ex)
        {
            Debug.WriteLine("========================================");
            Debug.WriteLine($"[ServerHealth] ? UNEXPECTED ERROR");
            Debug.WriteLine($"[ServerHealth] Exception: {ex.GetType().Name}");
            Debug.WriteLine($"[ServerHealth] Message: {ex.Message}");
            Debug.WriteLine($"[ServerHealth] Stack: {ex.StackTrace}");
            Debug.WriteLine($"[ServerHealth] Server is UNREACHABLE (unexpected error)");
            Debug.WriteLine("========================================");
            return false;
        }
    }
}
