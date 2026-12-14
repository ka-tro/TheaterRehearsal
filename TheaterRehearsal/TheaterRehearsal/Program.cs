using Microsoft.EntityFrameworkCore;
using TheaterRehearsal.Data;
using TheaterRehearsal.Repositories;
using TheaterRehearsal.Services;
var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<IDirectorRepository, DirectorRepository>();
builder.Services.AddScoped<IActorRepository, ActorRepository>();
builder.Services.AddScoped<IRehearsalRepository, RehearsalRepository>();
builder.Services.AddScoped<IUnavailabilityRepository, UnavailabilityRepository>();

builder.Services.AddScoped<IRehearsalSchedulerService, RehearsalSchedulerService>();
var app = builder.Build();


if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();


app.Run();
