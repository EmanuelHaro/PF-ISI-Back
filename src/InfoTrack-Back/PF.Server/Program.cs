using InfoTrack.Shared.Models;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();


builder.Services.AddDbContext<DBInfotrackContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("InfoTrackConnection")));

var app = builder.Build();

//using (var serviceScope = app.Services.CreateScope()) DESCOMENTAR PARA HACER MIGRACIONES
//{
//    var services = serviceScope.ServiceProvider;
//    var context = services.GetRequiredService<DBInfotrackContext>();
//    context.Database.Migrate();
//}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseAuthorization();

app.MapControllers();

app.Run();
