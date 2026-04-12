using BlazorPracticeApp.Api.ContextDatabase;
using BlazorPracticeApp.Api.Hubs;
using BlazorPracticeApp.Api.Interfaces;
using BlazorPracticeApp.Api.JWT;
using BlazorPracticeApp.Api.Services;
using Microsoft.AspNetCore.Http.Connections;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHttpClient();
builder.Services.AddControllers();
builder.Services.AddHttpContextAccessor();
// Microsoft.AspNetCore.SignalR: регистрация конвейера и хабов.
// Без увеличения MaximumReceiveMessageSize большие payload (data URL фото) обрывают соединение (~32 KB по умолчанию).
builder.Services.AddSignalR(options =>
{
    options.MaximumReceiveMessageSize = 10 * 1024 * 1024;
    options.EnableDetailedErrors = builder.Environment.IsDevelopment();
});

var conn = builder.Configuration.GetConnectionString("StringDB");
builder.Services.AddDbContext<ContextDb>(p => p.UseNpgsql(conn), ServiceLifetime.Scoped);
builder.Services.AddScoped<IUserService, UserService>();
builder.Services.AddScoped<IMovieService, MovieService>();
builder.Services.AddScoped<IGenreService, GenreService>();

builder.Services.AddSingleton<JwtGenerator>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("AllowBlazorWasm", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });

    options.AddPolicy("SignalRPolicy", policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});


var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();
app.UseCors("AllowBlazorWasm");

app.UseAuthorization();

app.MapControllers();
const int chatHubBufferBytes = 10 * 1024 * 1024;
app.MapHub<ChatHub>("/chathub", o =>
{
    o.ApplicationMaxBufferSize = chatHubBufferBytes;
    o.TransportMaxBufferSize = chatHubBufferBytes;
}).AllowAnonymous();

app.Run();
