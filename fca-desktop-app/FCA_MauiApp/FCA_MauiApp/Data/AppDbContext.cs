using Microsoft.EntityFrameworkCore;

namespace FCA_MauiApp.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    // DbSets serao adicionados conforme necessario
    // public DbSet<SuaEntidade> SuasEntidades { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        // Configuracoes de entidades
    }
}
