using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using MQTTnet;
using System.Text;
using SystemQMS.Models;
using SystemQMS.Services;
using SystemQMS.Services.Interface;
using SystemQMS.Services.Interfaces;

var builder = WebApplication.CreateBuilder(args);
IConfiguration configuration = new ConfigurationBuilder().SetBasePath(
    Directory.GetCurrentDirectory()).AddJsonFile("appsettings.json").Build();
builder.Services.AddDbContext<MyDbContext>(options =>
    options.UseNpgsql(configuration.GetConnectionString("ConnectionDb")));


var jwtKey = configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtKey))
    throw new InvalidOperationException("Missing configuration value: Jwt:Key");

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateIssuer = false,
            ValidateAudience = false,
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddControllers();

builder.Services.AddSignalR();
builder.Services.AddScoped<IConfigSvc, ConfigService>();
builder.Services.AddScoped<IAudioMappingSvc, AudioMappingSvc>();

builder.Services.AddScoped<INumberFomularSvc, NumberFomularSvc>();
builder.Services.AddScoped<IStickerSvc, StickerSvc>();
builder.Services.AddScoped<ICounterSvc, CounterSvc>();
builder.Services.AddScoped<IDevSvc, DevSvc>();
builder.Services.AddScoped<IKioskSvc, KioskSvc>();

builder.Services.AddScoped<IServiceSvc, ServiceSvc>();

builder.Services.AddScoped<ICounterSessionSvc, CounterSessionSvc>();
builder.Services.AddScoped<ICounterTicketSvc, CounterTicketSvc>();

builder.Services.AddScoped<IQueueSvc, QueueSvc>();

builder.Services.AddScoped<IRoleService, RoleService>();

builder.Services.AddScoped<IAuthSvc, AuthSvc>();
builder.Services.AddScoped<ISlotSvc, SlotSvc>();
builder.Services.AddScoped<ITransferSvc, TransferSvc>();
builder.Services.AddScoped<IDspSvc, DspSvc>();
builder.Services.AddScoped<IMqttPublisherSvc, MqttPublisherSvc>();
builder.Services.AddScoped<MqttClientFactory, MqttClientFactory>();

builder.Services.AddScoped<IPasswordHasher<Users>, PasswordHasher<Users>>();
builder.Services.AddScoped<IUserSvc, UserSvc>();

builder.Services.AddScoped<IScheduleSvc, ScheduleSvc>();
builder.Services.AddMemoryCache();
builder.Services.AddScoped<IEmailSvc, EmailSvc>();

builder.Services.AddScoped<IReviewSvc, ReviewSvc>();

// Job nền: tự nhận chuyển quầy quá hạn + mở lại quầy qua ngày mới
builder.Services.AddHostedService<OprBackgroundSvc>();
builder.Services.AddScoped<IDashboardSvc, DashboardSvc>();

var certPath = Path.Combine(
    builder.Environment.ContentRootPath,
    "certs",
    "alta-api.pfx");
builder.WebHost.ConfigureKestrel(options =>
{
    options.ListenAnyIP(5094, listen =>
    {
        listen.UseHttps(certPath, "P@ssword2026");
    });
});

builder.Services.AddCors(opt =>
{
    opt.AddPolicy("ReactPolicy", policy =>
    {
        policy
        .WithOrigins("http://localhost:3000", "https://localhost:3000")
        .AllowAnyHeader()
        .AllowAnyMethod()
        .AllowCredentials();
    });
});

// Learn more about configuring Swagger/OpenAPI at https://aka.ms/aspnetcore/swashbuckle
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();
app.UseStaticFiles();
app.UseCors("ReactPolicy");

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.UseStaticFiles();

app.MapControllers();
app.MapHub<SystemQMS.Hubs.QmsHub>("/hubs/qms");

app.Run();
