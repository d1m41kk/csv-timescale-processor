using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using TestTask.Application.Abstractions.Repositories;
using TestTask.Application.Abstractions.Services;
using TestTask.Application.Models.Options;
using TestTask.Application.Services;
using TestTask.Infrastructure.Contexts;
using TestTask.Infrastructure.Repositories;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddOptions<DbOptions>().Bind(builder.Configuration.GetSection("DbOptions"));
builder.Services.AddDbContext<ApplicationContext>((serviceProvider, options) =>
{
    var connectionString = serviceProvider.GetRequiredService<IOptions<DbOptions>>().Value.ConnectionString;
    options.UseNpgsql(connectionString);
});

builder.Services.AddScoped<ICsvService, CsvService>();

builder.Services.AddScoped<IValueRepository, ValueRepository>();
builder.Services.AddScoped<IResultRepository, ResultRepository>();
builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();
app.MapControllers();

app.Run();