using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Application.DTOs;
using SmartPOS.Application.Services;

namespace SmartPOS.Api.Controllers;

[ApiController]
[Route("api/hardware")]
[Authorize(Roles = "Admin,Manager")]
public sealed class HardwareController(HardwareService hardware) : ControllerBase
{
    [HttpGet]
    public IActionResult GetAll([FromQuery] int? storeId) => Ok(hardware.GetAll(storeId));

    [HttpGet("{id}")]
    public IActionResult Get(string id)
    {
        var device = hardware.Get(id);
        return device is null ? NotFound() : Ok(device);
    }

    [HttpPost]
    public IActionResult Create(HardwareDeviceRequest request)
    {
        var device = hardware.Create(request);
        return device is null
            ? BadRequest(new { message = "Name and serial number are required" })
            : CreatedAtAction(nameof(Get), new { id = device.Id }, device);
    }

    [HttpPut("{id}")]
    public IActionResult Update(string id, HardwareDeviceRequest request)
    {
        var device = hardware.Update(id, request);
        return device is null ? BadRequest(new { message = "Invalid device or device not found" }) : Ok(device);
    }

    [HttpGet("{id}/maintenance")]
    public IActionResult GetMaintenance(string id) => Ok(hardware.GetMaintenance(id));

    [HttpPost("{id}/maintenance")]
    public IActionResult AddMaintenance(string id, HardwareMaintenanceRequest request)
    {
        var maintenance = hardware.AddMaintenance(id, request);
        return maintenance is null
            ? BadRequest(new { message = "Device not found or description is required" })
            : Ok(maintenance);
    }

    [HttpGet("{id}/troubleshooting")]
    public IActionResult GetTroubleshooting(string id) => Ok(hardware.GetTroubleshooting(id));

    [HttpPost("{id}/troubleshooting")]
    public IActionResult AddTroubleshooting(string id, HardwareTroubleshootingRequest request)
    {
        var log = hardware.AddTroubleshooting(id, request);
        return log is null
            ? BadRequest(new { message = "Device not found or issue is required" })
            : Ok(log);
    }

    [HttpGet("maintenance")]
    public IActionResult AllMaintenance() => Ok(hardware.GetMaintenance());

    [HttpGet("troubleshooting")]
    public IActionResult AllTroubleshooting() => Ok(hardware.GetTroubleshooting());
}
