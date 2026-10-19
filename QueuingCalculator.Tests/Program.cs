using QueuingCalculator.Models;
using QueuingCalculator.Services;
using QueuingCalculator.ViewModels;

int failures = 0;

void Check(string name, double actual, double expected, double tol = 1e-4)
{
    bool ok = Math.Abs(actual - expected) <= tol;
    if (!ok) failures++;
    Console.WriteLine($"{(ok ? "PASS" : "FAIL")}  {name,-45} actual={actual:0.######}  expected={expected:0.######}");
}

void Assert(string name, bool condition)
{
    if (!condition) failures++;
    Console.WriteLine($"{(condition ? "PASS" : "FAIL")}  {name}");
}

QueueResult Run(QueueModelType model, double lambda, double mu, DistributionParams arrival, DistributionParams service)
    => QueueCalculatorFactory.Create(model).Calculate(lambda, mu, arrival, service);

void CheckMatchesMM1(string label, QueueResult r)
{
    Assert($"{label}: stable, no error", r.IsStable && r.ErrorMessage is null);
    Check($"{label}: ρ", r.Rho, 0.4);
    Check($"{label}: ρ₀", r.Rho0, 0.6);
    Check($"{label}: Lq", r.Lq, 0.4 * 0.4 / 0.6);
    Check($"{label}: Wq", r.Wq, 0.4 * 0.4 / 0.6 / 2);
    Check($"{label}: W", r.W, 1.0 / 3);
    Check($"{label}: L", r.L, 2.0 / 3);
}

var expA = DistributionStatsHelper.Exponential(2);
var expS = DistributionStatsHelper.Exponential(5);

Console.WriteLine("== M/M/1, λ=2, μ=5 ==");
var mm1 = Run(QueueModelType.MM1, 2, 5, expA, expS);
CheckMatchesMM1("M/M/1", mm1);

Console.WriteLine("\n== M/G/1 with exponential service reduces to M/M/1 ==");
var mg1 = Run(QueueModelType.MG1, 2, 5, expA, expS);
CheckMatchesMM1("M/G/1(exp)", mg1);
Check("M/G/1(exp) Lq == M/M/1 Lq", mg1.Lq, mm1.Lq, 1e-12);

Console.WriteLine("\n== G/G/1 with exponential both sides reduces to M/M/1 ==");
var gg1 = Run(QueueModelType.GG1, 2, 5, expA, expS);
CheckMatchesMM1("G/G/1(exp,exp)", gg1);
Check("G/G/1(exp,exp) Lq == M/M/1 Lq", gg1.Lq, mm1.Lq, 1e-12);

Console.WriteLine("\n== Gamma with k=1 is exponential ==");
var gammaK1 = DistributionStatsHelper.Build(DistributionType.Gamma, 5, gammaK: 1);
Check("Gamma(k=1) variance == 1/μ²", gammaK1.Variance, 1.0 / 25, 1e-12);
Check("Gamma(k=1) SCV", gammaK1.SCV, 1.0, 1e-12);
var gammaK4 = DistributionStatsHelper.Build(DistributionType.Gamma, 5, gammaK: 4);
Check("Gamma(k=4) mean == 1/μ", gammaK4.Mean, 0.2, 1e-12);
Check("Gamma(k=4) SCV == 1/k", gammaK4.SCV, 0.25, 1e-12);

Console.WriteLine("\n== Instability: λ=6, μ=5 ==");
var unstable = Run(QueueModelType.MM1, 6, 5, DistributionStatsHelper.Exponential(6), expS);
Assert("unstable flagged", !unstable.IsStable && unstable.ErrorMessage is not null);
Console.WriteLine($"      message: {unstable.ErrorMessage}");
var boundary = Run(QueueModelType.MM1, 5, 5, DistributionStatsHelper.Exponential(5), expS);
Assert("ρ = 1 exactly is unstable", !boundary.IsStable && boundary.ErrorMessage is not null);
var nonPositive = Run(QueueModelType.MM1, 0, 5, expA, expS);
Assert("λ = 0 rejected", nonPositive.ErrorMessage is not null);

Console.WriteLine("\n== Uniform service spot check: U(0.1, 0.3), λ=2, μ=5 ==");
var uni = DistributionStatsHelper.Build(DistributionType.Uniform, 5, 0.1, 0.3);
Check("Uniform variance = 0.2²/12", uni.Variance, 0.04 / 12, 1e-12);
Check("Uniform mean", uni.Mean, 0.2, 1e-12);
var mg1Uni = Run(QueueModelType.MG1, 2, 5, expA, uni);
// P-K: (4·0.003333 + 0.16) / (2·0.6) = 0.144444
Check("M/G/1 uniform Lq", mg1Uni.Lq, (4 * 0.04 / 12 + 0.16) / 1.2);
Assert("Lq changed vs exponential service", Math.Abs(mg1Uni.Lq - mg1.Lq) > 1e-6);
Assert("Lower service variance => lower Lq", mg1Uni.Lq < mg1.Lq);

Console.WriteLine("\n== Validation helper ==");
Assert("a ≥ b rejected", DistributionStatsHelper.Validate(DistributionStatsHelper.Build(DistributionType.Uniform, 5, 0.3, 0.1), "Service") is not null);
Assert("k = 0 rejected", DistributionStatsHelper.Validate(DistributionStatsHelper.Build(DistributionType.Gamma, 5, gammaK: 0), "Service") is not null);
Assert("valid uniform accepted", DistributionStatsHelper.Validate(uni, "Service") is null);

Console.WriteLine("\n== Gamma function ==");
Check("Γ(0.5) = √π", SpecialFunctions.Gamma(0.5), Math.Sqrt(Math.PI), 1e-12);
Check("Γ(5) = 24", SpecialFunctions.Gamma(5), 24, 1e-10);
Check("Γ(1.5) = √π/2", SpecialFunctions.Gamma(1.5), Math.Sqrt(Math.PI) / 2, 1e-12);

Console.WriteLine("\n== Weibull ==");
var weibullK1 = DistributionStatsHelper.Build(DistributionType.Weibull, 5, weibullK: 1);
Check("Weibull(k=1) mean == 1/μ", weibullK1.Mean, 0.2, 1e-12);
Check("Weibull(k=1) SCV == 1 (exponential)", weibullK1.SCV, 1, 1e-10);
var weibullK2 = DistributionStatsHelper.Build(DistributionType.Weibull, 5, weibullK: 2);
Check("Weibull(k=2) SCV == 4/π − 1", weibullK2.SCV, 4 / Math.PI - 1, 1e-10);
var gg1Weibull = Run(QueueModelType.GG1, 2, 5, DistributionStatsHelper.Build(DistributionType.Weibull, 2, weibullK: 1), weibullK1);
Check("G/G/1 Weibull(k=1) both sides Lq == M/M/1 Lq", gg1Weibull.Lq, mm1.Lq, 1e-9);

Console.WriteLine("\n== Normal ==");
var normal = DistributionStatsHelper.Build(DistributionType.Normal, 5, normalSigma: 0.05);
Check("Normal mean == 1/μ", normal.Mean, 0.2, 1e-12);
Check("Normal variance == σ²", normal.Variance, 0.0025, 1e-12);
Check("Normal SCV", normal.SCV, 0.0625, 1e-12);

Console.WriteLine("\n== Directly entered statistics (variance override) ==");
Check("VarianceFrom(C² = 1, mean 0.2)", DistributionStatsHelper.VarianceFrom(StatKind.Scv, 1, 0.2), 0.04, 1e-12);
Check("VarianceFrom(C = 0.5, mean 0.2)", DistributionStatsHelper.VarianceFrom(StatKind.Cv, 0.5, 0.2), 0.01, 1e-12);
Check("VarianceFrom(σ = 0.1)", DistributionStatsHelper.VarianceFrom(StatKind.StdDev, 0.1, 0.2), 0.01, 1e-12);
Assert("VarianceFrom(negative) is NaN", double.IsNaN(DistributionStatsHelper.VarianceFrom(StatKind.Variance, -1, 0.2)));

var deterministic = DistributionStatsHelper.Build(DistributionType.Gamma, 5, gammaK: 2);
deterministic.VarianceOverride = 0;
var md1 = Run(QueueModelType.MG1, 2, 5, expA, deterministic);
Check("M/G/1 with σs² = 0 (M/D/1) Lq = ρ²/(2(1−ρ))", md1.Lq, 0.16 / 1.2);

var ca = DistributionStatsHelper.Build(DistributionType.Uniform, 2, 0.4, 0.6);
ca.VarianceOverride = DistributionStatsHelper.VarianceFrom(StatKind.Scv, 1, ca.Mean);
var cs = DistributionStatsHelper.Build(DistributionType.Normal, 5, normalSigma: 0.01);
cs.VarianceOverride = DistributionStatsHelper.VarianceFrom(StatKind.Scv, 1, cs.Mean);
Check("Override Ca² = 1 reaches SCV", ca.SCV, 1, 1e-12);
Check("G/G/1 with Ca² = Cs² = 1 overrides Lq == M/M/1 Lq", Run(QueueModelType.GG1, 2, 5, ca, cs).Lq, mm1.Lq, 1e-12);

Console.WriteLine("\n== New validation rules ==");
Assert("Weibull k = 0 rejected", DistributionStatsHelper.Validate(DistributionStatsHelper.Build(DistributionType.Weibull, 5, weibullK: 0), "Service") is not null);
Assert("Weibull k = 0.001 (overflow) rejected", DistributionStatsHelper.Validate(DistributionStatsHelper.Build(DistributionType.Weibull, 5, weibullK: 0.001), "Service") is not null);
Assert("Normal σ < 0 rejected", DistributionStatsHelper.Validate(DistributionStatsHelper.Build(DistributionType.Normal, 5, normalSigma: -1), "Service") is not null);
var badOverride = DistributionStatsHelper.Exponential(5);
badOverride.VarianceOverride = double.NaN;
Assert("invalid override rejected", DistributionStatsHelper.Validate(badOverride, "Service") is not null);
var overrideHidesBadParams = DistributionStatsHelper.Build(DistributionType.Uniform, 5, 0.3, 0.1);
overrideHidesBadParams.VarianceOverride = 0.01;
Assert("override ignores invalid distribution params", DistributionStatsHelper.Validate(overrideHidesBadParams, "Service") is null);

Console.WriteLine("\n== ViewModel: rate inputs ==");
var vm = new MainViewModel();
Check("defaults: λ = 2 per min", vm.Lambda, 2);
Check("defaults: μ = 5 per min", vm.Mu, 5);
vm.Arrival.CountText = "5";
vm.Arrival.PeriodText = "2";
Check("5 customers every 2 min → λ = 2.5", vm.Lambda, 2.5, 1e-12);
Assert("rate summary shown", vm.Arrival.RateSummary == "λ = 2.5 per min");
vm.Arrival.CountText = "30";
vm.Arrival.PeriodText = "1";
vm.Arrival.RateUnit = TimeUnit.Hours;
Check("30 every 1 hr → 0.5 per min", vm.Lambda, 0.5, 1e-12);
vm.Arrival.CountText = "1";
vm.Arrival.PeriodText = "30";
vm.Arrival.RateUnit = TimeUnit.Seconds;
Check("1 every 30 sec → 2 per min", vm.Lambda, 2, 1e-12);

vm.Arrival.PeriodText = "0";
Assert("zero time blocks Calculate", !vm.CalculateCommand.CanExecute(null) && vm.HasValidationMessage);
vm.Arrival.PeriodText = "abc";
Assert("non-numeric time blocks Calculate", !vm.CalculateCommand.CanExecute(null));
vm.Arrival.PeriodText = "30";
vm.Service.CountText = "";
Assert("blank count blocks Calculate", !vm.CalculateCommand.CanExecute(null));
vm.Service.CountText = "5";
Assert("valid again", vm.CalculateCommand.CanExecute(null));

Console.WriteLine("\n== ViewModel: mixed units ==");
var hours = new MainViewModel();
hours.Arrival.CountText = "120"; hours.Arrival.RateUnit = TimeUnit.Hours; // = 2 per min
hours.Service.CountText = "1"; hours.Service.PeriodText = "12"; hours.Service.RateUnit = TimeUnit.Seconds; // = 5 per min
hours.CalculateCommand.Execute(null);
Check("mixed units: ρ = 0.4", hours.Rho ?? double.NaN, 0.4, 1e-12);
Check("mixed units: W = 1/3 min", hours.W ?? double.NaN, 1.0 / 3, 1e-12);

Console.WriteLine("\n== ViewModel: display unit converts results ==");
var d = new MainViewModel();
d.Arrival.CountText = "5"; d.Arrival.PeriodText = "2";
d.Service.CountText = "3";
d.CalculateCommand.Execute(null);
Check("M/M/1 ρ = 5/6", d.Rho ?? double.NaN, 5.0 / 6, 1e-12);
Check("W = 2 min", d.W ?? double.NaN, 2, 1e-12);
double wqMin = d.Wq ?? double.NaN, lq = d.Lq ?? double.NaN;
d.SelectedTimeUnit = TimeUnit.Hours;
Check("hours: W = 2/60 hr", d.W ?? double.NaN, 2.0 / 60, 1e-12);
Check("hours: Wq = Wq(min)/60", d.Wq ?? double.NaN, wqMin / 60, 1e-12);
Check("hours: λ = 150 per hr", d.LambdaResult ?? double.NaN, 150, 1e-9);
Check("hours: μ = 180 per hr", d.MuResult ?? double.NaN, 180, 1e-9);
Check("hours: Lq unchanged", d.Lq ?? double.NaN, lq, 1e-12);
d.SelectedTimeUnit = TimeUnit.Seconds;
Check("seconds: W = 120 sec", d.W ?? double.NaN, 120, 1e-9);
Check("seconds: σₛ² = (1/3 min)² in sec² = 400", d.ServiceVariance ?? double.NaN, 400, 1e-9);
Assert("unit change keeps results", d.Rho is not null && d.HasError == false);

Console.WriteLine("\n== ViewModel: distribution parameters in the side's unit ==");
var u1 = new MainViewModel { SelectedModel = QueueModelType.GG1 };
u1.Service.SelectedType = DistributionType.Uniform; // a/b default 0.1/0.3 min
var u2 = new MainViewModel { SelectedModel = QueueModelType.GG1 };
u2.Service.CountText = "300"; u2.Service.RateUnit = TimeUnit.Hours;
u2.Service.SelectedType = DistributionType.Uniform;
u2.Service.UniformAText = (0.1 / 60).ToString(System.Globalization.CultureInfo.InvariantCulture);
u2.Service.UniformBText = (0.3 / 60).ToString(System.Globalization.CultureInfo.InvariantCulture);
u1.CalculateCommand.Execute(null);
u2.CalculateCommand.Execute(null);
Check("Uniform in hr gives same Cₛ²", u2.CsSquared ?? double.NaN, u1.CsSquared ?? double.NaN, 1e-9);
Check("Uniform in hr gives same Lq", u2.Lq ?? double.NaN, u1.Lq ?? double.NaN, 1e-9);

u1.SelectedModel = QueueModelType.MM1;
Assert("M/M/1 locks service back to exponential", !u1.Service.IsEditable && u1.Service.SelectedType == DistributionType.PoissonExponential);
Assert("M/M/1 locks arrivals", !u1.Arrival.IsEditable);

Console.WriteLine(failures == 0 ? "\nAll checks passed." : $"\n{failures} check(s) FAILED.");
return failures == 0 ? 0 : 1;
