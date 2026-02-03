using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

Console.OutputEncoding = Encoding.UTF8;
Console.Title = "SQL Query Assistant - Chat";

var httpClient = new HttpClient
{
    BaseAddress = new Uri("http://localhost:7207/"),
    Timeout = TimeSpan.FromMinutes(5)
};

Console.ForegroundColor = ConsoleColor.Cyan;
Console.WriteLine("╔════════════════════════════════════════════════════════════╗");
Console.WriteLine("║          SQL Query Assistant - Chat Interface              ║");
Console.WriteLine("║  Ask questions about your database in natural language     ║");
Console.WriteLine("║  Type 'exit' to quit, 'clear' to clear screen              ║");
Console.WriteLine("╚════════════════════════════════════════════════════════════╝");
Console.ResetColor();
Console.WriteLine();

while (true)
{
    Console.ForegroundColor = ConsoleColor.Green;
    Console.Write("You: ");
    Console.ResetColor();

    var userInput = Console.ReadLine()?.Trim();

    if (string.IsNullOrWhiteSpace(userInput))
        continue;

    if (userInput.Equals("exit", StringComparison.OrdinalIgnoreCase))
    {
        Console.WriteLine("Goodbye!");
        break;
    }

    if (userInput.Equals("clear", StringComparison.OrdinalIgnoreCase))
    {
        Console.Clear();
        continue;
    }

    try
    {
        Console.ForegroundColor = ConsoleColor.DarkGray;
        Console.WriteLine("Thinking...");
        Console.ResetColor();

        var request = new { Query = userInput };
        var response = await httpClient.PostAsJsonAsync("api/query-assistant", request);

        if (response.IsSuccessStatusCode)
        {
            var result = await response.Content.ReadFromJsonAsync<QueryResponse>();

            Console.ForegroundColor = ConsoleColor.Yellow;
            Console.WriteLine("\nAssistant:");
            Console.ResetColor();
            Console.WriteLine(result?.Analysis ?? "No analysis available.");
            Console.WriteLine();

            // Show row count as a subtle hint
            if (result?.RowCount > 0)
            {
                Console.ForegroundColor = ConsoleColor.DarkGray;
                Console.WriteLine($"[Based on {result.RowCount} records]");
                Console.ResetColor();
            }
        }
        else
        {
            var error = await response.Content.ReadAsStringAsync();
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Error: {error}");
            Console.ResetColor();
        }
    }
    catch (HttpRequestException)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("Error: Cannot connect to the API. Make sure the Azure Function is running.");
        Console.ResetColor();
    }
    catch (TaskCanceledException)
    {
        Console.ForegroundColor = ConsoleColor.Red;
        Console.WriteLine("Error: Request timed out. The query might be taking too long.");
        Console.ResetColor();
    }

    Console.WriteLine();
}

public class QueryResponse
{
    public string? Query { get; set; }
    public string? Analysis { get; set; }
    public string? GeneratedSql { get; set; }
    public int RowCount { get; set; }
}