-- Общая проверка: 63 автомобиля, 37 дилеров, 0 автомобилей без дилера.
SELECT
    (SELECT COUNT(*) FROM cars) AS total_cars,
    (SELECT COUNT(*) FROM dealers) AS total_dealers,
    (SELECT COUNT(*) FROM cars WHERE dealer_id IS NULL) AS cars_without_dealer;

-- Количество автомобилей у каждого дилера: связь один ко многим.
SELECT d.id, d.name, d.city, d.rating, COUNT(c.id) AS cars_count
FROM dealers AS d
LEFT JOIN cars AS c ON c.dealer_id = d.id
GROUP BY d.id, d.name, d.city, d.rating
ORDER BY d.id;

-- Список автомобилей с назначенными дилерами.
SELECT c.id AS car_id, c.firm, c.model, c.year,
       d.id AS dealer_id, d.name AS dealer_name, d.city AS dealer_city
FROM cars AS c
JOIN dealers AS d ON d.id = c.dealer_id
ORDER BY c.id;
