using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TodoApp.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddSoftDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "todo_lists",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeletedBy",
                table: "todo_lists",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "todo_lists",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "todo_items",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "DeletedBy",
                table: "todo_items",
                type: "text",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "todo_items",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateIndex(
                name: "IX_todo_lists_IsDeleted",
                table: "todo_lists",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_todo_lists_TenantId_IsDeleted",
                table: "todo_lists",
                columns: new[] { "TenantId", "IsDeleted" });

            migrationBuilder.CreateIndex(
                name: "IX_todo_items_IsDeleted",
                table: "todo_items",
                column: "IsDeleted");

            migrationBuilder.CreateIndex(
                name: "IX_todo_items_TenantId_IsDeleted",
                table: "todo_items",
                columns: new[] { "TenantId", "IsDeleted" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_todo_lists_IsDeleted",
                table: "todo_lists");

            migrationBuilder.DropIndex(
                name: "IX_todo_lists_TenantId_IsDeleted",
                table: "todo_lists");

            migrationBuilder.DropIndex(
                name: "IX_todo_items_IsDeleted",
                table: "todo_items");

            migrationBuilder.DropIndex(
                name: "IX_todo_items_TenantId_IsDeleted",
                table: "todo_items");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "todo_lists");

            migrationBuilder.DropColumn(
                name: "DeletedBy",
                table: "todo_lists");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "todo_lists");

            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "todo_items");

            migrationBuilder.DropColumn(
                name: "DeletedBy",
                table: "todo_items");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "todo_items");
        }
    }
}
