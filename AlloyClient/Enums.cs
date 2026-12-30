namespace AlloyClient;

public enum ScreenType {
    Menu,
    Game
}

public enum FullscreenType {
    Exclusive,
    Borderless
}

public enum ChatFilter {
    All,
    None,
    Locked,
    Guild,
    Party,
    GPL
}

// Whose HP and MP bars are shown
public enum BarFilter {
    None,
    All,
    Enemies,
    SelfAndEnemies,
    Self,
    Players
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