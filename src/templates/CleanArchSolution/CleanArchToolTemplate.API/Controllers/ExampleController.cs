using Microsoft.AspNetCore.Mvc;

namespace CleanArchToolTemplate.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ExampleController : ControllerBase
{
    [HttpGet]
    public IActionResult Get()
    {
        return Ok("Hello world!");
    }
}
