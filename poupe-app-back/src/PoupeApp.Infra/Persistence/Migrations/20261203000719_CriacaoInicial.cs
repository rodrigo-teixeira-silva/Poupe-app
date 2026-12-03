using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace PoupeApp.Infra.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CriacaoInicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Categorias",
                columns: table => new
                {
                    CategoriaId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Nome = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Categorias", x => x.CategoriaId);
                });

            migrationBuilder.CreateTable(
                name: "Configuracoes",
                columns: table => new
                {
                    ConfiguracaoId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RendaMensalBase = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    PercentualAlerta = table.Column<decimal>(type: "numeric(5,4)", precision: 5, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Configuracoes", x => x.ConfiguracaoId);
                });

            migrationBuilder.CreateTable(
                name: "MesesReferencia",
                columns: table => new
                {
                    MesReferenciaId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Ano = table.Column<int>(type: "integer", nullable: false),
                    Mes = table.Column<int>(type: "integer", nullable: false),
                    RendaBase = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    RendaExtra = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ValoresAParte = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MesesReferencia", x => x.MesReferenciaId);
                    table.CheckConstraint("CK_MesesReferencia_Ano", "\"Ano\" BETWEEN 2000 AND 2100");
                    table.CheckConstraint("CK_MesesReferencia_Mes", "\"Mes\" BETWEEN 1 AND 12");
                });

            migrationBuilder.CreateTable(
                name: "Parcelamentos",
                columns: table => new
                {
                    ParcelamentoId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Descricao = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    ValorParcela = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    NumeroParcelas = table.Column<int>(type: "integer", nullable: false),
                    PrimeiraParcela = table.Column<DateTime>(type: "date", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Parcelamentos", x => x.ParcelamentoId);
                    table.CheckConstraint("CK_Parcelamentos_NumeroParcelas", "\"NumeroParcelas\" BETWEEN 1 AND 600");
                });

            migrationBuilder.CreateTable(
                name: "Lancamentos",
                columns: table => new
                {
                    LancamentoId = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    Descricao = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Valor = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: false),
                    ValorAlternativo = table.Column<decimal>(type: "numeric(18,2)", precision: 18, scale: 2, nullable: true),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    MesReferenciaId = table.Column<int>(type: "integer", nullable: false),
                    CategoriaId = table.Column<int>(type: "integer", nullable: false),
                    ParcelamentoId = table.Column<int>(type: "integer", nullable: true),
                    NumeroParcela = table.Column<int>(type: "integer", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Lancamentos", x => x.LancamentoId);
                    table.ForeignKey(
                        name: "FK_Lancamentos_Categorias_CategoriaId",
                        column: x => x.CategoriaId,
                        principalTable: "Categorias",
                        principalColumn: "CategoriaId",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Lancamentos_MesesReferencia_MesReferenciaId",
                        column: x => x.MesReferenciaId,
                        principalTable: "MesesReferencia",
                        principalColumn: "MesReferenciaId",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_Lancamentos_Parcelamentos_ParcelamentoId",
                        column: x => x.ParcelamentoId,
                        principalTable: "Parcelamentos",
                        principalColumn: "ParcelamentoId",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.InsertData(
                table: "Categorias",
                columns: new[] { "CategoriaId", "Nome" },
                values: new object[,]
                {
                    { 1, "Moradia" },
                    { 2, "Contas" },
                    { 3, "Alimentação" },
                    { 4, "Saúde e bem-estar" },
                    { 5, "Educação" },
                    { 6, "Pessoal" },
                    { 7, "Compras" },
                    { 8, "Impostos" },
                    { 9, "Parcelamentos" },
                    { 10, "Outros" }
                });

            migrationBuilder.InsertData(
                table: "Configuracoes",
                columns: new[] { "ConfiguracaoId", "PercentualAlerta", "RendaMensalBase" },
                values: new object[] { 1, 0.90m, 6000m });

            migrationBuilder.CreateIndex(
                name: "IX_Categorias_Nome",
                table: "Categorias",
                column: "Nome",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Lancamentos_CategoriaId",
                table: "Lancamentos",
                column: "CategoriaId");

            migrationBuilder.CreateIndex(
                name: "IX_Lancamentos_MesReferenciaId",
                table: "Lancamentos",
                column: "MesReferenciaId");

            migrationBuilder.CreateIndex(
                name: "IX_Lancamentos_ParcelamentoId",
                table: "Lancamentos",
                column: "ParcelamentoId");

            migrationBuilder.CreateIndex(
                name: "IX_MesesReferencia_Ano_Mes",
                table: "MesesReferencia",
                columns: new[] { "Ano", "Mes" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Configuracoes");

            migrationBuilder.DropTable(
                name: "Lancamentos");

            migrationBuilder.DropTable(
                name: "Categorias");

            migrationBuilder.DropTable(
                name: "MesesReferencia");

            migrationBuilder.DropTable(
                name: "Parcelamentos");
        }
    }
}
