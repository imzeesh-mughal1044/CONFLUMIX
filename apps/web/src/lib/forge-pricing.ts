// Presentation/early feedback only. The API remains authoritative and binds prices as decimal.
export const forgeMoney = new Intl.NumberFormat("en-PK", {
  style: "currency", currency: "PKR", minimumFractionDigits: 0, maximumFractionDigits: 2,
});
const maximum = 999999999999.99;
export function validForgeAmount(value: string | number | null | undefined) {
  const text = String(value ?? "").trim();
  const amount = Number(text);
  return /^(?:\d+(?:\.\d{1,2})?|\.\d{1,2})$/.test(text) && Number.isFinite(amount) && amount > 0 && amount <= maximum;
}
export function proposalPricingError(mode: "offered" | "range", offered: number | undefined, minimum: string, preferred: string, maximum: string): string | null {
  if (mode === "offered") return validForgeAmount(offered) ? null : "The offered price is unavailable. Refresh the task before submitting.";
  if (![minimum, preferred, maximum].every(validForgeAmount)) return "Enter positive minimum, preferred and maximum prices with at most two decimal places.";
  if (Number(minimum) > Number(maximum)) return "Minimum price must not exceed maximum price.";
  if (Number(preferred) < Number(minimum) || Number(preferred) > Number(maximum)) return "Preferred price must lie within your minimum and maximum prices.";
  return null;
}
export function finalPricingError(mode: string, minimum: number | null, maximum: number | null, input: string): string | null {
  if (!input.trim() && mode === "offered") return null; // Existing unchanged-price agreement; API revalidates it.
  if (!validForgeAmount(input)) return "Enter a positive final price with at most two decimal places.";
  if (mode === "range" && (!validForgeAmount(minimum) || !validForgeAmount(maximum) || Number(input) < minimum! || Number(input) > maximum!))
    return "The final price must be within the solver's submitted minimum and maximum prices.";
  return null;
}
