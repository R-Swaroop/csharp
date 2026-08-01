using System;
using System.IO;

namespace SolidPractice
{
    // Violates SRP: Generates data, formats it, AND saves it.
    // Violates OCP: Adding a new report type requires modifying this class (the switch statement).
    // Violates DIP: Depends on concrete File.WriteAllText instead of abstractions.
    public class ReportGenerator
    {
        public void GenerateAndSaveReport(string reportType, string data)
        {
            string formattedReport = "";

            // Format data based on type
            if (reportType == "PDF")
            {
                formattedReport = $"--- PDF REPORT ---\n{data}\n------------------";
            }
            else if (reportType == "EXCEL")
            {
                formattedReport = $"Row1,Row2\n{data}";
            }
            else
            {
                throw new Exception("Unknown report type");
            }

            // Save to file
            Console.WriteLine("Saving report to disk...");
            File.WriteAllText("report.txt", formattedReport);
            Console.WriteLine("Report saved successfully.");
        }
    }
}
