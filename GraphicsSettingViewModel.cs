using System.Globalization;
using SCRAPX.Infrastructure;
using SCRAPX.Models;

namespace SCRAPX.ViewModels;

/// <summary>Одна строка настроек: текущее значение, диапазон и подписи для интерфейса.</summary>
public sealed class GraphicsSettingViewModel : ObservableObject
{
    private double _value;

    public GraphicsSettingViewModel(GraphicsSetting setting)
    {
        Setting = setting ?? throw new ArgumentNullException(nameof(setting));
        _value = setting.Min;
    }

    public GraphicsSetting Setting { get; }

    public string Id => Setting.Id;

    public string Name => Setting.Name;

    public string Description => Setting.Description;

    public double Minimum => Setting.Min;

    public double Maximum => Setting.Max;

    public double Step => Setting.Step;

    public ImpactLevel Impact => Setting.Impact;

    public string ImpactText => Setting.Impact switch
    {
        ImpactLevel.High => "HIGH IMPACT",
        ImpactLevel.Medium => "MEDIUM IMPACT",
        _ => "LOW IMPACT",
    };

    public double Value
    {
        get => _value;
        set
        {
            if (SetProperty(ref _value, Snap(value)))
            {
                OnPropertyChanged(nameof(DisplayValue));
            }
        }
    }

    public string DisplayValue => Setting.Format switch
    {
        ValueFormat.Meters => string.Create(CultureInfo.InvariantCulture, $"{_value:0}m"),
        _ => string.Create(CultureInfo.InvariantCulture, $"{_value:0} / {Setting.Max:0}"),
    };

    /// <summary>Приводит значение к диапазону и шагу настройки.</summary>
    private double Snap(double value)
    {
        var clamped = Math.Clamp(value, Setting.Min, Setting.Max);
        if (Setting.Step <= 0)
        {
            return clamped;
        }

        var steps = Math.Round((clamped - Setting.Min) / Setting.Step);
        return Math.Min(Setting.Max, Setting.Min + (steps * Setting.Step));
    }
}
