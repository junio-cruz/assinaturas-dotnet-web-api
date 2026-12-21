using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Assinaturas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AutenticacaoDesafiosSessoes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "desafios_login",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Email = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    CodigoHash = table.Column<string>(type: "TEXT", maxLength: 64, nullable: false),
                    CriadoEmUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ExpiraEmUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    Tentativas = table.Column<int>(type: "INTEGER", nullable: false),
                    UsadoEmUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    RevogadoEmUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_desafios_login", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "sessoes_auth",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Email = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    CriadoEmUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ExpiraEmUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    RevogadaEmUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sessoes_auth", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_desafios_login_CriadoEmUtc",
                table: "desafios_login",
                column: "CriadoEmUtc");

            migrationBuilder.CreateIndex(
                name: "IX_desafios_login_Email_ExpiraEmUtc",
                table: "desafios_login",
                columns: new[] { "Email", "ExpiraEmUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_sessoes_auth_Email",
                table: "sessoes_auth",
                column: "Email");

            migrationBuilder.CreateIndex(
                name: "IX_sessoes_auth_ExpiraEmUtc",
                table: "sessoes_auth",
                column: "ExpiraEmUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "desafios_login");

            migrationBuilder.DropTable(
                name: "sessoes_auth");
        }
    }
}
