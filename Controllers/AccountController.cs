using GreenSwampApp.Data;
using GreenSwampApp.Models;
using GreenSwampApp.ViewModels;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Threading.Tasks;

namespace GreenSwampApp.Controllers
{
    public class AccountController(ApplicationDbContext context) : Controller
    {
        [HttpGet]
        public IActionResult Login(string? returnUrl = null) => View(new LoginViewModel { ReturnUrl = returnUrl });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Login(LoginViewModel model)
        {
            if (ModelState.IsValid)
            {
                var user = await context.Users.FirstOrDefaultAsync(u => u.Email == model.Email);
                if (user != null && user.PasswordHash == model.Password)
                {
                    await Authenticate(user, model.RememberMe);

                    if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                    {
                        return Redirect(model.ReturnUrl);
                    }
                    return Redirect("/Feed");
                }
                ModelState.AddModelError("", "Incorrect email and/or password");
            }

            return View(model);
        }

        [HttpGet]
        public IActionResult Register(string? returnUrl = null) => View(new RegisterViewModel { ReturnUrl = returnUrl });

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Register(RegisterViewModel model)
        {
            if (ModelState.IsValid)
            {
                var existingUser = await context.Users.FirstOrDefaultAsync(u => u.Email == model.Email);
                if (existingUser == null)
                {
                    string baseUsername = model.FullName.ToLower().Replace(" ", "");
                    string finalUsername = baseUsername;
                    int i = 1;

                    while (await context.Users.AnyAsync(u => u.Username == finalUsername))
                    {
                        finalUsername = baseUsername + i.ToString();
                        i++;
                    }

                    var user = new User
                    {
                        Email = model.Email,
                        PasswordHash = model.Password,
                        DisplayName = model.FullName,
                        Username = finalUsername,
                        Bio = model.Bio ?? string.Empty,
                        AvatarUrl = string.Empty,
                        CoverImageUrl = string.Empty,
                        CreatedAt = DateTime.UtcNow,
                        UpdatedAt = DateTime.UtcNow
                    };

                    context.Users.Add(user);
                    await context.SaveChangesAsync();

                    await Authenticate(user, false);

                    if (!string.IsNullOrEmpty(model.ReturnUrl) && Url.IsLocalUrl(model.ReturnUrl))
                    {
                        return Redirect(model.ReturnUrl);
                    }
                    return Redirect("/Feed");
                }
                else
                {
                    ModelState.AddModelError("", "User with this email already exists");
                }
            }

            return View(model);
        }

        private async Task Authenticate(User user, bool rememberMe)
        {
            var claims = new List<Claim>
            {
                new(ClaimTypes.NameIdentifier, user.UserId.ToString()),
                new(ClaimTypes.Name, user.Username),
                new(ClaimTypes.Email, user.Email),
            };

            var id = new ClaimsIdentity(claims, "ApplicationCookie", ClaimTypes.Name, ClaimTypes.Role);

            var authProperties = new AuthenticationProperties
            {
                IsPersistent = rememberMe
            };

            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(id), authProperties);
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);

            var referer = Request.Headers.Referer.ToString();

            return Redirect(referer);
        }
    }
}
