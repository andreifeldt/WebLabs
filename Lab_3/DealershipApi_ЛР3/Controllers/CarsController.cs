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
}
