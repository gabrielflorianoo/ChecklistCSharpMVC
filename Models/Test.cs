// filepath: c:\Users\Gabriel\Documents\1 - Projetos\ChecklistCSharp\Models\Test.cs
using System.Net;

namespace ChecklistCSharp.Models
{
    public class TestResult
    {
        public string TestName { get; set; } = string.Empty;
        public bool Passed { get; set; }
        public int StatusCode { get; set; }
        public object? Data { get; set; }
    }

    public class TestSummary
    {
        public string Summary { get; set; } = string.Empty;
        public int TotalTests { get; set; }
        public int Passed { get; set; }
        public int Failed { get; set; }
        public List<object> Details { get; set; } = [];
    }
}
