using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Threading.Tasks;
using System.Xml;
using System.Xml.Linq;
using AlloyClient.Data;

namespace AlloyClient.AppEngine;

public struct AppResponse {
    public bool Success;
    public string Message;

    public static AppResponse CreateSuccess(string message = null) => new() {Success = true, Message = message};
    
    public static AppResponse CreateFailure(string message = null) => new() {Success = false, Message = message};
}

public static class AppRequests {

    public const int MaxUsernameLength = 10;
    public const int MinPasswordLength = 9;

    private struct GenericResponse<T> {
        public bool Success;
        public T Data;
        public bool WasErrorXml;
        public string FailureMessage;

        public AppResponse AsAppFailure() => new() {Success = Success, Message = FailureMessage};

        public static GenericResponse<T> CreateGenericFailure(string message) => new() {Success = false, Data = default, FailureMessage = message};
        public static GenericResponse<T> CreateXmlFailure(string message) => new() {Success = false, Data = default, WasErrorXml = true, FailureMessage = message};

        public static GenericResponse<T> CreateSuccess(T data) => new() {Success = false, Data = data};
    }

    public static async Task Startup() {
        await VerifyAsync();
        await GetCharList();
    }

    public static async Task<AppResponse> VerifyAsync(string username, string password, bool saveInfo = false) => await VerifyAsync(new LoginData(username, password), saveInfo);

    public static async Task<AppResponse> VerifyAsync(LoginData login = null, bool saveInfo = false) {
        login ??= GlobalData.Get<LoginData>() ?? LoginData.Default;
        var data = CreateRequestData();
        AddAccountData(data, login);

        var response = await DoGenericRequestXml("/account/verify", data);

        if (!response.Success) {
            if (response.WasErrorXml) {
                GlobalData.Remove<LoginData>();
            }

            return response.AsAppFailure();
        }

        GlobalData.Add(new AccountData(response.Data));
        GlobalData.Add(login);

        if (saveInfo) {
            Settings.SaveLocalAccount();
        }

        return AppResponse.CreateSuccess();
    }

    public static async Task<AppResponse> GetCharList() {
        var login = GlobalData.Get<LoginData>() ?? LoginData.Default;
        var data = CreateRequestData();
        AddAccountData(data, login);

        var response = await DoGenericRequestXml("/char/list", data);

        if (!response.Success) {
            return response.AsAppFailure();
        }

        GlobalData.Add(new AccountData(response.Data.Element("Account")));
        GlobalData.Add(new CharacterListData(response.Data));
        GlobalData.Add(new NewsData(response.Data.Elements("NewsItem")));
        GlobalData.Add(new ServerListData(response.Data.Element("Servers")));

        return AppResponse.CreateSuccess();
    }

    public static async Task<AppResponse> Register(string username, string password) {
        var data = new Dictionary<string, string> {{"newUsername", username}, {"newPassword", password}};
        var response = await DoGenericRequestXml("/account/register", data);

        if (!response.Success) {
            return response.AsAppFailure();
        }

        return await VerifyAsync(username, password, true);
    }

    public static async Task<AppResponse> ChangePassword(string password, string newPassword) {
        var data = CreateRequestData();
        data.Add("newPassword", newPassword);

        var response = await DoAccountRequestXml("/account/changePassword", data, 0);

        if (!response.Success) {
            return response.AsAppFailure();
        }

        var login = GlobalData.Get<LoginData>();
        GlobalData.Add(new LoginData(login.Username, newPassword));
        Settings.SaveLocalAccount();

        return AppResponse.CreateSuccess();
    }

    public static async Task<AppResponse> ChangeName(string newName) {
        var data = CreateRequestData();
        data.Add("newName", newName);

        var response = await DoAccountRequestXml("/account/changeName", data, 0);

        if (!response.Success) {
            return response.AsAppFailure();
        }

        var login = GlobalData.Get<LoginData>();
        GlobalData.Add(new LoginData(newName, login.Password));
        Settings.SaveLocalAccount();
        await GetCharList();

        return AppResponse.CreateSuccess();
    }

    public static Task<AppResponse> PurchaseSkin(ushort skinType) => DoAccountModification("/account/purchaseSkin", "skinType", skinType);

    public static Task<AppResponse> PurchaseClass(ushort classType) => DoAccountModification("/char/purchaseClassUnlock", "classType", classType);

    public static Task<AppResponse> PurchaseCharSlot() => DoAccountModification("/account/purchaseCharSlot");

    public static Task<AppResponse> DeleteCharacter(int charId) => DoAccountModification("/char/delete", "charId", charId);



    public static async Task<LegendsData> GetLegends(LegendsTimespan timespan) {
        var data = CreateRequestData();
        data.Add("timespan", $"{timespan}".ToLowerInvariant());

        var response = await DoGenericRequestXml("/fame/list", data);

        if (!response.Success) {
            return new LegendsData(response.FailureMessage);
        }

        return new LegendsData(response.Data);
    }

    public static async Task<FameData> GetFame(int accountId, int charId) {
        var data = CreateRequestData();
        data.Add("accountId", $"{accountId}");
        data.Add("charId", $"{charId}");

        var response = await DoGenericRequestXml("/char/fame", data);

        if (!response.Success) {
            return new FameData(response.FailureMessage);
        }

        return new FameData(response.Data);
    }

    public static async Task<GuildData> GetGuild() {
        var response = await DoAccountRequestXml("/guild/listMembers", CreateRequestData());

        if (!response.Success) {
            return new GuildData(response.FailureMessage);
        }

        return new GuildData(response.Data);
    }

    public static async Task<AppResponse> GetGuildBoard() {
        var response = await DoAccountRequest("/guild/getBoard", CreateRequestData());

        if (response.Success) {
            return AppResponse.CreateSuccess(response.Data);
        }

        if (TryParseXml(response.Data, out var xml) && xml.Name.LocalName == "Error") {
            return AppResponse.CreateFailure(xml.Value);
        }

        return AppResponse.CreateFailure(response.Data);

    }

    public static async Task<AppResponse> SetGuildBoard(string text) {
        var data = CreateRequestData();
        data.Add("board", text);

        var response = await DoAccountRequest("/guild/setBoard", data, 0);

        if (response.Success) {
            return AppResponse.CreateSuccess(response.Data);
        }

        if (TryParseXml(response.Data, out var xml) && xml.Name.LocalName == "Error") {
            return AppResponse.CreateFailure(xml.Value);
        }

        return AppResponse.CreateFailure(response.Data);

    }

    #region RequestHelpers

    private static async Task<AppResponse> DoAccountModification(string request, string key, int value) => await DoAccountModification(request, key, $"{value}");

    private static async Task<AppResponse> DoAccountModification(string request, string key = null, string value = null) {
        var data = CreateRequestData();

        if (!string.IsNullOrWhiteSpace(key) && !string.IsNullOrWhiteSpace(value)) {
            data.Add(key, value);
        }

        var response = await DoAccountRequestXml(request, data, 0);

        if (!response.Success) {
            return response.AsAppFailure();
        }

        return await GetCharList();
    }

    private static async Task<GenericResponse<XElement>> DoAccountRequestXml(string endpoint, Dictionary<string, string> data, uint retries = 3) {
        var login = GlobalData.Get<LoginData>();

        if (login is null) {
            return GenericResponse<XElement>.CreateGenericFailure("Not logged in.");
        }

        AddAccountData(data, login);

        return await DoGenericRequestXml(endpoint, data, retries);
    }

    private static async Task<GenericResponse<string>> DoAccountRequest(string endpoint, Dictionary<string, string> data, uint retries = 3) {
        var login = GlobalData.Get<LoginData>();

        if (login is null) {
            return GenericResponse<string>.CreateGenericFailure("Not logged in.");
        }

        AddAccountData(data, login);

        return await DoGenericRequest(endpoint, data, retries);
    }

    private static async Task<GenericResponse<XElement>> DoGenericRequestXml(string endpoint, Dictionary<string, string> data, uint retries = 3) {
        var response = await DoGenericRequest(endpoint, data, retries);

        if (!response.Success) {
            return GenericResponse<XElement>.CreateGenericFailure(response.FailureMessage);
        }

        if (!TryParseXml(response.Data, out var xml)) {
            return GenericResponse<XElement>.CreateGenericFailure("Server returned malformed xml.");
        }

        if (xml.Name.LocalName == "Error") {
            return GenericResponse<XElement>.CreateXmlFailure(xml.Value);
        }

        return GenericResponse<XElement>.CreateSuccess(xml);
    }

    private static async Task<GenericResponse<string>> DoGenericRequest(string endpoint, Dictionary<string, string> data, uint retries = 3) {
        var response = await AppEngineClient.SendRequest(endpoint, data, retries);

        if (response is null) {
            return GenericResponse<string>.CreateGenericFailure("Failed to contact server.");
        }

        if (response == string.Empty) {
            return GenericResponse<string>.CreateGenericFailure("The server doesn't support this yet.");
        }

        return GenericResponse<string>.CreateSuccess(response);
    }

    private static bool TryParseXml(string input, [NotNullWhen(true)] out XElement element) {
        element = null;

        if (string.IsNullOrWhiteSpace(input))
            return false;

        try {
            element = XElement.Parse(input);
            return true;
        } catch (XmlException) {
            return false;
        }
    }

    private static Dictionary<string, string> CreateRequestData() => new(); // im too lazy

    private static void AddAccountData(Dictionary<string, string> data, LoginData login) {
        data["username"] = login.Username;
        data["password"] = login.Password;
    }

    #endregion
}