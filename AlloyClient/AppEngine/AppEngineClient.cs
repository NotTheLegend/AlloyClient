using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using AlloyClient.Data;
using AlloyClient.Logging;
using Microsoft.Extensions.Logging;

namespace AlloyClient.AppEngine;

public static class AppEngineClient {
    private static readonly ILogger Logger = ILogger.CreateLogger(nameof(AppEngineClient));

    private static readonly HttpClient Client = new();

    static AppEngineClient() {
        Client.BaseAddress = new Uri(Settings.AppEngineUrl);
    }

    public static async Task<string> SendRequest(string endpoint, Dictionary<string, string> data = null, uint retries = 0) {
        if (GlobalData.Contains<AppRequestFailedFlag>()) {
            Logger.Error( $"Aborting {endpoint} early. GlobalData contains AppRequestFailedFlag!");
            return null;
        }
        
        var cancellationTokenSource = new CancellationTokenSource(Settings.AppEngineTimeout);
        var content = data == null ? null : new FormUrlEncodedContent(data);

        for (var i = 1; i <= retries + 1; i++) {
            Logger.Trace($"Sending request to '{endpoint}'. Attempt {i} of {retries + 1}.");

            try {
                var response = await Client.PostAsync(endpoint, content, cancellationTokenSource.Token);
                var text =  await response.Content.ReadAsStringAsync(cancellationTokenSource.Token);
                Logger.Trace($"Request '{endpoint}' succeeded on attempt {i} of {retries + 1}.");
                return text;
            } catch (HttpRequestException) {
                Logger.Error($"Attempt {i} of {retries} for {endpoint} failed. Server offline!");
                GlobalData.Add(new AppRequestFailedFlag("Server offline!"));
                return null;
            } catch (OperationCanceledException) {
                Logger.Warn($"Request '{endpoint}' attempt {i} timed out.");
            } catch (Exception e) {
                Logger.Error( $"Request '{endpoint}' attempt {i + 1} failed: {e}");
                GlobalData.Add(new AppRequestFailedFlag("Unknown Exception"));
                return null;
            }
        }
        
        Logger.Error($"Request '{endpoint}', All attempts failed.");
        GlobalData.Add(new AppRequestFailedFlag("Server timed out!"));
        return null;
    }
}