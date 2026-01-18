using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TodoApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddMultiTenancy : Migration
    {
        // Default tenant ID for migrating existing data
        private static readonly Guid DefaultTenantId = new Guid("00000000-0000-0000-0000-000000000001");

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // 1. Create tenants table first
            migrationBuilder.CreateTable(
                name: "tenants",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Slug = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false, defaultValue: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tenants", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_tenants_Slug",
                table: "tenants",
                column: "Slug",
                unique: true);

            // 2. Insert default tenant for existing data migration
            migrationBuilder.Sql($@"
                INSERT INTO tenants (""Id"", ""Name"", ""Slug"", ""CreatedAt"", ""IsActive"")
                VALUES ('{DefaultTenantId}', 'Default Tenant', 'default', NOW(), true)
                ON CONFLICT DO NOTHING;
            ");

            // 3. Add TenantId columns with default value pointing to migration tenant
            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "users",
                type: "uuid",
                nullable: false,
                defaultValue: DefaultTenantId);

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "todo_lists",
                type: "uuid",
                nullable: false,
                defaultValue: DefaultTenantId);

            migrationBuilder.AddColumn<Guid>(
                name: "TenantId",
                table: "todo_items",
                type: "uuid",
                nullable: false,
                defaultValue: DefaultTenantId);

            // 4. Create indexes
            migrationBuilder.CreateIndex(
                name: "IX_users_TenantId",
                table: "users",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_todo_lists_TenantId",
                table: "todo_lists",
                column: "TenantId");

            migrationBuilder.CreateIndex(
                name: "IX_todo_items_TenantId",
                table: "todo_items",
                column: "TenantId");

            // 5. Add foreign keys
            migrationBuilder.AddForeignKey(
                name: "FK_todo_items_tenants_TenantId",
                table: "todo_items",
                column: "TenantId",
                principalTable: "tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_todo_lists_tenants_TenantId",
                table: "todo_lists",
                column: "TenantId",
                principalTable: "tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_users_tenants_TenantId",
                table: "users",
                column: "TenantId",
                principalTable: "tenants",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_todo_items_tenants_TenantId",
                table: "todo_items");

            migrationBuilder.DropForeignKey(
                name: "FK_todo_lists_tenants_TenantId",
                table: "todo_lists");

            migrationBuilder.DropForeignKey(
                name: "FK_users_tenants_TenantId",
                table: "users");

            migrationBuilder.DropTable(
                name: "tenants");

            migrationBuilder.DropIndex(
                name: "IX_users_TenantId",
                table: "users");

            migrationBuilder.DropIndex(
                name: "IX_todo_lists_TenantId",
                table: "todo_lists");

            migrationBuilder.DropIndex(
                name: "IX_todo_items_TenantId",
                table: "todo_items");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "users");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "todo_lists");

            migrationBuilder.DropColumn(
                name: "TenantId",
                table: "todo_items");
        }
    }
}
