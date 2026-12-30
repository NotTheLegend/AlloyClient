using System.Collections.Generic;
using System.Threading.Tasks;
using System.Xml.Linq;
using AlloyClient.Data;

namespace AlloyClient.AppEngine;

public struct AppResponse {
    public bool Success;
    public string Message;
}

public static class AppRequests {
    
    public const int MaxUsernameLength = 10;
    public const int MinPasswordLength = 9;
    
    private static readonly AppResponse ServerOfflineResponse = new AppResponse { Success = false, Message = "Failed to contact server." };

    public static async Task Startup() {
        await VerifyAsync();
        await GetCharList();
    }
    
    public static async Task<AppResponse> VerifyAsync() {
        var login = GlobalData.Get<LoginData>() ?? LoginData.Default;
        return await VerifyAsync(login.Username, login.Password);
    }

    public static async Task<AppResponse> VerifyAsync(string username, string password, bool saveInfo = false) {
        var response = await AppEngineClient.SendRequest("/account/verify", BuildAccountRequestData(username, password), 3);
        
        if (response == null) {
            return ServerOfflineResponse;
        }

        var xml = XElement.Parse(response);

        if (xml.Name == "Error") {
            GlobalData.Remove<LoginData>();
            return new AppResponse { Success = false, Message = xml.Value };
        }

        GlobalData.Add(new AccountData(xml));
        GlobalData.Add(new LoginData(username, password));
        
        if (saveInfo) {
            Settings.SaveLocalAccount();
        }

        return new AppResponse { Success = true };
    }
    
    public static async Task<AppResponse> Register(string username, string password) {
        var data = new Dictionary<string, string> {{"newUsername", username}, {"newPassword", password}};
        var response = await AppEngineClient.SendRequest("/account/register", data, 3);
        
        if (response == null) {
            return ServerOfflineResponse;
        }

        var result = XElement.Parse(response).Value;

        if (result != string.Empty) {
            return new AppResponse { Success = false, Message = result };
        }

        return await VerifyAsync(username, password, true);
    }
    
    public static async Task<AppResponse> ChangePassword(string password, string newPassword) {
        var login = GlobalData.Get<LoginData>();

        if (login is null) {
            return new AppResponse { Success = false, Message = "Not logged in" };
        }

        var data = BuildAccountRequestData(login.Username, password);
        data.Add("newPassword", newPassword);
        var response = await AppEngineClient.SendRequest("/account/changePassword", data);

        if (response == null) {
            return ServerOfflineResponse;
        }

        if (response == string.Empty) {
            return new AppResponse { Success = false, Message = "The server doesn't support this yet." };
        }

        var xml = XElement.Parse(response);

        if (xml.Name == "Error") {
            return new AppResponse { Success = false, Message = xml.Value };
        }

        GlobalData.Add(new LoginData(login.Username, newPassword));
        Settings.SaveLocalAccount();

        return new AppResponse { Success = true };
    }
    
    // Never retried either, see ChangeAccount
    public static async Task<AppResponse> ChangeName(string newName) {
        var login = GlobalData.Get<LoginData>();

        if (login is null) {
            return new AppResponse { Success = false, Message = "Not logged in" };
        }

        var data = BuildAccountRequestData(login.Username, login.Password);
        data.Add("newName", newName);
        var response = await AppEngineClient.SendRequest("/account/changeName", data);

        if (response == null) {
            return ServerOfflineResponse;
        }

        if (response == string.Empty) {
            return new AppResponse { Success = false, Message = "The server doesn't support this yet." };
        }

        var xml = XElement.Parse(response);

        if (xml.Name == "Error") {
            return new AppResponse { Success = false, Message = xml.Value };
        }

        GlobalData.Add(new LoginData(newName, login.Password)); // it's also what we log in with
        Settings.SaveLocalAccount();
        await GetCharList();

        return new AppResponse { Success = true };
    }
    
    public static Task<AppResponse> PurchaseSkin(ushort skinType) => ChangeAccount("/account/purchaseSkin", ("skinType", skinType));

    public static Task<AppResponse> PurchaseClass(ushort classType) => ChangeAccount("/char/purchaseClassUnlock", ("classType", classType));

    public static Task<AppResponse> PurchaseCharSlot() => ChangeAccount("/account/purchaseCharSlot");

    public static Task<AppResponse> DeleteCharacter(int charId) => ChangeAccount("/char/delete", ("charId", charId));

    // Never retried, the first try could have worked without us getting the answer
    private static async Task<AppResponse> ChangeAccount(string request, params (string Key, int Value)[] values) {
        var login = GlobalData.Get<LoginData>();

        if (login is null) {
            return new AppResponse { Success = false, Message = "Not logged in" };
        }

        var data = BuildAccountRequestData(login.Username, login.Password);
        foreach (var (key, value) in values) {
            data.Add(key, $"{value}");
        }

        var response = await AppEngineClient.SendRequest(request, data);

        if (response == null) {
            return ServerOfflineResponse;
        }

        if (response == string.Empty) {
            return new AppResponse { Success = false, Message = "The server doesn't support this yet." };
        }

        if (!response.StartsWith('<')) {
            return new AppResponse { Success = false, Message = response };
        }

        var xml = XElement.Parse(response);

        if (xml.Name == "Error") {
            return new AppResponse { Success = false, Message = xml.Value };
        }

        return await GetCharList();
    }
    
    public static async Task<LegendsData> GetLegends(LegendsTimespan timespan) {
        var (xml, error) = await GetXml("/fame/list", new Dictionary<string, string> {{"timespan", $"{timespan}".ToLowerInvariant()}});
        return error == "" ? new LegendsData(xml) : new LegendsData(error);
    }

    public static async Task<FameData> GetFame(int accountId, int charId) {
        var (xml, error) = await GetXml("/char/fame", new Dictionary<string, string> {{"accountId", $"{accountId}"}, {"charId", $"{charId}"}});
        return error == "" ? new FameData(xml) : new FameData(error);
    }

    public static async Task<GuildData> GetGuild() {
        var login = GlobalData.Get<LoginData>() ?? LoginData.Default;
        var (xml, error) = await GetXml("/guild/listMembers", BuildAccountRequestData(login.Username, login.Password));
        return error == "" ? new GuildData(xml) : new GuildData(error);
    }

    /// <summary> When it works, the message is what's in the board </summary>
    public static Task<AppResponse> GetGuildBoard() => SendBoardRequest("/guild/getBoard");

    /// <inheritdoc cref="GetGuildBoard"/>
    public static Task<AppResponse> SetGuildBoard(string text) => SendBoardRequest("/guild/setBoard", text);

    private static async Task<AppResponse> SendBoardRequest(string endpoint, string text = null) {
        var login = GlobalData.Get<LoginData>() ?? LoginData.Default;
        var data = BuildAccountRequestData(login.Username, login.Password);
        if (text != null) {
            data.Add("board", text);
        }

        var response = await AppEngineClient.SendRequest(endpoint, data);

        if (response == null) {
            return ServerOfflineResponse;
        }

        return response.StartsWith("<Error>") // the board itself isn't xml
            ? new AppResponse { Success = false, Message = XElement.Parse(response).Value }
            : new AppResponse { Success = true, Message = response };
    }

    private static async Task<(XElement Xml, string Error)> GetXml(string endpoint, Dictionary<string, string> data) {
        var response = await AppEngineClient.SendRequest(endpoint, data, 3);

        if (response == null) {
            return (null, ServerOfflineResponse.Message);
        }

        if (response == string.Empty) {
            return (null, "The server doesn't support this yet.");
        }

        var xml = XElement.Parse(response);
        return xml.Name == "Error" ? (null, xml.Value) : (xml, "");
    }

    public static async Task<AppResponse> GetCharList() {
        var login = GlobalData.Get<LoginData>() ?? LoginData.Default;
        var response = await AppEngineClient.SendRequest("/char/list", BuildAccountRequestData(login.Username, login.Password), 3);
        
        if (response == null) {
            return ServerOfflineResponse;
        }
        
        var xml = XElement.Parse(response);
        
        if (xml.Name == "Error") {
            return new AppResponse { Success = false, Message = xml.Value };
        }

        GlobalData.Add(new AccountData(xml.Element("Account")));
        GlobalData.Add(new CharacterListData(xml));
        GlobalData.Add(new NewsData(xml.Elements("NewsItem")));
        GlobalData.Add(new ServerListData(xml.Element("Servers")));
        
        return new AppResponse{ Success = true };
    }
    
    private static Dictionary<string, string> BuildAccountRequestData(string username, string password) => new() {{"username", username}, {"password", password}};
}