using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Application.DTOs;
using SmartPOS.Application.Services;

namespace SmartPOS.Api.Controllers;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin,Manager")]
public sealed class UsersController(AuthService auth) : ControllerBase
{
    [HttpGet]
    public IActionResult GetAll()
        => Ok(auth.GetUsers());

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public IActionResult Create(UserWriteRequest request)
    {
        var user = auth.CreateUser(request);
        return user is null
            ? Conflict(new { message = "Username already exists or user details are invalid. Passwords must be at least 8 characters." })
            : CreatedAtAction(nameof(GetAll), new { id = user.Id }, user);
    }

    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public IActionResult Update(string id, UserWriteRequest request)
    {
        var user = auth.UpdateUser(id, request);
        return user is null
            ? BadRequest(new { message = "User was not found or the supplied details are invalid." })
            : Ok(user);
    }
}
