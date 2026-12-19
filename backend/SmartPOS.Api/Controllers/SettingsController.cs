using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Application.DTOs;
using SmartPOS.Application.Services;

namespace SmartPOS.Api.Controllers;

[ApiController]
[Route("api/settings")]
[Authorize(Roles = "Admin")]
public sealed class SettingsController(SettingsService settings) : ControllerBase
{
    [HttpGet]
    public IActionResult Get() => Ok(settings.GetSettings());

    [HttpPut]
    public IActionResult Update(SystemSettingsDto request)
    {
        try
        {
            var updated = settings.UpdateSettings(request);
            settings.AddAudit(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
                User.Identity?.Name, "settings.updated", "SystemSettings", null, "System settings updated");
            return Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("permissions")]
    public IActionResult GetPermissions() => Ok(settings.GetPermissions());

    [HttpPut("permissions")]
    public IActionResult UpdatePermission(RolePermissionDto request)
    {
        var updated = settings.UpdatePermission(request);
        settings.AddAudit(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
            User.Identity?.Name, "permission.updated", "RolePermission", null,
            $"{request.Role}/{request.Permission}={request.Allowed}");
        return Ok(updated);
    }

    [HttpGet("audit")]
    public IActionResult GetAudit([FromQuery] int limit = 200)
        => Ok(settings.GetAudits(limit));

    [HttpGet("backup")]
    public IActionResult GetBackup() => Ok(settings.GetBackupConfiguration());

    [HttpPut("backup")]
    public IActionResult UpdateBackup(BackupConfigurationDto request)
    {
        try
        {
            var updated = settings.UpdateBackupConfiguration(request);
            settings.AddAudit(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
                User.Identity?.Name, "backup.updated", "BackupConfiguration", null, "Backup configuration updated");
            return Ok(updated);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("backup/run")]
    public IActionResult RunBackup()
    {
        var configuration = settings.GetBackupConfiguration();
        settings.AddAudit(User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value,
            User.Identity?.Name, "backup.requested", "BackupConfiguration", null,
            "Backup run requested; copy/external backup scheduler required");
        return Accepted(new
        {
            message = "Backup run requested",
            destination = configuration.Destination,
            note = "Configure this process to create and verify a physical backup"
        });
    }
}
