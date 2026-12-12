namespace DealershipApi;

public record Car(
    long Id,
    string Firm,
    string Model,
    int Year,
    int Power,
    string Color,
    decimal Price,
    long? DealerId);

public record Dealer(
    long Id,
    string Name,
    string City,
    string Address,
    string Area,
    decimal Rating);
