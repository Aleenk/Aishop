using Microsoft.AspNetCore.Identity;

namespace AIShop.Data
{
    public static class IdentitySeeder
    {
        public static async Task InitializeAsync(
            IServiceProvider services,
            IConfiguration configuration)
        {
            var roleManager = services
                .GetRequiredService<RoleManager<IdentityRole>>();

            var userManager = services
                .GetRequiredService<UserManager<IdentityUser>>();

            string[] roles = { "Admin", "Customer" };

            foreach (string role in roles)
            {
                if (!await roleManager.RoleExistsAsync(role))
                {
                    var createRoleResult =
                        await roleManager.CreateAsync(
                            new IdentityRole(role));

                    CheckResult(createRoleResult);
                }
            }

            string? email = configuration["SeedAdmin:Email"];
            if (string.IsNullOrWhiteSpace(email)) return;

            var admin = await userManager.FindByEmailAsync(email);

            if (admin == null)
            {
                string password = configuration["SeedAdmin:Password"]
                    ?? throw new InvalidOperationException(
                        "יש להגדיר SeedAdmin:Password ב־User Secrets.");

                admin = new IdentityUser
                {
                    UserName = email,
                    Email = email,
                    EmailConfirmed = true
                };

                var createUserResult =
                    await userManager.CreateAsync(admin, password);

                CheckResult(createUserResult);
            }

            bool isAlreadyAdmin =
                await userManager.IsInRoleAsync(admin, "Admin");

            if (isAlreadyAdmin)
            {
                return;
            }

            var addRoleResult =
                await userManager.AddToRoleAsync(admin, "Admin");

            CheckResult(addRoleResult);
        }

        private static void CheckResult(IdentityResult result)
        {
            if (!result.Succeeded)
            {
                string errors = string.Join(
                    "; ",
                    result.Errors.Select(error => error.Description));

                throw new InvalidOperationException(errors);
            }
        }
    }
}