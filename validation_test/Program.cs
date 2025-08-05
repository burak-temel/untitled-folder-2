using System;
using System.Text.RegularExpressions;

// Test script to verify the new regex patterns work with international characters
// Original regex that was failing
var oldRegex = new Regex(@"^[a-zA-Z\s\-'\.]+$");

// New Unicode-friendly regex
var newRegex = new Regex(@"^[\p{L}\p{M}\s\-'\.]+$");

// Test cases
var testCities = new[] {
    "İstanbul",      // Turkish - İ character (correct Turkish spelling)
    "Istanbul",      // English spelling
    "Paris",         // French
    "München",       // German - ü character
    "São Paulo",     // Portuguese - ã, ã characters
    "New York",      // English with space
    "Saint-Denis",   // French with hyphen
    "O'Connor",      // English with apostrophe
    "St. Louis",     // English with period
    "",              // Empty (should fail)
    "Test123",       // With numbers (should fail)
    "Test@City"      // With special chars (should fail)
};

Console.WriteLine("Testing validation patterns:");
Console.WriteLine("=============================");

foreach (var city in testCities)
{
    var oldResult = oldRegex.IsMatch(city);
    var newResult = newRegex.IsMatch(city);
    
    Console.WriteLine($"City: '{city}'");
    Console.WriteLine($"  Old regex: {(oldResult ? "✓ PASS" : "✗ FAIL")}");
    Console.WriteLine($"  New regex: {(newResult ? "✓ PASS" : "✗ FAIL")}");
    
    if (oldResult != newResult)
    {
        Console.WriteLine($"  → CHANGE: {(newResult ? "Now passes" : "Now fails")}");
    }
    Console.WriteLine();
}

// Specifically test both spellings
Console.WriteLine("=== ISTANBUL TEST ===");
Console.WriteLine($"'Istanbul' (English) with old regex: {(oldRegex.IsMatch("Istanbul") ? "✓ PASS" : "✗ FAIL")}");
Console.WriteLine($"'Istanbul' (English) with new regex: {(newRegex.IsMatch("Istanbul") ? "✓ PASS" : "✗ FAIL")}");
Console.WriteLine($"'İstanbul' (Turkish) with old regex: {(oldRegex.IsMatch("İstanbul") ? "✓ PASS" : "✗ FAIL")}");
Console.WriteLine($"'İstanbul' (Turkish) with new regex: {(newRegex.IsMatch("İstanbul") ? "✓ PASS" : "✗ FAIL")}");

// Test each character in both spellings
Console.WriteLine("\n=== CHARACTER-BY-CHARACTER ANALYSIS ===");
var spellings = new[] { "Istanbul", "İstanbul" };
foreach (var spelling in spellings)
{
    Console.WriteLine($"\nAnalyzing '{spelling}':");
    for (int i = 0; i < spelling.Length; i++)
    {
        var c = spelling[i];
        var isLetter = char.IsLetter(c);
        var isInOldRange = (c >= 'a' && c <= 'z') || (c >= 'A' && c <= 'Z');
        Console.WriteLine($"  '{c}' (U+{(int)c:X4}): IsLetter={isLetter}, InOldRange={isInOldRange}");
    }
}
