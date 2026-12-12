-- Проверка результата импорта в pgAdmin 4.
SELECT COUNT(*) AS total_cars, MIN(id) AS first_id, MAX(id) AS last_id
FROM cars;

SELECT id, firm, model, year, power, color, price
FROM cars
ORDER BY id;
