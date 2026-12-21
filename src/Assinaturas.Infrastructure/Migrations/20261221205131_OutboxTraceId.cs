using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Assinaturas.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class OutboxTraceId : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "TraceId",
                table: "outbox_messages",
                type: "TEXT",
                maxLength: 64,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "TraceId",
                table: "outbox_messages");
        }
    }
}
