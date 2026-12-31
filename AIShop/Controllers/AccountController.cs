using System.Security.Claims;
using AIShop.Models;
using AIShop.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
namespace AIShop.Controllers;
public class AccountController(UserManager<IdentityUser> users, SignInManager<IdentityUser> signIn, CartService carts) : Controller
{
    [HttpGet] public IActionResult Register() => View(new RegisterForm());
    [HttpPost]
    public async Task<IActionResult> Register(RegisterForm model)
    {
        if (!ModelState.IsValid) return View(model);
        var user = new IdentityUser { UserName = model.Email.Trim(), Email = model.Email.Trim(), EmailConfirmed = true };
        var result = await users.CreateAsync(user, model.Password);
        if (result.Succeeded)
        {
            var role = await users.AddToRoleAsync(user, "Customer");
            if (!role.Succeeded) { await users.DeleteAsync(user); ModelState.AddModelError("", "לא ניתן להשלים הרשמה כרגע."); return View(model); }
            await users.AddClaimAsync(user, new Claim(ClaimTypes.GivenName, model.FullName.Trim()));
            await carts.MergeGuestAsync(user.Id); await signIn.SignInAsync(user, false); return RedirectToAction("Index", "Products");
        }
        foreach (var e in result.Errors) ModelState.AddModelError("", e.Description);
        return View(model);
    }
    [HttpGet] public IActionResult Login(string? returnUrl) {
 if(User.Identity?.IsAuthenticated==true)return User.IsInRole("Admin")?RedirectToAction("Index","Admin"):RedirectToAction("Index","Products");
 return View(new LoginForm { ReturnUrl = returnUrl });
 }
    [HttpPost]
    public async Task<IActionResult> Login(LoginForm model)
    {
        if (!ModelState.IsValid) return View(model);
        var result = await signIn.PasswordSignInAsync(model.Email.Trim(), model.Password, model.RememberMe, true);
        if (result.Succeeded) { var user = await users.FindByEmailAsync(model.Email.Trim()); if(await users.IsInRoleAsync(user!,"Admin"))return RedirectToAction("Index","Admin");
            await carts.MergeGuestAsync(user!.Id); return LocalRedirect(Url.IsLocalUrl(model.ReturnUrl) ? model.ReturnUrl! : Url.Action("Index", "Products")!); }
        ModelState.AddModelError("", result.IsLockedOut ? "ניסיונות רבים מדי. נסי שוב בעוד כמה דקות." : "לא ניתן להתחבר. בדקי את הדואר והסיסמה."); return View(model);
    }
    [Authorize, HttpPost] public async Task<IActionResult> Logout() { await signIn.SignOutAsync(); AiConversationStore.Clear(HttpContext.Session); return RedirectToAction("Index", "Home"); }
    public IActionResult Denied() { Response.StatusCode = 403; return View(); }
}
