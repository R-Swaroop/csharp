using System;

namespace DesignPatternsPractice
{
    public class TaxCalculator
    {
        public decimal CalculateTax(decimal amount, string countryCode)
        {
            // BAD: Violates Open/Closed Principle
            switch (countryCode.ToUpper())
            {
                case "US":
                    return amount * 0.10m;
                case "UK":
                    return amount * 0.20m;
                case "IN":
                    return amount * 0.18m;
                default:
                    throw new ArgumentException("Unsupported country code");
            }
        }
    }
}
