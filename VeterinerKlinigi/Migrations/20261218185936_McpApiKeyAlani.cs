using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace VeterinerKlinigi.Migrations
{
    /// <inheritdoc />
    public partial class McpApiKeyAlani : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "McpApiKey",
                table: "AspNetUsers",
                type: "TEXT",
                maxLength: 100,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "McpApiKey",
                table: "AspNetUsers");
        }
    }
}
