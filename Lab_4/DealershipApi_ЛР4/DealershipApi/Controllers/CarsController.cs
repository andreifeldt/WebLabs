using Microsoft.AspNetCore.Mvc;

namespace DealershipApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CarsController(CarRepository repository) : ControllerBase
{
    [HttpGet]
    public ActionResult<IEnumerable<Car>> GetAll() => Ok(repository.GetAll());

    [HttpGet("{id}")]
    public ActionResult<Car> GetById(long id)
    {
        var car = repository.GetById(id);
        return car is null ? NotFound() : Ok(car);
    }

    [HttpPost]
    public ActionResult<Car> Create(Car car)
    {
        long id = repository.Create(car);
        return CreatedAtAction(nameof(GetById), new { id }, repository.GetById(id));
    }

    [HttpPut("{id}")]
    public IActionResult Update(long id, Car car)
    {
        if (id != car.Id) return BadRequest("ID в адресе и JSON должен совпадать.");
        return repository.Update(id, car) ? NoContent() : NotFound();
    }

    [HttpDelete("{id}")]
    public IActionResult Delete(long id) =>
        repository.Delete(id) ? NoContent() : NotFound();
}
