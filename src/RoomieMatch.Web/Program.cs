using Microsoft.AspNetCore.Authentication.Cookies;
using RoomieMatch.Application;
using RoomieMatch.Application.Contracts;
using RoomieMatch.Infrastructure;
using RoomieMatch.Web.Infrastructure;
using Serilog;

var builder = WebApplication.CreateBuilder(args);

builder.Host.UseSerilog((context, configuration) =>
    configuration.ReadFrom.Configuration(context.Configuration)
        .WriteTo.Console());

builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();

builder.Services.AddApplicationCore();
builder.Services.AddInfrastructureCore(builder.Configuration);

// Modular DI hooks — zero merge conflicts between Dev 1, Dev 2, and Dev 3
builder.Services.AddAuthAndMatchingModule(builder.Configuration);
builder.Services.AddListingsModule(builder.Configuration);
builder.Services.AddEscrowModule(builder.Configuration);

builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/auth/login";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = builder.Environment.IsDevelopment()
            ? CookieSecurePolicy.SameAsRequest
            : CookieSecurePolicy.Always;
    });

builder.Services.AddAuthorization();
builder.Services.AddExceptionHandler<GlobalExceptionHandler>();
builder.Services.AddProblemDetails();

builder.Services.AddControllers();
builder.Services.AddRazorPages();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "RoomieMatch Hòa Lạc API",
        Version = "v1",
        Description = "Nền tảng tìm phòng xác thực & ghép bạn ở ghép tương thích lối sống tại Hòa Lạc (Miễn phí 100% cho sinh viên)."
    });
});

var app = builder.Build();

app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "RoomieMatch API v1"));
}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();
app.MapRazorPages();

app.Run();

public partial class Program;
