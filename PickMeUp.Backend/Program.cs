using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using PickMeUp.Backend;
using PickMeUp.Backend.Data;
using PickMeUp.Backend.Repositories;
using PickMeUp.Backend.Repositories.Interfaces;
using PickMeUp.Backend.Services;
using PickMeUp.Backend.Services.Interfaces;
using PickMeUp.Backend.Utilities;


var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers();
builder.Services.AddSignalR();

builder.Services.AddHttpClient("GoogleMaps", c =>
{
    c.BaseAddress = new Uri("https://maps.googleapis.com/maps/api/");
    c.Timeout = TimeSpan.FromSeconds(10);
});
builder.Services.AddDbContext<ApplicationDbContext>(options =>
{
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));

#if DEBUG
    options
        .EnableSensitiveDataLogging() 
        .EnableDetailedErrors()  
        .LogTo(Console.WriteLine, LogLevel.Information);
#endif
});

builder.Services.Configure<GoogleMapsOptions>(builder.Configuration.GetSection("GoogleMaps"));
builder.Services.AddHttpClient();
builder.Services.AddScoped<IGoogleRepository, GoogleRepository>();
builder.Services.AddScoped<IGoogleService, GoogleService>();

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
        policy.AllowAnyOrigin().AllowAnyMethod().AllowAnyHeader());
});

builder.Services.AddScoped<IAccountService, AccountService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IUserRepository, UserRepository>();
builder.Services.AddScoped<IProfileRepository, ProfileRepository>();
builder.Services.AddScoped<IVehicleRepository, VehicleRepository>();
builder.Services.AddSingleton<EncryptionUtility>();
builder.Services.AddScoped<IRatingsRepository, RatingsRepository>();
builder.Services.AddScoped<IRatingsService, RatingsService>();
builder.Services.AddScoped<IDriveRepository, DriveRepository>();
builder.Services.AddScoped<IDriveService, DriveService>();
builder.Services.AddScoped<IProfileService, ProfileService>();
builder.Services.AddScoped<IVehicleService, VehicleService>();


builder.Logging.ClearProviders();
builder.Logging.AddConsole();



builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo { Title = "PickMeUp API", Version = "v1" });
});

// Auth
var jwtKey = builder.Configuration["Jwt:Key"]
    ?? throw new InvalidOperationException("Missing configuration 'Jwt:Key'");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.Zero
        };
    });

builder.Services.AddAuthorization();

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseDeveloperExceptionPage();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseStaticFiles();

app.UseRouting();
app.UseCors();
app.UseAuthentication(); 
app.UseAuthorization(); 

app.MapControllers();
app.MapHub<PickMeUp.Backend.Hubs.RideHub>("/hubs/ride");

app.Run();