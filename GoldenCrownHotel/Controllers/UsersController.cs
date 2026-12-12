using GoldenCrownHotel.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GoldenCrownHotel.Controllers;

[Authorize(Roles = AppRoles.Admin)]
public class UsersController : Controller
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public UsersController(
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        _userManager = userManager;
        _roleManager = roleManager;
    }

    private string CurrentUserId => User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "";

    public async Task<IActionResult> Index()
    {
        var users = await _userManager.Users
            .OrderBy(u => u.FullName)
            .ToListAsync();

        var items = new List<UserListItem>();
        foreach (var user in users)
        {
            items.Add(new UserListItem
            {
                User = user,
                Roles = await _userManager.GetRolesAsync(user)
            });
        }

        ViewBag.AdminCount = (await _userManager.GetUsersInRoleAsync(AppRoles.Admin)).Count;
        return View(items);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View(new UserCreateViewModel { Roles = AppRoles.All.ToList() });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserCreateViewModel model)
    {
        if (!AppRoles.All.Contains(model.Role))
        {
            ModelState.AddModelError(nameof(model.Role), "Choose a valid role.");
        }

        if (!ModelState.IsValid)
        {
            model.Roles = AppRoles.All.ToList();
            return View(model);
        }

        var user = new ApplicationUser
        {
            UserName = model.Email.Trim(),
            Email = model.Email.Trim(),
            EmailConfirmed = true,
            FullName = model.FullName.Trim(),
            JobTitle = model.JobTitle?.Trim(),
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var result = await _userManager.CreateAsync(user, model.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            model.Roles = AppRoles.All.ToList();
            return View(model);
        }

        await _userManager.AddToRoleAsync(user, model.Role);
        TempData["Success"] = $"{user.FullName} added as {model.Role}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        var roles = await _userManager.GetRolesAsync(user);
        return View(new UserEditViewModel
        {
            Id = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            JobTitle = user.JobTitle,
            Role = roles.FirstOrDefault() ?? AppRoles.Receptionist,
            IsActive = user.IsActive,
            Roles = AppRoles.All.ToList()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(string id, UserEditViewModel model)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (!AppRoles.All.Contains(model.Role))
        {
            ModelState.AddModelError(nameof(model.Role), "Choose a valid role.");
        }

        if (user.Id == CurrentUserId && (!model.IsActive || model.Role != (await _userManager.GetRolesAsync(user)).FirstOrDefault()))
        {
            ModelState.AddModelError(string.Empty, "You cannot deactivate or change the role of your own account.");
        }

        if (!ModelState.IsValid)
        {
            model.Roles = AppRoles.All.ToList();
            return View(model);
        }

        var existingRoles = await _userManager.GetRolesAsync(user);
        var oldRole = existingRoles.FirstOrDefault();

        if (oldRole == AppRoles.Admin && model.Role != AppRoles.Admin)
        {
            var admins = await _userManager.GetUsersInRoleAsync(AppRoles.Admin);
            if (admins.Count <= 1)
            {
                ModelState.AddModelError(string.Empty, "At least one administrator must remain.");
                model.Roles = AppRoles.All.ToList();
                return View(model);
            }
        }

        user.FullName = model.FullName.Trim();
        user.JobTitle = model.JobTitle?.Trim();
        user.IsActive = model.IsActive;

        var emailResult = await _userManager.SetEmailAsync(user, model.Email.Trim());
        if (!emailResult.Succeeded)
        {
            foreach (var error in emailResult.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            model.Roles = AppRoles.All.ToList();
            return View(model);
        }

        await _userManager.SetUserNameAsync(user, model.Email.Trim());
        await _userManager.UpdateAsync(user);

        if (oldRole != model.Role)
        {
            if (oldRole is not null)
            {
                await _userManager.RemoveFromRoleAsync(user, oldRole);
            }

            await _userManager.AddToRoleAsync(user, model.Role);
        }

        if (!user.IsActive)
        {
            await _userManager.UpdateSecurityStampAsync(user);
        }

        TempData["Success"] = $"{user.FullName}'s account updated.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> ResetPassword(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        return View(new ResetPasswordViewModel
        {
            UserId = user.Id,
            Email = user.Email ?? string.Empty
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ResetPassword(ResetPasswordViewModel model)
    {
        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var user = await _userManager.FindByIdAsync(model.UserId);
        if (user is null)
        {
            return NotFound();
        }

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, model.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            model.Email = user.Email ?? string.Empty;
            return View(model);
        }

        await _userManager.UpdateSecurityStampAsync(user);
        TempData["Success"] = $"Password reset for {user.FullName}.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(string id)
    {
        var user = await _userManager.FindByIdAsync(id);
        if (user is null)
        {
            return NotFound();
        }

        if (user.Id == CurrentUserId)
        {
            TempData["Error"] = "You cannot deactivate your own account.";
            return RedirectToAction(nameof(Index));
        }

        if (user.IsActive)
        {
            var roles = await _userManager.GetRolesAsync(user);
            if (roles.Contains(AppRoles.Admin))
            {
                var admins = await _userManager.GetUsersInRoleAsync(AppRoles.Admin);
                if (admins.Count(a => a.IsActive) <= 1)
                {
                    TempData["Error"] = "At least one active administrator must remain.";
                    return RedirectToAction(nameof(Index));
                }
            }
        }

        user.IsActive = !user.IsActive;
        await _userManager.UpdateAsync(user);

        if (!user.IsActive)
        {
            await _userManager.UpdateSecurityStampAsync(user);
        }

        TempData["Success"] = user.IsActive
            ? $"{user.FullName}'s account reactivated."
            : $"{user.FullName}'s account deactivated.";
        return RedirectToAction(nameof(Index));
    }
}
