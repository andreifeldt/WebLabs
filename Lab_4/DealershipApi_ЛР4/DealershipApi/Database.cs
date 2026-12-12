using Npgsql;

namespace DealershipApi;

public class CarRepository(IConfiguration config)
{
    private readonly string _cs = config.GetConnectionString("DefaultConnection")!;
    private const string Fields = "id, firm, model, year, power, color, price, dealer_id";

    public List<Car> GetAll()
    {
        using var connection = Open();
        using var command = new NpgsqlCommand($"SELECT {Fields} FROM cars ORDER BY id", connection);
        using var reader = command.ExecuteReader();
        var cars = new List<Car>();
        while (reader.Read()) cars.Add(Map(reader));
        return cars;
    }

    public Car? GetById(long id)
    {
        using var connection = Open();
        using var command = new NpgsqlCommand($"SELECT {Fields} FROM cars WHERE id = @id", connection);
        command.Parameters.AddWithValue("id", id);
        using var reader = command.ExecuteReader();
        return reader.Read() ? Map(reader) : null;
    }

    public long Create(Car car)
    {
        using var connection = Open();
        const string sql = """
            INSERT INTO cars (firm, model, year, power, color, price, dealer_id)
            VALUES (@firm, @model, @year, @power, @color, @price, @dealer_id)
            RETURNING id
            """;
        using var command = new NpgsqlCommand(sql, connection);
        AddParameters(command, car);
        return (long)command.ExecuteScalar()!;
    }

    public bool Update(long id, Car car)
    {
        using var connection = Open();
        const string sql = """
            UPDATE cars SET firm = @firm, model = @model, year = @year,
                power = @power, color = @color, price = @price, dealer_id = @dealer_id
            WHERE id = @id
            """;
        using var command = new NpgsqlCommand(sql, connection);
        AddParameters(command, car);
        command.Parameters.AddWithValue("id", id);
        return command.ExecuteNonQuery() == 1;
    }

    public bool Delete(long id)
    {
        using var connection = Open();
        using var command = new NpgsqlCommand("DELETE FROM cars WHERE id = @id", connection);
        command.Parameters.AddWithValue("id", id);
        return command.ExecuteNonQuery() == 1;
    }

    private NpgsqlConnection Open()
    {
        var connection = new NpgsqlConnection(_cs);
        connection.Open();
        return connection;
    }

    private static void AddParameters(NpgsqlCommand command, Car car)
    {
        command.Parameters.AddWithValue("firm", car.Firm);
        command.Parameters.AddWithValue("model", car.Model);
        command.Parameters.AddWithValue("year", car.Year);
        command.Parameters.AddWithValue("power", car.Power);
        command.Parameters.AddWithValue("color", car.Color);
        command.Parameters.AddWithValue("price", car.Price);
        command.Parameters.AddWithValue("dealer_id", (object?)car.DealerId ?? DBNull.Value);
    }

    private static Car Map(NpgsqlDataReader r) => new(
        r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetInt32(3),
        r.GetInt32(4), r.GetString(5), r.GetDecimal(6),
        r.IsDBNull(7) ? null : r.GetInt64(7));
}

public class DealerRepository(IConfiguration config)
{
    private readonly string _cs = config.GetConnectionString("DefaultConnection")!;
    private const string Fields = "id, name, city, address, area, rating";

    public List<Dealer> GetAll()
    {
        using var connection = Open();
        using var command = new NpgsqlCommand($"SELECT {Fields} FROM dealers ORDER BY id", connection);
        using var reader = command.ExecuteReader();
        var dealers = new List<Dealer>();
        while (reader.Read()) dealers.Add(Map(reader));
        return dealers;
    }

    public Dealer? GetById(long id)
    {
        using var connection = Open();
        using var command = new NpgsqlCommand($"SELECT {Fields} FROM dealers WHERE id = @id", connection);
        command.Parameters.AddWithValue("id", id);
        using var reader = command.ExecuteReader();
        return reader.Read() ? Map(reader) : null;
    }

    public long Create(Dealer dealer)
    {
        using var connection = Open();
        const string sql = """
            INSERT INTO dealers (name, city, address, area, rating)
            VALUES (@name, @city, @address, @area, @rating)
            RETURNING id
            """;
        using var command = new NpgsqlCommand(sql, connection);
        AddParameters(command, dealer);
        return (long)command.ExecuteScalar()!;
    }

    public bool Update(long id, Dealer dealer)
    {
        using var connection = Open();
        const string sql = """
            UPDATE dealers SET name = @name, city = @city,
                address = @address, area = @area, rating = @rating
            WHERE id = @id
            """;
        using var command = new NpgsqlCommand(sql, connection);
        AddParameters(command, dealer);
        command.Parameters.AddWithValue("id", id);
        return command.ExecuteNonQuery() == 1;
    }

    public bool Delete(long id)
    {
        using var connection = Open();
        using var command = new NpgsqlCommand("DELETE FROM dealers WHERE id = @id", connection);
        command.Parameters.AddWithValue("id", id);
        return command.ExecuteNonQuery() == 1;
    }

    private NpgsqlConnection Open()
    {
        var connection = new NpgsqlConnection(_cs);
        connection.Open();
        return connection;
    }

    private static void AddParameters(NpgsqlCommand command, Dealer dealer)
    {
        command.Parameters.AddWithValue("name", dealer.Name);
        command.Parameters.AddWithValue("city", dealer.City);
        command.Parameters.AddWithValue("address", dealer.Address);
        command.Parameters.AddWithValue("area", dealer.Area);
        command.Parameters.AddWithValue("rating", dealer.Rating);
    }

    private static Dealer Map(NpgsqlDataReader r) => new(
        r.GetInt64(0), r.GetString(1), r.GetString(2),
        r.GetString(3), r.GetString(4), r.GetDecimal(5));
}
