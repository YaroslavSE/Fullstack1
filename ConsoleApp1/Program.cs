using Microsoft.Data.Sqlite;
using System.Text.Json;


namespace ConsoleApp1
{
    internal class Program
    {
        static async Task Main(string[] args)
        {
            InitDb();

            while (true)
            {
                Console.WriteLine("\n=== Cat Facts App ===");
                Console.WriteLine("1 — Отримати факти з API");
                Console.WriteLine("2 — Показати факти з бази");
                Console.WriteLine("0 — Вихід");
                Console.Write("Ваш вибір: ");

                string choice = Console.ReadLine();

                switch (choice)
                {
                    case "1":
                        await GetFactsMenu();
                        break;

                    case "2":
                        PrintFromDb();
                        break;

                    case "0":
                        Console.WriteLine("Завершення програми...");
                        return;

                    default:
                        Console.WriteLine("Невірний вибір!");
                        break;
                }
            }
        }

        static async Task GetFactsMenu()
        {
            Console.Write("Скільки фактів отримати? ");
            if (!int.TryParse(Console.ReadLine(), out int limit) || limit <= 0)
            {
                Console.WriteLine("Помилка: введіть коректне число!");
                return;
            }
            var facts = await GetCatFacts(limit);
            PrintFacts(facts);
            SaveToDb(facts);
            Console.WriteLine("Факти збережено в базу даних.");
        }

        static async Task<List<CatFact>> GetCatFacts(int limit=1)
        {
            string url = $"https://catfact.ninja/facts?limit={limit}";

            using HttpClient client = new HttpClient();
            var responce = await client.GetStringAsync(url);

            using JsonDocument doc = JsonDocument.Parse(responce);
            var factsArray = doc.RootElement.GetProperty("data");

            List<CatFact> catFacts = new List<CatFact>();

            foreach (var fact in factsArray.EnumerateArray())
            {
                catFacts.Add(new CatFact
                {
                    Fact = fact.GetProperty("fact").GetString(),
                    Length = fact.GetProperty("length").GetInt32()
                });
            }

            return catFacts;
        }

        static void PrintFacts(List<CatFact> facts)
        {
            Console.WriteLine(" Факти з API");

            for(int i = 0; i < facts.Count; i++)
            {
                Console.WriteLine($"{i+1}: {facts[i].Fact}");
            }
        }

        static void SaveToDb(List<CatFact> facts) {
            using var connection = new SqliteConnection("Data Source=catfacts.db");
            connection.Open();

            foreach (var fact in facts)
            {
                var cmd = connection.CreateCommand();
                cmd.CommandText = """
                    INSERT INTO CatFacts (Fact, Length)
                    VALUES ($fact, $length);
                    """;
                cmd.Parameters.AddWithValue("$fact", fact.Fact);
                cmd.Parameters.AddWithValue("$length", fact.Length);
                cmd.ExecuteNonQuery();
            }
        }
        static void PrintFromDb()
        {
            using var connection = new SqliteConnection("Data Source=catfacts.db");
            connection.Open();

            var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT Fact FROM CatFacts";

            using var reader = cmd.ExecuteReader();

            Console.WriteLine("Факти з бази");

            int i = 1;
            while (reader.Read())
            {
                Console.WriteLine($"{i++}. {reader.GetString(0)}");
            }

        }
        static void InitDb()
        {
            using var connection = new SqliteConnection("Data Source=catfacts.db");
            connection.Open();

            var cmd = connection.CreateCommand();
            cmd.CommandText = """
                CREATE TABLE IF NOT EXISTS CatFacts (
                    Id INTEGER PRIMARY KEY AUTOINCREMENT,
                    Fact TEXT,
                    Length INTEGER
                );
                """;
            cmd.ExecuteNonQuery();
        }
    }
}
