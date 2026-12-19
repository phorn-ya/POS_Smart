using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Application.Interfaces;

namespace SmartPOS.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin,Manager")]
public sealed class UsersController(IAuthRepository authRepository) : ControllerBase
{
    [HttpGet]
    public IActionResult GetAll()
        => Ok(authRepository.GetAll().Select(user => new
        {
            user.Id,
            user.Username,
            user.DisplayName,
            Role = user.Role.ToString(),
            user.Active
        }));
}
