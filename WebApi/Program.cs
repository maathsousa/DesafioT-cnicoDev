using Microsoft.EntityFrameworkCore;
using WebApi.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite("Data Source=/app/data/cotacoes.db"));

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();

var app = builder.Build();

app.UseSwagger();
app.UseSwaggerUI();

app.UseDefaultFiles();
app.UseStaticFiles();

// GET /cotacoes - retorna todas as cotações (com paginação simples)
app.MapGet("/cotacoes", async (AppDbContext db, int page = 1, int size = 20) =>
{
    var total = await db.Cotacoes.CountAsync();
    var itens = await db.Cotacoes
        .OrderByDescending(c => c.ColetadoEm)
        .Skip((page - 1) * size)
        .Take(size)
        .ToListAsync();

    return Results.Ok(new { total, page, size, itens });
});

// GET /cotacoes/ultima - retorna a cotação mais recente de cada moeda
app.MapGet("/cotacoes/ultima", async (AppDbContext db) =>
{
    var ultimas = await db.Cotacoes
        .GroupBy(c => c.Moeda)
        .Select(g => g.OrderByDescending(c => c.ColetadoEm).First())
        .ToListAsync();

    return Results.Ok(ultimas);
});

// GET /cotacoes/{moeda} - histórico de uma moeda específica
app.MapGet("/cotacoes/{moeda}", async (string moeda, AppDbContext db) =>
{
    var historico = await db.Cotacoes
        .Where(c => c.Moeda.ToLower().Contains(moeda.ToLower()))
        .OrderByDescending(c => c.ColetadoEm)
        .Take(50)
        .ToListAsync();

    return historico.Any() ? Results.Ok(historico) : Results.NotFound("Moeda não encontrada.");
});

app.Run();
