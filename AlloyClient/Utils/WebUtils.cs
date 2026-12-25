using System.Diagnostics;

namespace AlloyClient.Utils;

public static class WebUtils {

    public static bool IsUrl(string text) => Uri.TryCreate(text, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    public static void OpenInBrowser(string url) {
        if (!IsUrl(url)) { // anything else could start a program
            return;
        }

        var info = new ProcessStartInfo(new Uri(url).AbsoluteUri);
        info.UseShellExecute = true;
        Process.Start(info)?.Dispose();
    }
}