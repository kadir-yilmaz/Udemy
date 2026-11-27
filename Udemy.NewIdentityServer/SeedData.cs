using Duende.IdentityServer.EntityFramework.DbContexts;
using IdentityModel;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Serilog;
using System.Security.Claims;
using Udemy.NewIdentityServer.Data;
using Udemy.NewIdentityServer.Models;

namespace Udemy.NewIdentityServer
{
    public class SeedData
    {
        public static void EnsureSeedData(WebApplication app)
        {
            using (var scope = app.Services.GetRequiredService<IServiceScopeFactory>().CreateScope())
            {
                var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
                Log.Information("Migrating ApplicationDbContext...");
                context.Database.Migrate();

                var persistedGrantContext = scope.ServiceProvider.GetRequiredService<PersistedGrantDbContext>();
                Log.Information("Migrating PersistedGrantDbContext...");
                persistedGrantContext.Database.Migrate();

                var roleMgr = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
                var userMgr = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();

                // Ensure Roles exist
                string[] roles = new[] { "Admin", "Instructor", "User" };
                foreach (var role in roles)
                {
                    if (!roleMgr.RoleExistsAsync(role).Result)
                    {
                        var roleResult = roleMgr.CreateAsync(new IdentityRole(role)).Result;
                        if (roleResult.Succeeded)
                        {
                            Log.Information($"Role '{role}' created.");
                        }
                    }
                }

                // Seed Kadir Yılmaz (Admin & Instructor)
                var kadir = userMgr.FindByEmailAsync("kadiryilmaz.dev@gmail.com").Result;
                if (kadir == null)
                {
                    kadir = new ApplicationUser
                    {
                        Id = "d290f1ee-6c54-4b01-90e6-d701748f0851",
                        UserName = "kadiryilmaz.dev@gmail.com",
                        Email = "kadiryilmaz.dev@gmail.com",
                        EmailConfirmed = true,
                        Name = "Kadir",
                        Surname = "Yılmaz"
                    };

                    var result = userMgr.CreateAsync(kadir, "Kadir+1234").Result;
                    if (!result.Succeeded)
                    {
                        throw new Exception(string.Join(", ", result.Errors.Select(x => x.Description)));
                    }

                    // Add to roles
                    userMgr.AddToRolesAsync(kadir, new[] { "Admin", "Instructor", "User" }).Wait();

                    // Add claims
                    result = userMgr.AddClaimsAsync(kadir, new Claim[]
                    {
                        new Claim(JwtClaimTypes.Name, "Kadir Yılmaz"),
                        new Claim(JwtClaimTypes.GivenName, "Kadir"),
                        new Claim(JwtClaimTypes.FamilyName, "Yılmaz"),
                        new Claim(JwtClaimTypes.Email, "kadiryilmaz.dev@gmail.com"),
                        new Claim(JwtClaimTypes.Role, "Admin"),
                        new Claim(JwtClaimTypes.Role, "Instructor"),
                        new Claim(JwtClaimTypes.Role, "User"),
                        new Claim(ClaimTypes.Role, "Admin"),
                        new Claim(ClaimTypes.Role, "Instructor"),
                        new Claim(ClaimTypes.Role, "User")
                    }).Result;

                    if (!result.Succeeded)
                    {
                        throw new Exception(string.Join(", ", result.Errors.Select(x => x.Description)));
                    }

                    Log.Information("kadiryilmaz.dev@gmail.com (Admin) created successfully.");
                }
                else
                {
                    // Ensure roles are assigned even if user already existed
                    foreach (var r in roles)
                    {
                        if (!userMgr.IsInRoleAsync(kadir, r).Result)
                        {
                            userMgr.AddToRoleAsync(kadir, r).Wait();
                        }
                    }
                    Log.Debug("kadiryilmaz.dev@gmail.com already exists");
                }

                var alice = userMgr.FindByNameAsync("alice").Result;
                if (alice == null)
                {
                    alice = new ApplicationUser
                    {
                        UserName = "alice",
                        Email = "AliceSmith@email.com",
                        EmailConfirmed = true,
                        Name = "Alice",
                        Surname = "Smith"
                    };
                    var result = userMgr.CreateAsync(alice, "Pass123$").Result;
                    if (!result.Succeeded)
                    {
                        throw new Exception(result.Errors.First().Description);
                    }

                    result = userMgr.AddClaimsAsync(alice, new Claim[]{
                                new Claim(JwtClaimTypes.Name, "Alice Smith"),
                                new Claim(JwtClaimTypes.GivenName, "Alice"),
                                new Claim(JwtClaimTypes.FamilyName, "Smith"),
                                new Claim(JwtClaimTypes.WebSite, "http://alice.com"),
                                new Claim(JwtClaimTypes.Role, "User")
                            }).Result;
                    if (!result.Succeeded)
                    {
                        throw new Exception(result.Errors.First().Description);
                    }
                    Log.Information("alice created");
                }
                else
                {
                    Log.Debug("alice already exists");
                }

                var bob = userMgr.FindByNameAsync("bob").Result;
                if (bob == null)
                {
                    bob = new ApplicationUser
                    {
                        UserName = "bob",
                        Email = "BobSmith@email.com",
                        EmailConfirmed = true,
                        Name = "Bob",
                        Surname = "Smith"
                    };
                    var result = userMgr.CreateAsync(bob, "Pass123$").Result;
                    if (!result.Succeeded)
                    {
                        throw new Exception(result.Errors.First().Description);
                    }

                    result = userMgr.AddClaimsAsync(bob, new Claim[]{
                                new Claim(JwtClaimTypes.Name, "Bob Smith"),
                                new Claim(JwtClaimTypes.GivenName, "Bob"),
                                new Claim(JwtClaimTypes.FamilyName, "Smith"),
                                new Claim(JwtClaimTypes.WebSite, "http://bob.com"),
                                new Claim("location", "somewhere"),
                                new Claim(JwtClaimTypes.Role, "User")
                            }).Result;
                    if (!result.Succeeded)
                    {
                        throw new Exception(result.Errors.First().Description);
                    }
                    Log.Information("bob created");
                }
                else
                {
                    Log.Debug("bob already exists");
                }
            }
        }
    }
}

