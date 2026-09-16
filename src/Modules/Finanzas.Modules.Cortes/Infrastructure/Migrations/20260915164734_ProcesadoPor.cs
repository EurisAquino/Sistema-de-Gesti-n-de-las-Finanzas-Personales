using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finanzas.Modules.Cortes.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ProcesadoPor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "ProcesadoPorCuentaId",
                table: "cor_cortes_mensuales",
                type: "char(36)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ProcesadoPorCuentaId",
                table: "cor_cortes_mensuales");
        }
    }
}
