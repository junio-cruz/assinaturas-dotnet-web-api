using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Assinaturas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "planos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Nome = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    PrecoMensal = table.Column<decimal>(type: "TEXT", precision: 10, scale: 2, nullable: false),
                    Ativo = table.Column<bool>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_planos", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "assinaturas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    ClienteId = table.Column<Guid>(type: "TEXT", nullable: false),
                    PlanoId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    DataInicioUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    DataCancelamentoUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assinaturas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_assinaturas_planos_PlanoId",
                        column: x => x.PlanoId,
                        principalTable: "planos",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.InsertData(
                table: "planos",
                columns: new[] { "Id", "Ativo", "Nome", "PrecoMensal" },
                values: new object[] { new Guid("11111111-1111-1111-1111-111111111111"), true, "Pro Mensal", 199.90m });

            migrationBuilder.CreateIndex(
                name: "IX_assinaturas_ClienteId",
                table: "assinaturas",
                column: "ClienteId");

            migrationBuilder.CreateIndex(
                name: "IX_assinaturas_PlanoId",
                table: "assinaturas",
                column: "PlanoId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "assinaturas");

            migrationBuilder.DropTable(
                name: "planos");
        }
    }
}
