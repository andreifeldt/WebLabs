-- Выполнить в базе carsdb. Эту же таблицу приложение создаёт автоматически.
CREATE TABLE IF NOT EXISTS cars (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    firm VARCHAR(100) NOT NULL,
    model VARCHAR(100) NOT NULL,
    year INTEGER NOT NULL CHECK (year BETWEEN 1886 AND 2100),
    power INTEGER NOT NULL CHECK (power > 0),
    color VARCHAR(50) NOT NULL,
    price NUMERIC(14, 2) NOT NULL CHECK (price >= 0)
);
