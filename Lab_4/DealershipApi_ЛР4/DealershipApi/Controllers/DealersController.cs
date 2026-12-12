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

    [HttpPost]
    public ActionResult<Dealer> Create(Dealer dealer)
    {
        long id = repository.Create(dealer);
        return CreatedAtAction(nameof(GetById), new { id }, repository.GetById(id));
    }

    [HttpPut("{id}")]
    public IActionResult Update(long id, Dealer dealer)
    {
        if (id != dealer.Id) return BadRequest("ID в адресе и JSON должен совпадать.");
        return repository.Update(id, dealer) ? NoContent() : NotFound();
    }

    [HttpDelete("{id}")]
    public IActionResult Delete(long id) =>
        repository.Delete(id) ? NoContent() : NotFound();
}
