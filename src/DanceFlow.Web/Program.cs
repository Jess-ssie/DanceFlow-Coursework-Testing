using DanceFlow.Web.Data;
using DanceFlow.Web.Data.Repositories;
using DanceFlow.Web.Options;
using DanceFlow.Web.Services;
using DanceFlow.Web.Validators;
using DanceFlow.Web.ViewModels;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllersWithViews();

builder.Services.AddDbContext<DanceFlowDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DanceFlow")));

builder.Services.Configure<CompetitionOptions>(builder.Configuration.GetSection("Competitions"));
builder.Services.AddSingleton(TimeProvider.System);

builder.Services.AddScoped<IDancerRepository, DancerRepository>();
builder.Services.AddScoped<ICompetitionRepository, CompetitionRepository>();
builder.Services.AddScoped<IRegistrationRepository, RegistrationRepository>();
builder.Services.AddScoped<IClubRepository, ClubRepository>();
builder.Services.AddScoped<IValidator<DancerFormModel>, DancerFormValidator>();
builder.Services.AddScoped<IValidator<CompetitionFormModel>, CompetitionFormValidator>();
builder.Services.AddScoped<IValidator<ClubFormModel>, ClubFormValidator>();
builder.Services.AddScoped<IDancerService, DancerService>();
builder.Services.AddScoped<ICompetitionService, CompetitionService>();
builder.Services.AddScoped<IRegistrationService, RegistrationService>();
builder.Services.AddScoped<IClubService, ClubService>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<DanceFlowDbContext>().Database.Migrate();
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
}

app.UseStatusCodePagesWithReExecute("/Home/PageNotFound");

app.UseRouting();
app.UseAuthorization();
app.MapStaticAssets();
app.MapControllerRoute(
        name: "default",
        pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.Run();

public partial class Program;
