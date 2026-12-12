-- Выполнить в базе carsdb. Таблица cars уже создана в ЛР1.
CREATE TABLE IF NOT EXISTS dealers (
    id BIGINT GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
    name VARCHAR(150) NOT NULL,
    city VARCHAR(100) NOT NULL,
    address VARCHAR(200) NOT NULL,
    area VARCHAR(100) NOT NULL,
    rating NUMERIC(2, 1) NOT NULL CHECK (rating BETWEEN 0 AND 5)
);

ALTER TABLE cars
    ADD COLUMN IF NOT EXISTS dealer_id BIGINT;

DO $do$
BEGIN
    IF NOT EXISTS (
        SELECT 1
        FROM pg_constraint
        WHERE conname = 'fk_cars_dealer'
          AND conrelid = 'public.cars'::regclass
    ) THEN
        ALTER TABLE cars
            ADD CONSTRAINT fk_cars_dealer
            FOREIGN KEY (dealer_id)
            REFERENCES dealers(id)
            ON DELETE SET NULL;
    END IF;
END
$do$;
