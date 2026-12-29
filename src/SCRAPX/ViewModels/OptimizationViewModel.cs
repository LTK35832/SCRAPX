using SCRAPX.Services;
using SCRAPX.Services.Game;

namespace SCRAPX.ViewModels;

/// <summary>
/// Вкладка OPTIMIZATION: настройки клиента, которые убирают лишние эффекты и анимации ради FPS.
/// Работает как TWEAKS (запись в client.cfg с резервной копией, отказ при запущенной игре). Выключенный переключатель
/// удаляет строку команды из cfg, поэтому игра использует собственное значение по умолчанию.
/// </summary>
public sealed class OptimizationViewModel : TweaksViewModel
{
    public OptimizationViewModel(GameConfigService service, Func<string?> findCfgDir, INotificationService notifications)
        : base(service, findCfgDir, notifications, "OPTIMIZATION", "REMOVES EXTRA EFFECTS AND ANIMATIONS FOR MORE FPS • WRITTEN TO client.cfg BEFORE YOU START THE GAME", Build)
    {
    }

    private static IReadOnlyList<TweakViewModel> Build(Action changed) => new List<TweakViewModel>
    {
        new("CHARACTER EYE MOVEMENT OFF", "Turns off eye movement of player characters. Less animation work, no visible effect in a fight. WARNING: this command is missing from a real client.cfg of the current game version, so it may no longer exist.", "player.eye_movement", "false", null, false, changed),
        new("EYE BLINKING OFF", "Turns off the blinking animation of player characters. WARNING: this command is missing from a real client.cfg of the current game version, so it may no longer exist.", "player.eye_blinking", "false", null, false, changed),
        new("OWN BODY OFF (FIRST PERSON)", "Hides your own body in first person, including while you use a vehicle.", "legs.enablelegs", "false", null, false, changed),
        new("FOOT IK OFF", "Turns off the extra leg positioning on uneven ground for player characters.", "player.footik", "false", null, false, changed),
        new("COLD BREATH OFF", "Turns off the visual steam coming out of the mouth in cold weather.", "player.cold_breath", "false", null, false, changed),
        new("DECAL LIMIT 20", "Limits how many bullet marks and other decals are shown at the same time. WARNING: this command is missing from a real client.cfg of the current game version, so it may no longer exist.", "decal.limit", "20", null, false, changed),
        new("CREATION EFFECTS OFF", "Turns off the extra visual effects when objects are created and placed.", "effects.creationeffects", "false", null, false, changed),
        new("GIB DISTANCE 0", "Minimizes the distance at which debris is shown.", "effects.maxgibdist", "0", null, false, changed),
    };
}
