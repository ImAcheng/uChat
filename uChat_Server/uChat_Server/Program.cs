using Microsoft.EntityFrameworkCore;
using uChat_API;
using uChat_Server.DbModel;
using uChat_Server.Helper;

var pm = new PropertiesManager(Path.Combine(AppContext.BaseDirectory, "Properties", "server.ucprop"));

// check properties file
var propVrfyResult = await pm.Verify();
if (!propVrfyResult.Success) {
    uPrint.WriteLine(PType.Error, propVrfyResult.Message);
    uPrint.End();
    return;
}

uPrint.WriteLine(PType.Info, "Properties verification succeeded.");

// check database
string dbServerConnStr = $"Data Source={pm.Get("dbDataSource")};" +
                         $"Integrated Security={pm.Get("dbIntegratedSecurity")};" +
                         $"Encrypt={pm.Get("dbEncrypt")};" +
                         $"TrustServerCertificate={pm.Get("dbTrustServerCertificate")}";
string dbName = pm.Get("dbName") ?? "uChat";

bool dbVrfyResult = DatabaseManager.VerifyDatabase(dbServerConnStr, dbName);
if (!dbVrfyResult) {
    uPrint.End();
    return;
}

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

builder.WebHost.UseUrls($"https://{pm.Get("targetIp") ?? "0.0.0.0"}:{pm.Get("port") ?? "1213"}");
builder.Services.AddDbContext<UChatDbContext>(options => {
    options.UseSqlServer();
});

if (builder.Environment.IsDevelopment()) {
    builder.Services.AddSwaggerGen();
}

var app = builder.Build();

// Configure the HTTP request pipeline.
app.UseHttpsRedirection();

app.UseAuthorization();
app.MapControllers();

if (app.Environment.IsDevelopment()) {
    app.UseSwagger();
    app.UseSwaggerUI();
}

Console.WriteLine("\n========== [Server Launched] ==========\n");

app.Run();
