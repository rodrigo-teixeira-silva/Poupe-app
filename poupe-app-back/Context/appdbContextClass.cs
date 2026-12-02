namespace PoupeApp.Context
{
    public class appdbContextClass : DbPoupeApp.Context
    {
        public appdbContextClass(DbPoupeApp.ContextOptions<appdbContextClass> options) : base(options)
        {
        }

        public DbSet<Lancamento> Lancamentos { get; set; }
        public DbSet<Categoria> Categorias { get; set; }
        public DbSet<Parcelamento> Parcelamentos { get; set; }
        public DbSet<MesReferencia> MesesReferencia { get; set; }
        public DbSet<Configuracao> Configuracoes { get; set; }
        public DbSet<StatusLancamento> StatusLancamentos { get; set; }
        public DbSet<AppContext> AppContexts { get; set; }
    
       



    }
}