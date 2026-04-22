using Microsoft.EntityFrameworkCore;
using RpaWorker.Data;
using RpaWorker.Services;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=/app/data/cotacoes.db"));

builder.Services.AddHttpClient<CotacaoService>();
builder.Services.AddHostedService<RpaWorkerService>();

var host = builder.Build();

using (var scope = host.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
}

host.Run();
