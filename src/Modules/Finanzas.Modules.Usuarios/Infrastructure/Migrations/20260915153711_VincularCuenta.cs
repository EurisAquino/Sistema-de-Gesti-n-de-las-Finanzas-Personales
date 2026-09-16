using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finanzas.Modules.Usuarios.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class VincularCuenta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "CuentaId",
                table: "usr_usuarios",
                type: "char(36)",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_usr_usuarios_CuentaId",
                table: "usr_usuarios",
                column: "CuentaId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_usr_usuarios_CuentaId",
                table: "usr_usuarios");

            migrationBuilder.DropColumn(
                name: "CuentaId",
                table: "usr_usuarios");
        }
    }
}
