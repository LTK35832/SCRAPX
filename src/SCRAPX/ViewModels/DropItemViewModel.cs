using SCRAPX.Infrastructure;
using SCRAPX.Models;

namespace SCRAPX.ViewModels;

public sealed class DropItemViewModel : ObservableObject
{
    public DropItemViewModel(DropItem item)
    {
        Item = item ?? throw new ArgumentNullException(nameof(item));
    }

    public DropItem Item { get; }

    public string Name => Item.Name;

    public DropState State =>
        Item.IsClaimed ? DropState.Claimed
        : Item.WatchedMinutes >= Item.RequiredMinutes ? DropState.Ready
        : DropState.InProgress;

    /// <summary>Процент 0–100.</summary>
    public int Percent => Item.RequiredMinutes <= 0
        ? 100
        : Math.Clamp(Item.WatchedMinutes * 100 / Item.RequiredMinutes, 0, 100);

    public string PercentText => $"{Percent}%";

    public string ProgressText =>
        $"{FormatMinutes(Math.Min(Item.WatchedMinutes, Item.RequiredMinutes))} / {FormatMinutes(Item.RequiredMinutes)}";

    public string ButtonText => State switch
    {
        DropState.Ready => "CLAIM REWARD",
        DropState.Claimed => "CLAIMED",
        _ => $"IN PROGRESS ({Percent}%)",
    };

    /// <summary>«1h 26m», «2h», «21m».</summary>
    public static string FormatMinutes(int minutes)
    {
        if (minutes < 60)
            return $"{minutes}m";
        int h = minutes / 60, m = minutes % 60;
        return m == 0 ? $"{h}h" : $"{h}h {m}m";
    }
}
