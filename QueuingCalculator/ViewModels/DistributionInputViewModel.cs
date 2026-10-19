using System.Globalization;
using System.Runtime.CompilerServices;
using QueuingCalculator.Models;
using QueuingCalculator.Services;

namespace QueuingCalculator.ViewModels;

// Inputs for one side of the queue (arrivals or service): "N customers every T <unit>" and the
// distribution with its parameters. Times are entered in the side's own unit and converted to
// minutes, the canonical unit, before calculating. Mean, σ², C² etc. are derived, not entered.
public class DistributionInputViewModel : ViewModelBase
{
    private readonly string _side;
    private readonly string _rateSymbol;

    public DistributionInputViewModel(string side, string timeNoun, string rateSymbol, string count,
        string uniformA, string uniformB, string normalSigma)
    {
        _side = side;
        _rateSymbol = rateSymbol;
        _countText = count;
        _uniformAText = uniformA;
        _uniformBText = uniformB;
        _normalSigmaText = normalSigma;

        Title = side;
        UniformALabel = $"Min {timeNoun} time (a)";
        UniformBLabel = $"Max {timeNoun} time (b)";
    }

    // Raised when anything that affects the calculation changes.
    public event Action? Changed;

    public string Title { get; }
    public string UniformALabel { get; }
    public string UniformBLabel { get; }

    public IReadOnlyList<DistributionType> DistributionTypes { get; } = Enum.GetValues<DistributionType>();
    public IReadOnlyList<TimeUnit> TimeUnits { get; } = Enum.GetValues<TimeUnit>();

    private string _lockedHint = "";
    public string LockedHint { get => _lockedHint; set => SetField(ref _lockedHint, value); }

    // ---- Rate: N customers every T units ---

    private string _countText;
    public string CountText { get => _countText; set => SetRateInput(ref _countText, value); }

    private string _periodText = "1";
    public string PeriodText { get => _periodText; set => SetRateInput(ref _periodText, value); }

    private TimeUnit _rateUnit = TimeUnit.Minutes;
    public TimeUnit RateUnit
    {
        get => _rateUnit;
        set
        {
            if (!SetField(ref _rateUnit, value)) return;
            OnPropertyChanged(nameof(TimeUnitLabel));
            OnPropertyChanged(nameof(RateSummary));
            Changed?.Invoke();
        }
    }

    // Unit for this side's time-valued distribution parameters (Uniform a/b, Normal σ).
    public string TimeUnitLabel => RateUnit.Label();

    // Customers per RateUnit.
    public double Rate => Parse(CountText) / Parse(PeriodText);

    public double RatePerMinute => Rate / RateUnit.Minutes();

    public string RateSummary => double.IsFinite(Rate) && Rate > 0
        ? $"{_rateSymbol} = {Format(Rate)} per {TimeUnitLabel}"
        : "";

    // ---- Editability (driven by the selected queue model) ---

    private bool _isEditable = true;
    public bool IsEditable
    {
        get => _isEditable;
        set
        {
            if (!SetField(ref _isEditable, value)) return;
            OnPropertyChanged(nameof(ShowLockedHint));
        }
    }

    public bool ShowLockedHint => !IsEditable;

    // ---- Distribution type and parameters ---

    private DistributionType _selectedType = DistributionType.PoissonExponential;
    public DistributionType SelectedType
    {
        get => _selectedType;
        set
        {
            if (!SetField(ref _selectedType, value)) return;
            OnPropertyChanged(nameof(ShowUniformParams));
            OnPropertyChanged(nameof(ShowGammaParams));
            OnPropertyChanged(nameof(ShowNormalParams));
            OnPropertyChanged(nameof(ShowWeibullParams));
            Changed?.Invoke();
        }
    }

    public bool ShowUniformParams => SelectedType == DistributionType.Uniform;
    public bool ShowGammaParams => SelectedType == DistributionType.Gamma;
    public bool ShowNormalParams => SelectedType == DistributionType.Normal;
    public bool ShowWeibullParams => SelectedType == DistributionType.Weibull;

    private string _uniformAText;
    public string UniformAText { get => _uniformAText; set => SetParam(ref _uniformAText, value); }

    private string _uniformBText;
    public string UniformBText { get => _uniformBText; set => SetParam(ref _uniformBText, value); }

    private string _gammaKText = "2";
    public string GammaKText { get => _gammaKText; set => SetParam(ref _gammaKText, value); }

    private string _normalSigmaText;
    public string NormalSigmaText { get => _normalSigmaText; set => SetParam(ref _normalSigmaText, value); }

    private string _weibullKText = "2";
    public string WeibullKText { get => _weibullKText; set => SetParam(ref _weibullKText, value); }

    // ---- Building and validation ---

    // Everything in minutes: the rate per minute, and time-valued parameters scaled to minutes.
    public DistributionParams Build()
    {
        double m = RateUnit.Minutes();
        return DistributionStatsHelper.Build(SelectedType, RatePerMinute,
            Parse(UniformAText) * m, Parse(UniformBText) * m, Parse(GammaKText), Parse(NormalSigmaText) * m,
            Parse(WeibullKText));
    }

    public string? Validate()
    {
        if (!(Parse(CountText) > 0) || !(Parse(PeriodText) > 0))
            return $"{_side}: number of customers and time must be numbers greater than 0.";
        return DistributionStatsHelper.Validate(Build(), _side);
    }

    // ---- Helpers ---

    private void SetRateInput(ref string field, string? value, [CallerMemberName] string? name = null)
    {
        if (!SetField(ref field, value ?? "", name)) return;
        OnPropertyChanged(nameof(RateSummary));
        Changed?.Invoke();
    }

    private void SetParam(ref string field, string? value, [CallerMemberName] string? name = null)
    {
        if (!SetField(ref field, value ?? "", name)) return;
        Changed?.Invoke();
    }

    private static string Format(double value) => value.ToString("G6", CultureInfo.InvariantCulture);

    internal static double Parse(string text)
        => double.TryParse(text, NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && double.IsFinite(v)
            ? v
            : double.NaN;
}
