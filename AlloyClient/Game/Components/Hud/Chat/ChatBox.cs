using System.Collections.Generic;
using AlloyClient.Networking;
using AlloyClient.Networking.Packets.Outgoing;
using Alloy.UiLib.BuiltIn;
using Alloy.UiLib.Core;
using Alloy.UiLib.Extra;
using Alloy.UiLib.Signals;
using Alloy.Common.Collections;
using OpenTK.Platform;

namespace AlloyClient.Game.Components.Hud.Chat;

public class ChatBox : DisplayContainer {
    public const int MaxWidth = Settings.DefaultScreenWidth / 2;
    private const int MaxHeight = Settings.DefaultScreenHeight / 2 - 2;
    private const int MaxLines = 7;
    private const int LinePadding = 4;

    public static readonly SingleSignal<ChatBoxLineData> AddChatLine = new();
    
    public static readonly Signal<string> OnChatOpen = new();
    public static readonly Signal OnChatHistoryUp = new();
    public static readonly Signal OnChatHistoryDown = new();

    private readonly RollingList<ChatBoxLineData> _lines = new(100);

    private readonly Container _chatContainer;
    private readonly TextInput _chatInput;
    private bool _inFocus;

    private readonly List<string> _recentTells = []; // names, the last one is the most recent
    private int _tellIndex;

    private readonly RollingList<string> _sentMessages = new(25);
    private int _sentIndex; // how many messages back the input is showing, 0 = what the user typed
    private string _typedText = string.Empty;

    private readonly Timer _timer = new(1000);

    private int _lineOffset;
    private bool _showMax;

    public ChatBox() {
        Y = Settings.DefaultScreenHeight;
        Anchor = UiAnchor.BottomLeft;


        _chatContainer = new Container();
        _chatContainer.Anchor = UiAnchor.BottomLeft;
        AddChild(_chatContainer);
        
        _chatInput = new TextInput(new InputConfig {
            FontSize = 18,
            FontType = FontType.Bold,
            GlowStyle = new GlowStyle(Color.Black, 3),
            ClickToActivate = true,
            Width = MaxWidth,
            OnFocus = FocusTextInput,
            OnUnfocus = UnfocusTextInput
        });
        
        AddEventListener(Event.AddedToStage, AddHandlers);
        AddEventListener(Event.RemovedFromStage, RemoveHandlers);
    }
    
    private void AddHandlers() {
        AddChatLine.Set(AddChatBoxLine);
        OnChatOpen.Add(HandleChatOpen);
        OnChatHistoryUp.Add(OnPageUp);
        OnChatHistoryDown.Add(OnPageDown);
        Stage.AddEventListener(Event.Cancel, OnCancel);
        _timer.AddEventListener(TimerEvent.Timer, Refresh);
        _timer.Start();
    }

    private void RemoveHandlers() {
        AddChatLine.Remove();
        OnChatOpen.Remove(HandleChatOpen);
        OnChatHistoryUp.Remove(OnPageUp);
        OnChatHistoryDown.Remove(OnPageDown);
        Stage.RemoveEventListener(Event.Cancel, OnCancel);
        _timer.RemoveEventListener(TimerEvent.Timer, Refresh);
        _timer.Stop();
    }

    private void OnPageUp() {
        if (_showMax) {
            _lineOffset = Math.Max(0,Math.Min(_lines.Count - MaxLines ,_lineOffset + MaxLines));
        } else {
            _showMax = true;
        }
        
        Refresh();
    }

    private void OnPageDown() {
        if (_lineOffset == 0) {
            _showMax = false;
        } else {
            _lineOffset = Math.Max(0, _lineOffset - MaxLines);
        }
        
        Refresh();
    }

    private void AddChatBoxLine(ChatBoxLineData data) {
        _lines.Add(data);
        AddRecentTell(data);
        Refresh();
    }

    private void AddRecentTell(ChatBoxLineData data) {
        if (data.Recipient == string.Empty || data.Recipient.StartsWith('*')) { // *Guild* is a chat, not a player
            return;
        }

        var name = data.ToMe ? data.Name.TrimStart(ChatBoxLine.AdminNameChar) : data.Recipient;
        _recentTells.Remove(name);
        _recentTells.Add(name);
        _tellIndex = _recentTells.Count;
    }

    private void Refresh() {
        _chatContainer.RemoveChildren();

        var now = Main.GetTime();
        var yPos = MaxHeight;

        var startLine = Math.Max(0, _lines.Count - _lineOffset) - 1;
        var endLine = Math.Max(0, _lines.Count - _lineOffset - MaxLines - 1);

        for (var i = startLine; i >= endLine; i--) {
            var line = _lines[i];
            if (!_showMax && now > line.Time + 20000) {
                continue;
            }
                
            var sprite = line.Sprite;
            sprite.X = 3;
            sprite.Y = yPos -= sprite.Height + LinePadding;

            _chatContainer.AddChild(line.Sprite);
        }
    }

    private void HandleChatKey() {
        if (_inFocus) {
            var hasText = _chatInput.HasText(true);
            if (hasText) {
                if (!ChatBoxCommands.TryRun(_chatInput.Text)) {
                    var textPacket = PlayerText.CreatePacket();
                    textPacket.Text = _chatInput.Text;
                    Client.QueuePacket(textPacket);
                }

                _sentMessages.Add(_chatInput.Text);
                _sentIndex = 0;
            }
            
            OnKeyUnfocus(hasText);
        } else {
            OnKeyFocus();
        }
    }

    private void HandleChatOpen(string text) {
        if (text == string.Empty) {
            HandleChatKey();
            return;
        }

        _chatInput.SetText(text);
        OnKeyFocus();

        if (text == "/tell ") {
            ShowRecentTell(-1);
        }
    }

    private void ShowRecentTell(int direction) {
        if (_recentTells.Count == 0) {
            _chatInput.SetText("/tell ");
            return;
        }

        _tellIndex = Math.Clamp(_tellIndex + direction, 0, _recentTells.Count - 1);
        _chatInput.SetText($"/tell {_recentTells[_tellIndex]} ");
    }

    private void OnCancel() => OnKeyUnfocus(false);

    private void OnKeyFocus() {
        if (!Contains(_chatInput)) {
            AddChild(_chatInput);
        }
        _chatInput.Focus();
    }
    
    private void OnKeyUnfocus(bool clear) {
        if (clear || !_chatInput.HasText(false)) {
            RemoveChild(_chatInput);
        }
        _chatInput.UnFocus(clear);
    }

    private void FocusTextInput() {
        UserInput.SetManualFocus(false);
        Stage.AddEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        _inFocus = true;
        _tellIndex = _recentTells.Count;
    }

    private void UnfocusTextInput() {
        UserInput.SetManualFocus(true);
        Stage.RemoveEventListener(KeyboardEvent.KeyDown, OnKeyDown);
        _inFocus = false;
    }
    
    private void OnKeyDown(KeyboardEvent args) {
        args.StopPropagation(); // tab would move the focus
        if (args.Code == Settings.Chat.Key) {
            HandleChatKey();
        } else if (args.Code == Scancode.UpArrow) {
            ScrollSentMessages(1);
        } else if (args.Code == Scancode.DownArrow) {
            ScrollSentMessages(-1);
        } else if (args.Code == Scancode.Tab && (!_chatInput.HasText(true) || _chatInput.Text.StartsWith("/tell "))) { // not the tell key's setting, that could be a letter
            ShowRecentTell(args.Shift ? 1 : -1);
        }
    }

    private void ScrollSentMessages(int direction) {
        if (_sentIndex == 0 || _chatInput.Text != _sentMessages[^_sentIndex]) {
            _typedText = _chatInput.Text;
            _sentIndex = 0;
        }

        var index = Math.Clamp(_sentIndex + direction, 0, _sentMessages.Count);
        if (index == _sentIndex) {
            return;
        }

        _sentIndex = index;
        _chatInput.SetText(index == 0 ? _typedText : _sentMessages[^index]);
    }
}