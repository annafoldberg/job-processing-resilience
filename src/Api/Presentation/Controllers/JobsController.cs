using Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace Api.Controllers;

[ApiController]
[Route("[controller]")]
public class JobsController : ControllerBase
{
    private readonly IJobService _service;

    public JobsController(IJobService service)
    {
        _service = service;
    }

    [HttpPost]
    public async Task<IActionResult> SubmitJob(CancellationToken ct)
    {
        var jobId = await _service.SubmitJobAsync(ct);

        return Accepted(new { jobId });
    }
}