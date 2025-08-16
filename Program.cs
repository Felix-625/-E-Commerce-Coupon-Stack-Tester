using System;
using System.Collections.Generic;
using System.Linq;

namespace E-Commerce_Coupon_Stack_Tester;
{
    // Coupon class to handle parsing and applying discounts
    public class Coupon
{
    public string Code { get; set; }
    public string Type { get; set; } // "FIXED", "PERCENT", "SHIP"
    public double Value { get; set; }

    public Coupon(string code)
    {
        Code = code.ToUpper();
        ParseCoupon(Code);
    }

    // Parses coupon string like "10OFF", "15%", "FREESHIP"
    private void ParseCoupon(string code)
    {
        if (code.EndsWith("OFF") && double.TryParse(code.Replace("OFF", ""), out double amount))
        {
            Type = "FIXED";
            Value = amount;
        }
        else if (code.EndsWith("%") && double.TryParse(code.Replace("%", ""), out double percent))
        {
            Type = "PERCENT";
            Value = percent;
        }
        else if (code == "FREESHIP")
        {
            Type = "SHIP";
            Value = 0;
        }
        else
        {
            throw new ArgumentException($"Invalid coupon code: {code}");
        }
    }

    // Apply this coupon to the subtotal
    public double Apply(double subtotal, double shipping)
    {
        switch (Type)
        {
            case "FIXED":
                return Math.Max(0, subtotal - Value) + shipping;
            case "PERCENT":
                return (subtotal * (1 - Value / 100)) + shipping;
            case "SHIP":
                return subtotal; // Shipping removed later
            default:
                return subtotal + shipping;
        }
    }
}

public static class Program
{
    // Some stack rules: 
    // - Only one shipping coupon allowed
    // - Percentage and fixed amount coupons can combine, but only one of each
    static bool IsValidCombo(List<Coupon> stack)
    {
        bool hasShip = stack.Count(c => c.Type == "SHIP") <= 1;
        bool hasFixed = stack.Count(c => c.Type == "FIXED") <= 1;
        bool hasPercent = stack.Count(c => c.Type == "PERCENT") <= 1;

        return hasShip && hasFixed && hasPercent;
    }

    // Explore all subsets of coupons
    static double FindBestDiscount(double cartTotal, double shipping, List<Coupon> coupons, out List<Coupon> bestStack)
    {
        double bestPayable = cartTotal + shipping;
        bestStack = new List<Coupon>();

        int n = coupons.Count;
        for (int mask = 0; mask < (1 << n); mask++)
        {
            List<Coupon> subset = new List<Coupon>();
            for (int i = 0; i < n; i++)
            {
                if ((mask & (1 << i)) > 0)
                    subset.Add(coupons[i]);
            }

            if (!IsValidCombo(subset)) continue;

            double subtotal = cartTotal;
            double shipCost = shipping;

            // Apply shipping coupons first
            if (subset.Any(c => c.Type == "SHIP"))
                shipCost = 0;

            // Apply fixed and percent coupons
            foreach (var coupon in subset)
            {
                subtotal = coupon.Type switch
                {
                    "FIXED" => Math.Max(0, subtotal - coupon.Value),
                    "PERCENT" => subtotal * (1 - coupon.Value / 100),
                    _ => subtotal
                };
            }

            double payable = subtotal + shipCost;

            if (payable < bestPayable)
            {
                bestPayable = payable;
                bestStack = subset;
            }
        }

        return bestPayable;
    }

    public static void Main()
    {
        double cartTotal = 200;   // Example cart value
        double shipping = 50;     // Example shipping fee

        var coupons = new List<Coupon>
            {
                new Coupon("10OFF"),
                new Coupon("15%"),
                new Coupon("FREESHIP")
            };

        double bestPayable = FindBestDiscount(cartTotal, shipping, coupons, out List<Coupon> bestStack);

        Console.WriteLine($"Cart Total: {cartTotal}, Shipping: {shipping}");
        Console.WriteLine("Available Coupons: " + string.Join(", ", coupons.Select(c => c.Code)));
        Console.WriteLine("Best Stack: " + (bestStack.Count > 0 ? string.Join(", ", bestStack.Select(c => c.Code)) : "None"));
        Console.WriteLine($"Final Payable: {bestPayable:F2}");
    }
}
}
