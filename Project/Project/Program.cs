using System;
using System.IO;
using System.Net.Http;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

class Employee
{
    public string Name { get; set; }
    public double HoursWorked { get; set; }
}

class Program
{
    static async Task Main()
    {
        try
        {
            string url = "https://rc-vault-fap-live-1.azurewebsites.net/api/gettimeentries?code=vO17RnE8vuzXzPJo5eaLLjXjmRW07law99QTD90zat9FfOQJKKUcgQ==";
            using HttpClient client = new HttpClient();
            string jsonResponse = await client.GetStringAsync(url);

            JArray records = JArray.Parse(jsonResponse);

            var employees = records
                .Where(r => r["EmployeeName"] != null && !string.IsNullOrWhiteSpace((string)r["EmployeeName"])
                            && r["StarTimeUtc"] != null && r["EndTimeUtc"] != null)
                .GroupBy(r => (string)r["EmployeeName"])
                .Select(g => new Employee
                {
                    Name = g.Key,
                    HoursWorked = g.Sum(r =>
                    {
                        string fmt = "MM/dd/yyyy HH:mm:ss";
                        DateTime start = DateTime.ParseExact((string)r["StarTimeUtc"], fmt, System.Globalization.CultureInfo.InvariantCulture);
                        DateTime end = DateTime.ParseExact((string)r["EndTimeUtc"], fmt, System.Globalization.CultureInfo.InvariantCulture);
                        return (end - start).TotalHours;
                    })
                })
                .OrderByDescending(e => e.HoursWorked)
                .ToList();

            string html = BuildHtml(employees);
            string path = Path.Combine(Directory.GetCurrentDirectory(), "EmployeeWorkHours.html");
            File.WriteAllText(path, html);

            Console.WriteLine("Report generated: " + path);

            System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = path,
                UseShellExecute = true
            });
        }
        catch (HttpRequestException e)
        {
            Console.WriteLine("HTTP Error: " + e.Message);
        }
        catch (Exception e)
        {
            Console.WriteLine("Error: " + e.Message);
        }
    }

    static string BuildHtml(List<Employee> list)
    {
        string html = @"
<!DOCTYPE html>
<html>
<head>
<meta charset='UTF-8'>
<title>Employee Hours</title>
<style>
body { font-family: Arial; margin: 20px; }
h2 { text-align: center; }
table { border-collapse: collapse; width: 70%; margin: auto; }
th, td { border: 1px solid #ccc; padding: 8px; text-align: center; }
th { background-color: #0078D7; color: white; }
tr:nth-child(even) { background-color: #f2f2f2; }
.low-hours { background-color: #ffcccc; }
</style>
</head>
<body>
<h2>Employee Work Hours Report</h2>
<table>
<tr><th>Name</th><th>Total Hours</th></tr>";

        foreach (var emp in list)
        {
            string cls = emp.HoursWorked < 100 ? " class='low-hours'" : "";
            html += $"<tr{cls}><td>{emp.Name}</td><td>{emp.HoursWorked:F2}</td></tr>";
        }

        html += "</table></body></html>";
        return html;
    }
}
