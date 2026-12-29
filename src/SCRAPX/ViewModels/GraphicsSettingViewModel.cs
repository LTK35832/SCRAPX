using System.Globalization;
using SCRAPX.Infrastructure;
using SCRAPX.Models;

namespace SCRAPX.ViewModels;

/// <summary>Одна строка настроек: текущее значение, диапазон и подписи для интерфейса.</summary>
public sealed class GraphicsSettingViewModel : ObservableObject
{
    private double _value;
    private bool _missingInCfg;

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

    /// <summary>Заголовок раздела над этой строкой (только у первой строки раздела).</summary>
    public string SectionHeader { get; set; } = "";

    public bool HasHeader => SectionHeader.Length > 0;

    public string ImpactText => (Setting.Impact switch
    {
        ImpactLevel.High => "HIGH IMPACT",
        ImpactLevel.Medium => "MEDIUM IMPACT",
        _ => "LOW IMPACT",
    }) + (Setting.Load.Length > 0 ? " • " + Setting.Load : "");

    /// <summary>Команда в client.cfg (показывается в строке).</summary>
    public string Command => Setting.Command ?? Setting.Id;

    /// <summary>Пометка под описанием: откуда сведения и чего мы не знаем.</summary>
    public string NoteText
    {
        get
        {
            string missing = _missingInCfg ? "NOT IN YOUR client.cfg YET • THE SHOWN VALUE IS A GUESS" : "";
            return string.Join(" • ", new[] { Setting.Note, missing }.Where(s => s.Length > 0));
        }
    }

    public bool HasNote => NoteText.Length > 0;

    public bool MissingInCfg
    {
        get => _missingInCfg;
        set
        {
            if (SetProperty(ref _missingInCfg, value))
            {
                OnPropertyChanged(nameof(NoteText));
                OnPropertyChanged(nameof(HasNote));
            }
        }
    }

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

    public string DisplayValue
    {
        get
        {
            if (Setting.Options is { Count: > 0 } o)
                return o[(int)Math.Clamp(Math.Round(_value), 0, o.Count - 1)].Label;
            return Setting.Format switch
            {
                ValueFormat.Meters => string.Create(CultureInfo.InvariantCulture, $"{_value:0}m"),
                ValueFormat.Plain => string.Create(CultureInfo.InvariantCulture, $"{_value:0.##}"),
                _ => string.Create(CultureInfo.InvariantCulture, $"{_value:0} / {Setting.Max:0}"),
            };
        }
    }

    /// <summary>Значение в том виде, в каком оно пишется в client.cfg.</summary>
    public string CfgValue
    {
        get
        {
            if (Setting.Options is { Count: > 0 } o)
                return o[(int)Math.Clamp(Math.Round(_value), 0, o.Count - 1)].CfgValue;
            return string.Create(CultureInfo.InvariantCulture, $"{_value:0.##}");
        }
    }

    /// <summary>Выставляет значение из текста cfg. Возвращает false, если такого значения у настройки нет.</summary>
    public bool TrySetFromCfg(string raw)
    {
        if (Setting.Options is { Count: > 0 } o)
        {
            for (int i = 0; i < o.Count; i++)
            {
                if (string.Equals(o[i].CfgValue, raw, StringComparison.OrdinalIgnoreCase)
                    || (double.TryParse(o[i].CfgValue, NumberStyles.Float, CultureInfo.InvariantCulture, out double a)
                        && double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double b) && Math.Abs(a - b) < 1e-9))
                {
                    Value = i;
                    return true;
                }
            }
            return false;
        }
        if (!double.TryParse(raw, NumberStyles.Float, CultureInfo.InvariantCulture, out double v) || double.IsNaN(v) || double.IsInfinity(v))
            return false;
        Value = v;
        return true;
    }

    /// <summary>Приводит значение к диапазону и шагу настройки.</summary>
    private double Snap(double value)
    {
        var clamped = Math.Clamp(value, Setting.Min, Setting.Max);
        if (Setting.Step <= 0)
        {
            return clamped;
        }

        var steps = Math.Round((clamped - Setting.Min) / Setting.Step);
        return Math.Round(Math.Min(Setting.Max, Setting.Min + (steps * Setting.Step)), 6);
    }
}
