using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using EventManagementSystem.Data;
using EventManagementSystem.Models;

var builder = WebApplication.CreateBuilder(args);

// 1. Add MVC and Swagger services
builder.Services.AddControllersWithViews();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

// 2. Connect SQL Server database
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(
        builder.Configuration.GetConnectionString("DefaultConnection")
    )
);

// 3. Configure ASP.NET Core Identity
builder.Services.AddIdentity<ApplicationUser, IdentityRole>(options =>
{
    options.Password.RequiredLength = 8;
    options.Password.RequireDigit = true;
    options.Password.RequireUppercase = true;
    options.Password.RequireLowercase = true;
    options.Password.RequireNonAlphanumeric = true;

    options.User.RequireUniqueEmail = true;
})
.AddEntityFrameworkStores<AppDbContext>()
.AddDefaultTokenProviders();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.AccessDeniedPath = "/Home/AccessDenied";
});

// 4. Read JWT configuration
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("JWT Key is missing.");

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
    ?? throw new InvalidOperationException("JWT Issuer is missing.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
    ?? throw new InvalidOperationException("JWT Audience is missing.");

// 5. Configure JWT authentication
builder.Services.AddAuthentication()
    .AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,

            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,

            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)
            ),

            ClockSkew = TimeSpan.FromMinutes(1)
        };
    });

// 6. Configure authorization
builder.Services.AddAuthorization();

var app = builder.Build();

// 7. Enable Swagger in Development
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// 8. Configure middleware
app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

// 9. Default MVC route
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}"
);

// 10. Create roles, SuperAdmin and EventOrganiser accounts
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;

    var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
    var userManager = services.GetRequiredService<UserManager<ApplicationUser>>();

    string[] roles =
    {
        "SuperAdmin",
        "EventOrganiser",
        "Participant"
    };

    // Create roles if they do not exist
    foreach (var role in roles)
    {
        if (!await roleManager.RoleExistsAsync(role))
        {
            var result = await roleManager.CreateAsync(
                new IdentityRole(role)
            );

            if (!result.Succeeded)
                throw new Exception("Failed to create role: " + role);
        }
    }

    // Create SuperAdmin account
    var adminEmail = builder.Configuration["Admin:Email"];
    var adminPassword = builder.Configuration["Admin:Password"];

    if (string.IsNullOrWhiteSpace(adminEmail) ||
        string.IsNullOrWhiteSpace(adminPassword))
    {
        throw new InvalidOperationException(
            "SuperAdmin credentials are missing."
        );
    }

    var adminUser = await userManager.FindByEmailAsync(adminEmail);

    if (adminUser == null)
    {
        adminUser = new ApplicationUser
        {
            UserName = adminEmail,
            Email = adminEmail,
            FullName = "System Administrator",
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(
            adminUser,
            adminPassword
        );

        if (!result.Succeeded)
            throw new Exception(
                string.Join(", ", result.Errors.Select(e => e.Description))
            );
    }

    if (!await userManager.IsInRoleAsync(adminUser, "SuperAdmin"))
    {
        var result = await userManager.AddToRoleAsync(
            adminUser, "SuperAdmin"
        );

        if (!result.Succeeded)
            throw new Exception("Failed to assign SuperAdmin role.");
    }

    // Create Event Organiser account
    var organiserEmail = builder.Configuration["Organiser:Email"];
    var organiserPassword = builder.Configuration["Organiser:Password"];

    if (string.IsNullOrWhiteSpace(organiserEmail) ||
        string.IsNullOrWhiteSpace(organiserPassword))
    {
        throw new InvalidOperationException(
            "Event Organiser credentials are missing."
        );
    }

    var organiserUser = await userManager.FindByEmailAsync(organiserEmail);

    if (organiserUser == null)
    {
        organiserUser = new ApplicationUser
        {
            UserName = organiserEmail,
            Email = organiserEmail,
            FullName = "Event Organiser",
            EmailConfirmed = true
        };

        var result = await userManager.CreateAsync(
            organiserUser,
            organiserPassword
        );

        if (!result.Succeeded)
            throw new Exception(
                string.Join(", ", result.Errors.Select(e => e.Description))
            );
    }

    if (!await userManager.IsInRoleAsync(organiserUser, "EventOrganiser"))
    {
        var result = await userManager.AddToRoleAsync(
            organiserUser, "EventOrganiser"
        );

        if (!result.Succeeded)
            throw new Exception("Failed to assign EventOrganiser role.");
    }
}

app.Run();
