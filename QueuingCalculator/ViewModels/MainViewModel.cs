using QueuingCalculator.Models;
using QueuingCalculator.Services;

namespace QueuingCalculator.ViewModels;

public class MainViewModel : ViewModelBase
{
    public MainViewModel()
    {
        Arrival = new DistributionInputViewModel("Arrivals", "interarrival", "λ", count: "2",
            uniformA: "0.4", uniformB: "0.6", normalSigma: "0.1");
        Service = new DistributionInputViewModel("Service", "service", "μ", count: "5",
            uniformA: "0.1", uniformB: "0.3", normalSigma: "0.05");

        Arrival.Changed += OnInputsChanged;
        Service.Changed += OnInputsChanged;

        CalculateCommand = new RelayCommand(Calculate, () => ValidationMessage is null);
        ApplyModelRules();
    }

    public IReadOnlyList<QueueModelType> ModelTypes { get; } = Enum.GetValues<QueueModelType>();

    public DistributionInputViewModel Arrival { get; }
    public DistributionInputViewModel Service { get; }

    public RelayCommand CalculateCommand { get; }

    // ---- Model selection -------------------------------------------------------------------

    private QueueModelType _selectedModel = QueueModelType.MM1;
    public QueueModelType SelectedModel
    {
        get => _selectedModel;
        set
        {
            if (!SetField(ref _selectedModel, value)) return;
            ApplyModelRules();
            OnInputsChanged();
        }
    }

    // M/M/1: both sides exponential. M/G/1: arrivals exponential, service free. G/G/1: both free.
    private void ApplyModelRules()
    {
        Arrival.IsEditable = SelectedModel == QueueModelType.GG1;
        Service.IsEditable = SelectedModel != QueueModelType.MM1;

        if (!Arrival.IsEditable) Arrival.SelectedType = DistributionType.PoissonExponential;
        if (!Service.IsEditable) Service.SelectedType = DistributionType.PoissonExponential;

        Arrival.LockedHint = "Fixed to Poisson / Exponential for M/M/1 and M/G/1.";
        Service.LockedHint = "Fixed to Poisson / Exponential for M/M/1.";
    }

    // ---- Rates
    // Both rates are per minute, the canonical unit; each side converts from the unit it was entered in.

    public double Lambda => Arrival.RatePerMinute;
    public double Mu => Service.RatePerMinute;

    // ---- Time unit
    // The unit results are shown in. Changing it converts the time-valued results; it does not recalculate.

    private TimeUnit _selectedTimeUnit = TimeUnit.Minutes;
    public TimeUnit SelectedTimeUnit
    {
        get => _selectedTimeUnit;
        set
        {
            if (!SetField(ref _selectedTimeUnit, value)) return;
            OnPropertyChanged(nameof(IsSeconds));
            OnPropertyChanged(nameof(IsMinutes));
            OnPropertyChanged(nameof(IsHours));
            OnPropertyChanged(nameof(TimeUnitLabel));
            RaiseTimeResultsChanged();
        }
    }

    public bool IsSeconds { get => SelectedTimeUnit == TimeUnit.Seconds; set { if (value) SelectedTimeUnit = TimeUnit.Seconds; } }
    public bool IsMinutes { get => SelectedTimeUnit == TimeUnit.Minutes; set { if (value) SelectedTimeUnit = TimeUnit.Minutes; } }
    public bool IsHours { get => SelectedTimeUnit == TimeUnit.Hours; set { if (value) SelectedTimeUnit = TimeUnit.Hours; } }

    public string TimeUnitLabel => SelectedTimeUnit.Label();

    // ---- Validation

    public string? ValidationMessage => Arrival.Validate() ?? Service.Validate();

    public bool HasValidationMessage => ValidationMessage is not null;

    // ---- Results  ---

    private double? _rho, _rho0, _l, _lq, _caSquared, _csSquared;
    public double? Rho { get => _rho; private set => SetField(ref _rho, value); }
    public double? Rho0 { get => _rho0; private set => SetField(ref _rho0, value); }
    public double? L { get => _l; private set => SetField(ref _l, value); }
    public double? Lq { get => _lq; private set => SetField(ref _lq, value); }

    // Time-valued results are kept in minutes and converted to the selected unit on read.
    private double? _lambdaPerMin, _muPerMin, _wMin, _wqMin, _serviceVarianceMin2;
    private double UnitMinutes => SelectedTimeUnit.Minutes();
    public double? LambdaResult => _lambdaPerMin * UnitMinutes;
    public double? MuResult => _muPerMin * UnitMinutes;
    public double? W => _wMin / UnitMinutes;
    public double? Wq => _wqMin / UnitMinutes;

    // The distribution statistics the formulas actually used.
    public double? CaSquared { get => _caSquared; private set => SetField(ref _caSquared, value); }
    public double? CsSquared { get => _csSquared; private set => SetField(ref _csSquared, value); }
    public double? ServiceVariance => _serviceVarianceMin2 / (UnitMinutes * UnitMinutes);

    private string? _errorMessage;
    public string? ErrorMessage
    {
        get => _errorMessage;
        private set
        {
            if (SetField(ref _errorMessage, value))
                OnPropertyChanged(nameof(HasError));
        }
    }

    public bool HasError => ErrorMessage is not null;

    private void Calculate()
    {
        if (ValidationMessage is not null) return;

        var arrivalParams = Arrival.Build();
        var serviceParams = Service.Build();
        var calculator = QueueCalculatorFactory.Create(SelectedModel);
        var result = calculator.Calculate(Lambda, Mu, arrivalParams, serviceParams);

        if (result.ErrorMessage is not null)
        {
            ClearResults();
            ErrorMessage = result.ErrorMessage;
            return;
        }

        ErrorMessage = null;
        Rho = result.Rho;
        Rho0 = result.Rho0;
        L = result.L;
        Lq = result.Lq;
        CaSquared = arrivalParams.SCV;
        CsSquared = serviceParams.SCV;
        _lambdaPerMin = Lambda;
        _muPerMin = Mu;
        _wMin = result.W;
        _wqMin = result.Wq;
        _serviceVarianceMin2 = serviceParams.Variance;
        RaiseTimeResultsChanged();
    }

    // ---- Helpers  ---

    // Any input change invalidates the displayed results and may change validity.
    private void OnInputsChanged()
    {
        ClearResults();
        ErrorMessage = null;
        OnPropertyChanged(nameof(ValidationMessage));
        OnPropertyChanged(nameof(HasValidationMessage));
        CalculateCommand?.RaiseCanExecuteChanged();
    }

    private void ClearResults()
    {
        Rho = Rho0 = L = Lq = CaSquared = CsSquared = null;
        _lambdaPerMin = _muPerMin = _wMin = _wqMin = _serviceVarianceMin2 = null;
        RaiseTimeResultsChanged();
    }

    private void RaiseTimeResultsChanged()
    {
        OnPropertyChanged(nameof(LambdaResult));
        OnPropertyChanged(nameof(MuResult));
        OnPropertyChanged(nameof(W));
        OnPropertyChanged(nameof(Wq));
        OnPropertyChanged(nameof(ServiceVariance));
    }
}
