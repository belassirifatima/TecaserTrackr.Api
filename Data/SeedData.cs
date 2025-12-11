using Microsoft.AspNetCore.Identity;
using TecaserTrackr.Api.Models;

namespace TecaserTrackr.Api.Data;

public static class SeedData
{
    public static async Task Initialize(IServiceProvider serviceProvider)
    {
        var userManager = serviceProvider.GetRequiredService<UserManager<Personne>>();
        var roleManager = serviceProvider.GetRequiredService<RoleManager<IdentityRole<Guid>>>();

        // Créer rôles
        if (!await roleManager.RoleExistsAsync("Admin"))
            await roleManager.CreateAsync(new IdentityRole<Guid>("Admin"));
        if (!await roleManager.RoleExistsAsync("User"))
            await roleManager.CreateAsync(new IdentityRole<Guid>("User"));

        // Premier admin (coords fournies par vous)
        var adminEmail = "admin@TecaserTrackr.com";  // À changer
        var admin = await userManager.FindByEmailAsync(adminEmail);
        if (admin == null)
        {
            admin = new Personne
            {
                UserName = adminEmail,
                Email = adminEmail,
                Nom = "Admin",
                Prenom = "Principal",
                Fonction = "Administrateur",
                TauxHorairePersonne = 200,  // À ajuster
                MustChangePassword = true 

            };
            var result = await userManager.CreateAsync(admin, "PasswordInitial123!");  // MDP à changer au login
            if (result.Succeeded)
                await userManager.AddToRoleAsync(admin, "Admin");
        }
    }
}