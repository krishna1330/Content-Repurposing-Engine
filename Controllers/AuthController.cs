using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using System.Security.Claims;
using Content_Repurposing_Engine.ViewModels;
using Supabase;

namespace Content_Repurposing_Engine.Controllers
{
    public class AuthController : Controller
    {
        private readonly Supabase.Client _supabase;

        public AuthController(Supabase.Client supabase)
        {
            _supabase = supabase;
        }

        [HttpGet]
        public IActionResult AuthPage()
        {
            return View(new AuthPageViewModel());
        }

        [HttpPost]
        public async Task<IActionResult> Login(AuthPageViewModel model)
        {
            var vm = model.Login;

            try
            {
                var result = await _supabase.Auth.SignIn(
                    Supabase.Gotrue.Constants.SignInType.Email,
                    vm.Email,
                    vm.Password
                );

                if (result?.User == null)
                {
                    ModelState.AddModelError("", "Invalid email or password.");
                    return View("AuthPage", model);
                }

                string username = result.User.UserMetadata.ContainsKey("username")
                    ? result.User.UserMetadata["username"].ToString()
                    : "";

                await SignInUser(result.User.Id.ToString(), vm.Email, username);

                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View("AuthPage", model);
            }
        }

        [HttpPost]
        public async Task<IActionResult> Register(AuthPageViewModel model)
        {
            var vm = model.Register;

            try
            {
                var result = await _supabase.Auth.SignUp(
                    Supabase.Gotrue.Constants.SignUpType.Email,
                    vm.Email,
                    vm.Password,
                    new Supabase.Gotrue.SignUpOptions
                    {
                        Data = new Dictionary<string, object>
                        {
                            {"username", vm.Username }
                        }
                    }
                );

                if (result?.User == null)
                {
                    ModelState.AddModelError("", "Registration failed.");
                    return View("AuthPage", model);
                }

                await SignInUser(result.User.Id.ToString(), vm.Email, vm.Username);

                return RedirectToAction("Index", "Home");
            }
            catch (Exception ex)
            {
                ModelState.AddModelError("", ex.Message);
                return View("AuthPage", model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Logout()
        {
            await HttpContext.SignOutAsync();
            return RedirectToAction("Index", "Home");   // ✔ Fixed Here
        }

        private async Task SignInUser(string userId, string email, string username)
        {
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(ClaimTypes.Email, email),
                new Claim(ClaimTypes.Name, username)
            };

            await HttpContext.SignInAsync(
                CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(
                    new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme)
                )
            );
        }
    }
}
