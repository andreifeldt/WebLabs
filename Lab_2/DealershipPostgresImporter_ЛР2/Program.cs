using System.Text;
using System.Text.Json;
using Npgsql;

namespace DealershipPostgresImporter;

public class Car
{
    public string Firm { get; set; } = "";
    public string Model { get; set; } = "";
    public int Year { get; set; }
    public int Power { get; set; }
    public string Color { get; set; } = "";
    public decimal Price { get; set; }
}

public class CarsRoot
{
    public List<Car> Cars { get; set; } = new();
}

public class Dealer
{
    public string Name { get; set; } = "";
    public string City { get; set; } = "";
    public string Address { get; set; } = "";
    public string Area { get; set; } = "";
    public decimal Rating { get; set; }
}

class Program
{
    static void Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        try
        {
            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            // Читаем оба JSON-файла.
            var carsData = JsonSerializer.Deserialize<CarsRoot>(
                File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "cars.json")), options);
            var dealers = JsonSerializer.Deserialize<List<Dealer>>(
                File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "dealers.json")), options);

            if (carsData?.Cars == null || dealers == null || dealers.Count == 0)
            {
                Console.WriteLine("Ошибка чтения JSON-файлов.");
                return;
            }

            List<Car> cars = carsData.Cars;
            Console.WriteLine($"Автомобилей в JSON: {cars.Count}");
            Console.WriteLine($"Дилеров в JSON: {dealers.Count}");

            if (args.Contains("--validate-only"))
            {
                Console.WriteLine("Проверка JSON выполнена успешно.");
                return;
            }

            Console.Write("Введите пароль PostgreSQL: ");
            string password = Console.ReadLine() ?? "";

            var connectionBuilder = new NpgsqlConnectionStringBuilder
            {
                Host = "localhost",
                Port = 5432,
                Database = "carsdb",
                Username = "postgres",
                Password = password
            };

            using var connection = new NpgsqlConnection(connectionBuilder.ConnectionString);
            connection.Open();
            using var transaction = connection.BeginTransaction();

            // Если автомобилей ещё нет, загружаем их из cars.json.
            long carsCount;
            using (var command = new NpgsqlCommand(
                       "SELECT COUNT(*) FROM cars", connection, transaction))
            {
                carsCount = (long)command.ExecuteScalar()!;
            }

            if (carsCount == 0)
            {
                foreach (var car in cars)
                {
                    const string sql = """
                        INSERT INTO cars (firm, model, year, power, color, price)
                        VALUES (@firm, @model, @year, @power, @color, @price)
                        """;

                    using var command = new NpgsqlCommand(sql, connection, transaction);
                    command.Parameters.AddWithValue("firm", car.Firm);
                    command.Parameters.AddWithValue("model", car.Model);
                    command.Parameters.AddWithValue("year", car.Year);
                    command.Parameters.AddWithValue("power", car.Power);
                    command.Parameters.AddWithValue("color", car.Color);
                    command.Parameters.AddWithValue("price", car.Price);
                    command.ExecuteNonQuery();
                }

                Console.WriteLine($"Добавлено автомобилей: {cars.Count}");
            }

            // Удаляем старые связи и дилеров, чтобы не было дублей.
            const string clearSql = """
                UPDATE cars SET dealer_id = NULL;
                DELETE FROM dealers;
                SELECT setval(pg_get_serial_sequence('dealers', 'id'), 1, false);
                """;

            using (var command = new NpgsqlCommand(clearSql, connection, transaction))
            {
                command.ExecuteNonQuery();
            }

            // Добавляем дилеров и сохраняем их идентификаторы.
            var dealerIds = new List<long>();
            foreach (var dealer in dealers)
            {
                const string sql = """
                    INSERT INTO dealers (name, city, address, area, rating)
                    VALUES (@name, @city, @address, @area, @rating)
                    RETURNING id
                    """;

                using var command = new NpgsqlCommand(sql, connection, transaction);
                command.Parameters.AddWithValue("name", dealer.Name);
                command.Parameters.AddWithValue("city", dealer.City);
                command.Parameters.AddWithValue("address", dealer.Address);
                command.Parameters.AddWithValue("area", dealer.Area);
                command.Parameters.AddWithValue("rating", dealer.Rating);
                dealerIds.Add((long)command.ExecuteScalar()!);
            }

            // Получаем идентификаторы автомобилей.
            var carIds = new List<long>();
            using (var command = new NpgsqlCommand(
                       "SELECT id FROM cars ORDER BY id", connection, transaction))
            using (var reader = command.ExecuteReader())
            {
                while (reader.Read())
                {
                    carIds.Add(reader.GetInt64(0));
                }
            }

            // Назначаем каждому автомобилю случайного дилера.
            var random = new Random();
            foreach (long carId in carIds)
            {
                long dealerId = dealerIds[random.Next(dealerIds.Count)];

                using var command = new NpgsqlCommand(
                    "UPDATE cars SET dealer_id = @dealerId WHERE id = @carId",
                    connection, transaction);
                command.Parameters.AddWithValue("dealerId", dealerId);
                command.Parameters.AddWithValue("carId", carId);
                command.ExecuteNonQuery();
            }

            transaction.Commit();
            Console.WriteLine("Импорт и связывание завершены успешно!");
            Console.WriteLine($"Автомобилей: {carIds.Count}; дилеров: {dealerIds.Count}");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Ошибка: {ex.Message}");
        }
    }
}
