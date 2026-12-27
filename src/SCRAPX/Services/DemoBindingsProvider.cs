using SCRAPX.Models;

namespace SCRAPX.Services;

/// <summary>
/// Демонстрационные данные вкладки BINDS. Имена клавиш и команд ещё не сверены с keys.cfg игры,
/// поэтому это не настоящие бинды Rust и они ничего не записывают.
/// </summary>
public sealed class DemoBindingsProvider : IBindingsProvider
{
    public IReadOnlyList<BindInput> Keyboard { get; } = BuildKeyboard();

    public IReadOnlyList<BindInput> Mouse { get; } = new BindInput[]
    {
        new("mouse0", "LMB", BindInputKind.Mouse, 24, 12, 50, 80, "M0,80 L0,50 C0,20 20,4 50,0 L50,80 Z"),
        new("mouse1", "RMB", BindInputKind.Mouse, 78, 12, 50, 80, "M50,80 L50,50 C50,20 30,4 0,0 L0,80 Z"),
        new("mouse2", "MMB", BindInputKind.Mouse, 66, 22, 20, 46, "M4,0 L16,0 C19,0 20,2 20,5 L20,41 C20,44 19,46 16,46 L4,46 C1,46 0,44 0,41 L0,5 C0,2 1,0 4,0 Z"),
        new("mouse4", "M5", BindInputKind.Mouse, 6, 104, 20, 28, "M2,0 L20,0 L20,28 L2,28 C0,28 0,26 0,24 L0,4 C0,2 0,0 2,0 Z"),
        new("mouse3", "M4", BindInputKind.Mouse, 6, 138, 20, 28, "M2,0 L20,0 L20,28 L2,28 C0,28 0,26 0,24 L0,4 C0,2 0,0 2,0 Z"),
    };

    public IReadOnlyList<BindAction> Actions { get; } = new BindAction[]
    {
        new("forward", "FORWARD", "MOVEMENT", "+forward"),
        new("backward", "BACKWARD", "MOVEMENT", "+backward"),
        new("left", "LEFT", "MOVEMENT", "+left"),
        new("right", "RIGHT", "MOVEMENT", "+right"),
        new("jump", "JUMP", "MOVEMENT", "+jump"),
        new("duck", "CROUCH", "MOVEMENT", "+duck"),
        new("sprint", "SPRINT", "MOVEMENT", "+sprint"),
        new("attack", "FIRE", "COMBAT", "+attack"),
        new("aim", "AIM", "COMBAT", "+attack2"),
        new("reload", "RELOAD", "COMBAT", "+reload"),
        new("use", "USE", "INTERACTION", "+use"),
        new("inventory", "INVENTORY", "INTERFACE", "inventory.toggle"),
        new("chat", "CHAT", "INTERFACE", "chat.open"),
        new("map", "MAP", "INTERFACE", "+map"),
        new("voice", "VOICE", "INTERFACE", "+voice"),
        new("slot1", "SLOT 1", "HOTBAR", "+slot1"),
        new("slot2", "SLOT 2", "HOTBAR", "+slot2"),
        new("slot3", "SLOT 3", "HOTBAR", "+slot3"),
        new("slot4", "SLOT 4", "HOTBAR", "+slot4"),
        new("slot5", "SLOT 5", "HOTBAR", "+slot5"),
        new("slot6", "SLOT 6", "HOTBAR", "+slot6"),

        // Осмотр и подбор. Команды ниже взяты из сообщества и ещё не проверены на этой версии игры.
        new("altlook", "ALT LOOK", "LOOK & LOOT", "+altlook",
            "Free look: rotate the camera around your character without turning the aim. Put it on any other key to replace ALT. UNVERIFIED."),
        new("altlook_loot", "ALT LOOK + HOVER LOOT", "LOOK & LOOT", "+hoverloot;+altlook",
            "Free look together with loot-under-cursor, with one key. UNVERIFIED."),
        new("altlook_attack", "ALT LOOK + FIRE", "LOOK & LOOT", "+altlook;+attack",
            "Free look together with auto-fire on one key. Be careful: it shoots while you look around. UNVERIFIED."),
        new("hoverloot", "HOVER LOOT", "LOOK & LOOT", "+hoverloot",
            "Pick up the item under the cursor without opening the loot window. UNVERIFIED."),

        // Консольные команды (те же, что вводятся в F1). Нажатие выполняет команду мгновенно.
        new("kill", "SUICIDE", "CONSOLE", "kill",
            "Instantly kills your character, the fastest way to respawn (stuck, bugged, or on the way to a bed). One accidental press means death, so use a key you will not hit by mistake."),
        new("disconnect", "DISCONNECT", "CONSOLE", "disconnect",
            "Leaves the current server and returns to the main menu."),
        new("quit", "QUIT GAME", "CONSOLE", "quit",
            "Closes the game immediately. Avoid putting it next to keys you press often."),
        new("clear", "CLEAR CONSOLE", "CONSOLE", "clear",
            "Clears the F1 console window."),
        new("perf_on", "FPS COUNTER ON", "CONSOLE", "perf 1",
            "Shows the FPS and performance counter."),
        new("perf_off", "FPS COUNTER OFF", "CONSOLE", "perf 0",
            "Hides the FPS and performance counter."),
        new("writecfg", "SAVE SETTINGS", "CONSOLE", "global.writecfg",
            "Saves current console settings to the config file right away so they survive a game restart. UNVERIFIED."),
    };

    public IReadOnlyDictionary<string, string> DefaultBindings { get; } = new Dictionary<string, string>
    {
        ["w"] = "forward", ["s"] = "backward", ["a"] = "left", ["d"] = "right",
        ["space"] = "jump", ["leftcontrol"] = "duck", ["leftshift"] = "sprint",
        ["mouse0"] = "attack", ["mouse1"] = "aim", ["r"] = "reload", ["e"] = "use",
        ["tab"] = "inventory", ["return"] = "chat", ["g"] = "map", ["v"] = "voice",
        ["1"] = "slot1", ["2"] = "slot2", ["3"] = "slot3", ["4"] = "slot4", ["5"] = "slot5", ["6"] = "slot6",
    };

    private static IReadOnlyList<BindInput> BuildKeyboard()
    {
        var keys = new List<BindInput>();
        void Add(string id, string label, double x, double y, double w = 1) =>
            keys.Add(new BindInput(id, label, BindInputKind.Keyboard, x, y, w, 1));

        // Ряд функциональных клавиш
        Add("escape", "ESC", 0, 0);
        for (int i = 0; i < 12; i++)
            Add($"f{i + 1}", $"F{i + 1}", 2 + i + (i / 4) * 0.5, 0);

        // Основной блок
        double y = 1.5, x = 0;
        Add("backquote", "`", x++, y);
        foreach (char c in "1234567890")
            Add(c.ToString(), c.ToString(), x++, y);
        Add("minus", "-", x++, y);
        Add("equals", "=", x++, y);
        Add("backspace", "BKSP", x, y, 2);

        y = 2.5; x = 0;
        Add("tab", "TAB", x, y, 1.5); x += 1.5;
        foreach (char c in "qwertyuiop")
            Add(c.ToString(), c.ToString().ToUpperInvariant(), x++, y);
        Add("leftbracket", "[", x++, y);
        Add("rightbracket", "]", x++, y);
        Add("backslash", "\\", x, y, 1.5);

        y = 3.5; x = 0;
        Add("capslock", "CAPS", x, y, 1.75); x += 1.75;
        foreach (char c in "asdfghjkl")
            Add(c.ToString(), c.ToString().ToUpperInvariant(), x++, y);
        Add("semicolon", ";", x++, y);
        Add("quote", "'", x++, y);
        Add("return", "ENTER", x, y, 2.25);

        y = 4.5; x = 0;
        Add("leftshift", "SHIFT", x, y, 2.25); x += 2.25;
        foreach (char c in "zxcvbnm")
            Add(c.ToString(), c.ToString().ToUpperInvariant(), x++, y);
        Add("comma", ",", x++, y);
        Add("period", ".", x++, y);
        Add("slash", "/", x++, y);
        Add("rightshift", "SHIFT", x, y, 2.75);

        y = 5.5;
        Add("leftcontrol", "CTRL", 0, y, 1.25);
        Add("leftwindows", "WIN", 1.25, y, 1.25);
        Add("leftalt", "ALT", 2.5, y, 1.25);
        Add("space", "SPACE", 3.75, y, 6.25);
        Add("rightalt", "ALT", 10, y, 1.25);
        Add("rightwindows", "WIN", 11.25, y, 1.25);
        Add("menu", "MENU", 12.5, y, 1.25);
        Add("rightcontrol", "CTRL", 13.75, y, 1.25);

        // Блок навигации и стрелки
        Add("insert", "INS", 15.5, 1.5); Add("home", "HOME", 16.5, 1.5); Add("pageup", "PGUP", 17.5, 1.5);
        Add("delete", "DEL", 15.5, 2.5); Add("end", "END", 16.5, 2.5); Add("pagedown", "PGDN", 17.5, 2.5);
        Add("uparrow", "UP", 16.5, 4.5);
        Add("leftarrow", "LEFT", 15.5, 5.5); Add("downarrow", "DOWN", 16.5, 5.5); Add("rightarrow", "RIGHT", 17.5, 5.5);
        return keys;
    }
}
