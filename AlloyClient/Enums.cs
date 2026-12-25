namespace AlloyClient;

public enum ScreenType {
    Menu,
    Game
}

public enum FullscreenType {
    Exclusive,
    Borderless
}

public enum ChatInclude {
    None,
    Guild,
    Party,
    GP
}

public enum ChatFilter {
    All,
    None,
    Locked,
    Guild,
    Party,
    GPL
}

public enum SpeechColors {
    Default,
    Enemy,
    Guild,
    Party,
    Tell,
    New,
    Hurry,
    Discount
}

public enum UseType {
    DEFAULT = 0,
    START_USE = 1,
    END_USE = 2
}