using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Application.DTOs;
using SmartPOS.Application.Services;

namespace SmartPOS.Api.Controllers;

[ApiController]
[Route("api/stores")]
[Authorize(Roles = "Admin,Manager")]
public sealed class StoresController(StoreService stores) : ControllerBase
{
    [HttpGet]
    public IActionResult GetAll() => Ok(stores.GetStores());

    [HttpGet("{id:int}")]
    public IActionResult Get(int id)
    {
        var store = stores.GetStore(id);
        return store is null ? NotFound() : Ok(store);
    }

    [HttpPost]
    public IActionResult Create(StoreRequest request)
    {
        var store = stores.Create(request);
        return store is null ? BadRequest(new { message = "Store name is required" }) : CreatedAtAction(nameof(Get), new { id = store.Id }, store);
    }

    [HttpPut("{id:int}")]
    public IActionResult Update(int id, StoreRequest request)
    {
        var store = stores.Update(id, request);
        return store is null ? BadRequest(new { message = "Invalid store or store not found" }) : Ok(store);
    }

    [HttpPost("{id:int}/employees")]
    public IActionResult AssignEmployee(int id, AssignEmployeeRequest request)
        => stores.AssignEmployee(id, request.UserId)
            ? Ok(new { message = "Employee assigned" })
            : BadRequest(new { message = "Store or user not found" });

    [HttpGet("{id:int}/employees")]
    public IActionResult GetEmployees(int id) => Ok(stores.GetEmployees(id));

    [HttpDelete("{id:int}/employees/{userId}")]
    public IActionResult RemoveEmployee(int id, string userId)
    {
        stores.RemoveEmployee(id, userId);
        return NoContent();
    }

    [HttpPost("{id:int}/terminals")]
    public IActionResult AddTerminal(int id, PosTerminalRequest request)
    {
        var terminal = stores.AddTerminal(id, request);
        return terminal is null ? BadRequest(new { message = "Invalid store or terminal" }) : Ok(terminal);
    }

    [HttpGet("{id:int}/terminals")]
    public IActionResult GetTerminals(int id) => Ok(stores.GetTerminals(id));

    [HttpGet("{id:int}/sales-report")]
    public async Task<IActionResult> SalesReport(int id, [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to, CancellationToken cancellationToken)
    {
        var report = await stores.SalesReportAsync(id, from, to, cancellationToken);
        return report is null ? NotFound() : Ok(report);
    }

    [HttpGet("terminals")]
    [AllowAnonymous]
    public IActionResult AllTerminals() => Ok(stores.GetTerminals());
}
