using Npgsql;

namespace DealershipApi;

public class CarRepository(IConfiguration config)
{
    private readonly string _cs = config.GetConnectionString("DefaultConnection")!;
    private const string Fields = "id, firm, model, year, power, color, price, dealer_id";

    public List<Car> GetAll()
    {
        using var connection = new NpgsqlConnection(_cs);
        connection.Open();
        using var command = new NpgsqlCommand($"SELECT {Fields} FROM cars ORDER BY id", connection);
        using var reader = command.ExecuteReader();
        var cars = new List<Car>();
        while (reader.Read()) cars.Add(Map(reader));
        return cars;
    }

    public Car? GetById(long id)
    {
        using var connection = new NpgsqlConnection(_cs);
        connection.Open();
        using var command = new NpgsqlCommand($"SELECT {Fields} FROM cars WHERE id = @id", connection);
        command.Parameters.AddWithValue("id", id);
        using var reader = command.ExecuteReader();
        return reader.Read() ? Map(reader) : null;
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
        using var connection = new NpgsqlConnection(_cs);
        connection.Open();
        using var command = new NpgsqlCommand($"SELECT {Fields} FROM dealers ORDER BY id", connection);
        using var reader = command.ExecuteReader();
        var dealers = new List<Dealer>();
        while (reader.Read()) dealers.Add(Map(reader));
        return dealers;
    }

    public Dealer? GetById(long id)
    {
        using var connection = new NpgsqlConnection(_cs);
        connection.Open();
        using var command = new NpgsqlCommand($"SELECT {Fields} FROM dealers WHERE id = @id", connection);
        command.Parameters.AddWithValue("id", id);
        using var reader = command.ExecuteReader();
        return reader.Read() ? Map(reader) : null;
    }

    private static Dealer Map(NpgsqlDataReader r) => new(
        r.GetInt64(0), r.GetString(1), r.GetString(2),
        r.GetString(3), r.GetString(4), r.GetDecimal(5));
}
