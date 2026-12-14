namespace Conflumix.Api;

/// <summary>Decimal-only binding prices. Preference describes a solver's declared range; it never ranks solvers.</summary>
public static class ForgePricingRules
{
    public const decimal Maximum = 999999999999.99m;
    public static bool ValidAmount(decimal? value) => value is > 0 and <= Maximum && decimal.Round(value.Value, 2) == value;
    public static bool ValidRange(decimal? minimum, decimal? preferred, decimal? maximum) =>
        ValidAmount(minimum) && ValidAmount(preferred) && ValidAmount(maximum) && minimum <= preferred && preferred <= maximum;
    public static bool Eligible(decimal minimum, decimal maximum, decimal price) => ValidAmount(price) && minimum <= price && price <= maximum;
    public static bool ImmediateAgreement(string mode,decimal? offered,decimal? currentOffer,decimal? finalPrice) =>
        mode=="offered" && ValidAmount(offered) && offered==currentOffer && offered==finalPrice;
    public static decimal? Preference(decimal minimum, decimal preferred, decimal maximum, decimal price)
    {
        if (!ValidRange(minimum, preferred, maximum) || !Eligible(minimum, maximum, price)) return null;
        if (price == preferred) return 1m;
        return Math.Clamp(price < preferred ? 1m - (preferred - price) / (preferred - minimum)
            : 1m - (price - preferred) / (maximum - preferred), 0m, 1m);
    }
}
