using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finanzas.Modules.Usuarios.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class VariosUsuariosPorCuenta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_usr_usuarios_CuentaId",
                table: "usr_usuarios");

            migrationBuilder.CreateIndex(
                name: "IX_usr_usuarios_CuentaId",
                table: "usr_usuarios",
                column: "CuentaId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_usr_usuarios_CuentaId",
                table: "usr_usuarios");

            migrationBuilder.CreateIndex(
                name: "IX_usr_usuarios_CuentaId",
                table: "usr_usuarios",
                column: "CuentaId",
                unique: true);
        }
    }
}
