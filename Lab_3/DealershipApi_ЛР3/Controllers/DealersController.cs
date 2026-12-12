using Microsoft.AspNetCore.Mvc;

namespace DealershipApi.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DealersController(DealerRepository repository) : ControllerBase
{
    [HttpGet]
    public ActionResult<IEnumerable<Dealer>> GetAll() => Ok(repository.GetAll());

    [HttpGet("{id}")]
    public ActionResult<Dealer> GetById(long id)
    {
        var dealer = repository.GetById(id);
        return dealer is null ? NotFound() : Ok(dealer);
    }
}
