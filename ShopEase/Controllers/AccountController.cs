using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ShopEase.Configurations;
using ShopEase.Data;
using ShopEase.Models;
using ShopEase.ViewModels;

namespace ShopEase.Controllers;

public class AccountController : Controller
{
    private readonly UserManager<ApplicationUser> _users;
    private readonly SignInManager<ApplicationUser> _signIn;
    private readonly AppDbContext _db;

    public AccountController(UserManager<ApplicationUser> users, SignInManager<ApplicationUser> signIn, AppDbContext db)
    {
        _users = users; _signIn = signIn; _db = db;
    }

    [HttpGet]
    public IActionResult Register() => View(new RegisterVm());

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Register(RegisterVm vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var user = new ApplicationUser
        {
            UserName = vm.Email, Email = vm.Email, FullName = vm.FullName,
            PhoneNumber = vm.Phone, EmailConfirmed = true,
            Profile = new CustomerProfile { PhoneNumber = vm.Phone }
        };
        var result = await _users.CreateAsync(user, vm.Password);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError(string.Empty, e.Description);
            return View(vm);
        }

        await _users.AddToRoleAsync(user, AppRoles.Customer);
        await _signIn.SignInAsync(user, isPersistent: false);
        TempData["Success"] = $"Welcome {user.FullName}! Aap ka account ban gaya.";
        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null) => View(new LoginVm { ReturnUrl = returnUrl });

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginVm vm)
    {
        if (!ModelState.IsValid) return View(vm);

        var user = await _users.FindByEmailAsync(vm.Email);
        if (user != null)
        {
            var result = await _signIn.PasswordSignInAsync(user.UserName!, vm.Password, vm.RememberMe, lockoutOnFailure: true);
            if (result.Succeeded)
            {
                if (!string.IsNullOrEmpty(vm.ReturnUrl) && Url.IsLocalUrl(vm.ReturnUrl))
                    return Redirect(vm.ReturnUrl);
                if (await _users.IsInRoleAsync(user, AppRoles.Admin))
                    return RedirectToAction("Index", "Admin");
                return RedirectToAction("Index", "Home");
            }
            if (result.IsLockedOut)
            {
                ModelState.AddModelError(string.Empty, "Aap ka account lock hai. Baad mein try karein ya admin se rabta karein.");
                return View(vm);
            }
        }
        ModelState.AddModelError(string.Empty, "Email ya password ghalat hai.");
        return View(vm);
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await _signIn.SignOutAsync();
        return RedirectToAction("Index", "Home");
    }

    public IActionResult AccessDenied() => View();

    [Authorize, HttpGet]
    public async Task<IActionResult> Profile()
    {
        var user = await GetUserWithProfileAsync();
        if (user == null) return NotFound();
        return View(BuildProfilePage(user));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProfile([Bind(Prefix = "Profile")] ProfileVm profile)
    {
        var user = await GetUserWithProfileAsync();
        if (user == null) return NotFound();

        if (!ModelState.IsValid)
        {
            profile.Email = user.Email;
            return View("Profile", new ProfilePageVm { Profile = profile });
        }

        user.FullName = profile.FullName;
        user.PhoneNumber = profile.PhoneNumber;
        user.Profile ??= new CustomerProfile { UserId = user.Id };
        user.Profile.PhoneNumber = profile.PhoneNumber;
        user.Profile.DateOfBirth = profile.DateOfBirth;
        await _users.UpdateAsync(user);
        await _db.SaveChangesAsync();

        TempData["Success"] = "Profile update ho gayi.";
        return RedirectToAction(nameof(Profile));
    }

    [Authorize, HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> ChangePassword([Bind(Prefix = "Password")] ChangePasswordVm password)
    {
        var user = await GetUserWithProfileAsync();
        if (user == null) return NotFound();

        if (!ModelState.IsValid)
        {
            var page = BuildProfilePage(user);
            page.Password = password;
            return View("Profile", page);
        }

        var result = await _users.ChangePasswordAsync(user, password.CurrentPassword, password.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var e in result.Errors) ModelState.AddModelError("Password", e.Description);
            return View("Profile", BuildProfilePage(user));
        }

        await _signIn.RefreshSignInAsync(user);
        TempData["Success"] = "Password change ho gaya.";
        return RedirectToAction(nameof(Profile));
    }

    private async Task<ApplicationUser?> GetUserWithProfileAsync()
    {
        var id = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return await _db.Users.Include(u => u.Profile).FirstOrDefaultAsync(u => u.Id == id);
    }

    private static ProfilePageVm BuildProfilePage(ApplicationUser user) => new()
    {
        Profile = new ProfileVm
        {
            FullName = user.FullName, Email = user.Email,
            PhoneNumber = user.Profile?.PhoneNumber ?? user.PhoneNumber,
            DateOfBirth = user.Profile?.DateOfBirth
        }
    };
}
