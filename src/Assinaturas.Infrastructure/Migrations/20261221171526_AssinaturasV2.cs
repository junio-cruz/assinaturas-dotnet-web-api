using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Assinaturas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AssinaturasV2 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IdempotencyKey",
                table: "assinaturas",
                type: "TEXT",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Versao",
                table: "assinaturas",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "clientes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    Nome = table.Column<string>(type: "TEXT", maxLength: 200, nullable: false),
                    Email = table.Column<string>(type: "TEXT", maxLength: 256, nullable: false),
                    Documento = table.Column<string>(type: "TEXT", maxLength: 20, nullable: true),
                    DataCadastroUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_clientes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "cobrancas",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    AssinaturaId = table.Column<Guid>(type: "TEXT", nullable: false),
                    Valor = table.Column<decimal>(type: "TEXT", precision: 12, scale: 2, nullable: false),
                    Status = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    VencimentoUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    PagoEmUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    IdempotencyKey = table.Column<string>(type: "TEXT", maxLength: 128, nullable: true),
                    Versao = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cobrancas", x => x.Id);
                    table.ForeignKey(
                        name: "FK_cobrancas_assinaturas_AssinaturaId",
                        column: x => x.AssinaturaId,
                        principalTable: "assinaturas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "outbox_messages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    TipoEvento = table.Column<string>(type: "TEXT", maxLength: 100, nullable: false),
                    ConteudoJson = table.Column<string>(type: "TEXT", nullable: false),
                    CriadoEmUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    PublicadoEmUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Tentativas = table.Column<int>(type: "INTEGER", nullable: false),
                    ProximaTentativaEmUtc = table.Column<DateTime>(type: "TEXT", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_outbox_messages", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "pagamento_eventos",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "TEXT", nullable: false),
                    IdempotencyKey = table.Column<string>(type: "TEXT", maxLength: 128, nullable: false),
                    TipoEvento = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    CobrancaId = table.Column<Guid>(type: "TEXT", nullable: false),
                    PayloadJson = table.Column<string>(type: "TEXT", nullable: false),
                    StatusProcessamento = table.Column<string>(type: "TEXT", maxLength: 20, nullable: false),
                    RecebidoEmUtc = table.Column<DateTime>(type: "TEXT", nullable: false),
                    ProcessadoEmUtc = table.Column<DateTime>(type: "TEXT", nullable: true),
                    Tentativas = table.Column<int>(type: "INTEGER", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_pagamento_eventos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_pagamento_eventos_cobrancas_CobrancaId",
                        column: x => x.CobrancaId,
                        principalTable: "cobrancas",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_assinaturas_DataInicioUtc",
                table: "assinaturas",
                column: "DataInicioUtc");

            migrationBuilder.CreateIndex(
                name: "IX_assinaturas_IdempotencyKey",
                table: "assinaturas",
                column: "IdempotencyKey",
                unique: true,
                filter: "\"IdempotencyKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_clientes_DataCadastroUtc",
                table: "clientes",
                column: "DataCadastroUtc");

            migrationBuilder.CreateIndex(
                name: "IX_clientes_Email",
                table: "clientes",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cobrancas_AssinaturaId",
                table: "cobrancas",
                column: "AssinaturaId");

            migrationBuilder.CreateIndex(
                name: "IX_cobrancas_IdempotencyKey",
                table: "cobrancas",
                column: "IdempotencyKey",
                unique: true,
                filter: "\"IdempotencyKey\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_cobrancas_Status",
                table: "cobrancas",
                column: "Status");

            migrationBuilder.CreateIndex(
                name: "IX_cobrancas_Status_VencimentoUtc",
                table: "cobrancas",
                columns: new[] { "Status", "VencimentoUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_cobrancas_VencimentoUtc",
                table: "cobrancas",
                column: "VencimentoUtc");

            migrationBuilder.CreateIndex(
                name: "IX_outbox_messages_PublicadoEmUtc_ProximaTentativaEmUtc_CriadoEmUtc",
                table: "outbox_messages",
                columns: new[] { "PublicadoEmUtc", "ProximaTentativaEmUtc", "CriadoEmUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_pagamento_eventos_CobrancaId",
                table: "pagamento_eventos",
                column: "CobrancaId");

            migrationBuilder.CreateIndex(
                name: "IX_pagamento_eventos_IdempotencyKey",
                table: "pagamento_eventos",
                column: "IdempotencyKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_pagamento_eventos_RecebidoEmUtc",
                table: "pagamento_eventos",
                column: "RecebidoEmUtc");

            migrationBuilder.CreateIndex(
                name: "IX_pagamento_eventos_StatusProcessamento",
                table: "pagamento_eventos",
                column: "StatusProcessamento");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "clientes");

            migrationBuilder.DropTable(
                name: "outbox_messages");

            migrationBuilder.DropTable(
                name: "pagamento_eventos");

            migrationBuilder.DropTable(
                name: "cobrancas");

            migrationBuilder.DropIndex(
                name: "IX_assinaturas_DataInicioUtc",
                table: "assinaturas");

            migrationBuilder.DropIndex(
                name: "IX_assinaturas_IdempotencyKey",
                table: "assinaturas");

            migrationBuilder.DropColumn(
                name: "IdempotencyKey",
                table: "assinaturas");

            migrationBuilder.DropColumn(
                name: "Versao",
                table: "assinaturas");
        }
    }
}
