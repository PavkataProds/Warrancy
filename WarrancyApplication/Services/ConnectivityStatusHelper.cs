using System.Net;

namespace WarrancyApplication.Services;

public static class ConnectivityStatusHelper
{
    public enum OutageKind
    {
        None,
        NoInternet,
        ServerUnreachable
    }

    public static OutageKind GetOutageKind(Exception? ex)
    {
        if (!IsInternetAvailable())
            return OutageKind.NoInternet;

        if (ex is null)
            return OutageKind.None;

        if (IsNetworkException(ex))
            return OutageKind.ServerUnreachable;

        return OutageKind.None;
    }

    public static bool IsInternetAvailable()
    {
        try
        {
            return Connectivity.Current.NetworkAccess == NetworkAccess.Internet;
        }
        catch
        {
            return true;
        }
    }

    public static bool IsNetworkException(Exception ex)
    {
        if (ex is HttpRequestException)
            return true;

        if (ex is WebException)
            return true;

        if (ex is TimeoutException)
            return true;

        if (ex is TaskCanceledException)
            return true;

        if (ex.InnerException is not null)
            return IsNetworkException(ex.InnerException);

        return false;
    }
}
