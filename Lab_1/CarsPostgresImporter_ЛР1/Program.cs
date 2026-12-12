using System.Text;
using System.Text.Json;
using Npgsql;
using NpgsqlTypes;

namespace CarsPostgresImporter;

public sealed class Car
{
    public string Firm { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public int Year { get; set; }
    public int Power { get; set; }
    public string Color { get; set; } = string.Empty;
    public decimal Price { get; set; }
}

public sealed class CarsRoot
{
    public List<Car> Cars { get; set; } = [];
}

internal static class Program
{
    private const string CreateTableSql = """
        CREATE TABLE IF NOT EXISTS cars (
            id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
            firm VARCHAR(100) NOT NULL,
            model VARCHAR(100) NOT NULL,
            year INTEGER NOT NULL CHECK (year BETWEEN 1886 AND 2100),
            power INTEGER NOT NULL CHECK (power > 0),
            color VARCHAR(50) NOT NULL,
            price NUMERIC(14, 2) NOT NULL CHECK (price >= 0)
        );
        """;

    private const string InsertSql = """
        INSERT INTO cars (firm, model, year, power, color, price)
        VALUES (@firm, @model, @year, @power, @color, @price);
        """;

    public static async Task Main(string[] args)
    {
        Console.OutputEncoding = Encoding.UTF8;

        try
        {
            await RunAsync(args);
        }
        catch (Exception exception) when (
            exception is IOException
                or UnauthorizedAccessException
                or JsonException
                or NpgsqlException)
        {
            Console.Error.WriteLine($"Ошибка: {exception.Message}");
            Environment.ExitCode = 1;
        }
    }

    private static async Task RunAsync(string[] args)
    {
        bool validateOnly = args.Contains("--validate-only");
        string? fileArgument = args.FirstOrDefault(arg => arg != "--validate-only");
        string jsonPath = fileArgument is not null
            ? Path.GetFullPath(fileArgument)
            : Path.Combine(AppContext.BaseDirectory, "cars.json");

        if (!File.Exists(jsonPath))
        {
            throw new FileNotFoundException("Файл cars.json не найден.", jsonPath);
        }

        Console.WriteLine($"Чтение файла: {jsonPath}");
        string json = await File.ReadAllTextAsync(jsonPath, Encoding.UTF8);
        CarsRoot? data = JsonSerializer.Deserialize<CarsRoot>(
            json,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (data?.Cars is not { Count: > 0 } cars)
        {
            throw new JsonException("JSON не содержит автомобилей для импорта.");
        }

        ValidateCars(cars);
        Console.WriteLine($"Десериализовано автомобилей: {cars.Count}");

        if (validateOnly)
        {
            Console.WriteLine("Проверка JSON завершена успешно. Подключение к базе не выполнялось.");
            return;
        }

        NpgsqlConnectionStringBuilder connectionBuilder = new()
        {
            Host = Environment.GetEnvironmentVariable("PGHOST") ?? "localhost",
            Port = int.TryParse(Environment.GetEnvironmentVariable("PGPORT"), out int port)
                ? port
                : 5432,
            Database = Environment.GetEnvironmentVariable("PGDATABASE") ?? "carsdb",
            Username = Environment.GetEnvironmentVariable("PGUSER") ?? "postgres",
            Password = Environment.GetEnvironmentVariable("PGPASSWORD")
                ?? ReadPassword("Введите пароль пользователя PostgreSQL: "),
            Timeout = 15
        };

        await using NpgsqlConnection connection = new(connectionBuilder.ConnectionString);
        await connection.OpenAsync();
        Console.WriteLine(
            $"Подключено к PostgreSQL: {connectionBuilder.Host}:{connectionBuilder.Port}/{connectionBuilder.Database}");

        await using (NpgsqlCommand createTableCommand = new(CreateTableSql, connection))
        {
            await createTableCommand.ExecuteNonQueryAsync();
        }

        await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync();

        await using (NpgsqlCommand clearCommand = new(
                         "TRUNCATE TABLE cars RESTART IDENTITY;", connection, transaction))
        {
            await clearCommand.ExecuteNonQueryAsync();
        }

        await using (NpgsqlCommand insertCommand = new(InsertSql, connection, transaction))
        {
            insertCommand.Parameters.Add("firm", NpgsqlDbType.Varchar);
            insertCommand.Parameters.Add("model", NpgsqlDbType.Varchar);
            insertCommand.Parameters.Add("year", NpgsqlDbType.Integer);
            insertCommand.Parameters.Add("power", NpgsqlDbType.Integer);
            insertCommand.Parameters.Add("color", NpgsqlDbType.Varchar);
            insertCommand.Parameters.Add("price", NpgsqlDbType.Numeric);
            await insertCommand.PrepareAsync();

            foreach (Car car in cars)
            {
                insertCommand.Parameters["firm"].Value = car.Firm;
                insertCommand.Parameters["model"].Value = car.Model;
                insertCommand.Parameters["year"].Value = car.Year;
                insertCommand.Parameters["power"].Value = car.Power;
                insertCommand.Parameters["color"].Value = car.Color;
                insertCommand.Parameters["price"].Value = car.Price;
                await insertCommand.ExecuteNonQueryAsync();
            }
        }

        await transaction.CommitAsync();

        await using NpgsqlCommand statisticsCommand = new(
            "SELECT COUNT(*), MIN(id), MAX(id) FROM cars;", connection);
        await using NpgsqlDataReader statisticsReader = await statisticsCommand.ExecuteReaderAsync();
        await statisticsReader.ReadAsync();
        long count = statisticsReader.GetInt64(0);
        long firstId = statisticsReader.GetInt64(1);
        long lastId = statisticsReader.GetInt64(2);
        await statisticsReader.CloseAsync();

        Console.WriteLine("Импорт успешно завершён.");
        Console.WriteLine($"Загружено записей: {count}; диапазон ID: {firstId}–{lastId}.");
        Console.WriteLine("Первые пять записей:");

        await using NpgsqlCommand previewCommand = new(
            "SELECT id, firm, model, year, power, color, price FROM cars ORDER BY id LIMIT 5;",
            connection);
        await using NpgsqlDataReader previewReader = await previewCommand.ExecuteReaderAsync();
        while (await previewReader.ReadAsync())
        {
            Console.WriteLine(
                $"{previewReader.GetInt64(0),2} | {previewReader.GetString(1),-14} | " +
                $"{previewReader.GetString(2),-12} | {previewReader.GetInt32(3)} | " +
                $"{previewReader.GetInt32(4),4} л.с. | {previewReader.GetString(5),-6} | " +
                $"{previewReader.GetDecimal(6),10:N2}");
        }
    }

    private static void ValidateCars(IEnumerable<Car> cars)
    {
        int index = 0;
        foreach (Car car in cars)
        {
            index++;
            if (string.IsNullOrWhiteSpace(car.Firm)
                || string.IsNullOrWhiteSpace(car.Model)
                || string.IsNullOrWhiteSpace(car.Color)
                || car.Year is < 1886 or > 2100
                || car.Power <= 0
                || car.Price < 0)
            {
                throw new JsonException($"Некорректные данные автомобиля №{index}.");
            }
        }
    }

    private static string ReadPassword(string prompt)
    {
        Console.Write(prompt);
        StringBuilder password = new();

        while (true)
        {
            ConsoleKeyInfo key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return password.ToString();
            }

            if (key.Key == ConsoleKey.Backspace)
            {
                if (password.Length > 0)
                {
                    password.Length--;
                    Console.Write("\b \b");
                }

                continue;
            }

            if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
                Console.Write('*');
            }
        }
    }
}
