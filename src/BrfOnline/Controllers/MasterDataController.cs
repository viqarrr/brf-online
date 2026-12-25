using BrfOnline.Auth;
using BrfOnline.Dtos;
using BrfOnline.Routing;
using BrfOnline.Services.MasterData;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BrfOnline.Controllers;

[Route(AppRoutes.ApiMasterData)]
[Authorize(Policy = Permissions.MasterDataAccess)]
public sealed class MasterDataController(
    IRolesService rolesService,
    IDepartmentsService departmentsService,
    IUsersService usersService,
    ITimelineService timelineService) : ApiControllerBase
{
    // Roles
    [HttpGet("roles")]
    public async Task<IActionResult> GetRoles([FromQuery] MasterDataQuery query, CancellationToken ct)
        => ToActionResult(await rolesService.GetRolesAsync(query, ct));

    [HttpGet("roles/active")]
    public async Task<IActionResult> GetActiveRoles(CancellationToken ct)
        => ToActionResult(await rolesService.GetActiveRolesAsync(ct));

    [HttpGet("roles/{id:guid}")]
    public async Task<IActionResult> GetRoleById(Guid id, CancellationToken ct)
        => ToActionResult(await rolesService.GetRoleByIdAsync(id, ct));

    [HttpPost("roles")]
    public async Task<IActionResult> CreateRole([FromBody] RoleUpsertRequest request, CancellationToken ct)
        => ToActionResult(await rolesService.CreateRoleAsync(request, ct));

    [HttpPut("roles/{id:guid}")]
    public async Task<IActionResult> UpdateRole(Guid id, [FromBody] RoleUpsertRequest request, CancellationToken ct)
        => ToActionResult(await rolesService.UpdateRoleAsync(id, request, ct));

    [HttpDelete("roles/{id:guid}")]
    public async Task<IActionResult> DeleteRole(Guid id, CancellationToken ct)
    {
        var result = await rolesService.DeleteRoleAsync(id, ct);
        return result.IsSuccess ? NoContent() : ToActionResult(result);
    }

    // Departments
    [HttpGet("departments")]
    public async Task<IActionResult> GetDepartments([FromQuery] MasterDataQuery query, CancellationToken ct)
        => ToActionResult(await departmentsService.GetDepartmentsAsync(query, ct));

    [HttpGet("departments/active")]
    public async Task<IActionResult> GetActiveDepartments(CancellationToken ct)
        => ToActionResult(await departmentsService.GetActiveDepartmentsAsync(ct));

    [HttpGet("departments/{id:guid}")]
    public async Task<IActionResult> GetDepartmentById(Guid id, CancellationToken ct)
        => ToActionResult(await departmentsService.GetDepartmentByIdAsync(id, ct));

    [HttpPost("departments")]
    public async Task<IActionResult> CreateDepartment([FromBody] DepartmentUpsertRequest request, CancellationToken ct)
        => ToActionResult(await departmentsService.CreateDepartmentAsync(request, ct));

    [HttpPut("departments/{id:guid}")]
    public async Task<IActionResult> UpdateDepartment(Guid id, [FromBody] DepartmentUpsertRequest request, CancellationToken ct)
        => ToActionResult(await departmentsService.UpdateDepartmentAsync(id, request, ct));

    [HttpDelete("departments/{id:guid}")]
    public async Task<IActionResult> DeleteDepartment(Guid id, CancellationToken ct)
    {
        var result = await departmentsService.DeleteDepartmentAsync(id, ct);
        return result.IsSuccess ? NoContent() : ToActionResult(result);
    }

    // Users
    [HttpGet("users")]
    public async Task<IActionResult> GetUsers([FromQuery] UserListQuery query, CancellationToken ct)
        => ToActionResult(await usersService.GetUsersAsync(query, ct));

    [HttpGet("users/{id:guid}")]
    public async Task<IActionResult> GetUserById(Guid id, CancellationToken ct)
        => ToActionResult(await usersService.GetUserByIdAsync(id, ct));

    [HttpPost("users")]
    public async Task<IActionResult> CreateUser([FromBody] CreateUserRequest request, CancellationToken ct)
        => ToActionResult(await usersService.CreateUserAsync(request, ct));

    [HttpPut("users/{id:guid}")]
    public async Task<IActionResult> UpdateUser(Guid id, [FromBody] UpdateUserRequest request, CancellationToken ct)
        => ToActionResult(await usersService.UpdateUserAsync(id, request, ct));

    [HttpDelete("users/{id:guid}")]
    public async Task<IActionResult> DeleteUser(Guid id, CancellationToken ct)
    {
        var result = await usersService.DeleteUserAsync(id, ct);
        return result.IsSuccess ? NoContent() : ToActionResult(result);
    }

    // Timelines
    [HttpGet("timelines")]
    public async Task<IActionResult> GetTimelines([FromQuery] MasterDataQuery query, CancellationToken ct)
        => ToActionResult(await timelineService.GetTimelinesAsync(query, ct));

    [HttpGet("timelines/active")]
    public async Task<IActionResult> GetActiveTimelines(CancellationToken ct)
        => ToActionResult(await timelineService.GetActiveTimelinesAsync(ct));

    [HttpGet("timelines/{id:guid}")]
    public async Task<IActionResult> GetTimelineById(Guid id, CancellationToken ct)
        => ToActionResult(await timelineService.GetTimelineByIdAsync(id, ct));

    [HttpPost("timelines")]
    public async Task<IActionResult> CreateTimeline([FromBody] TimelineUpsertRequest request, CancellationToken ct)
        => ToActionResult(await timelineService.CreateTimelineAsync(request, ct));

    [HttpPut("timelines/{id:guid}")]
    public async Task<IActionResult> UpdateTimeline(Guid id, [FromBody] TimelineUpsertRequest request, CancellationToken ct)
        => ToActionResult(await timelineService.UpdateTimelineAsync(id, request, ct));

    [HttpDelete("timelines/{id:guid}")]
    public async Task<IActionResult> DeleteTimeline(Guid id, CancellationToken ct)
    {
        var result = await timelineService.DeleteTimelineAsync(id, ct);
        return result.IsSuccess ? NoContent() : ToActionResult(result);
    }

    [HttpPost("timelines/reorder")]
    public async Task<IActionResult> ReorderTimelines([FromBody] List<Guid> orderedIds, CancellationToken ct)
        => ToActionResult(await timelineService.ReorderTimelinesAsync(orderedIds, ct));
}
