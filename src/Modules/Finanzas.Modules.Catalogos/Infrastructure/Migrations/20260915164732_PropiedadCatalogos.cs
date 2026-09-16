using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finanzas.Modules.Catalogos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PropiedadCatalogos : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_cat_tipos_pago_Descripcion",
                table: "cat_tipos_pago");

            migrationBuilder.DropIndex(
                name: "IX_cat_tipos_ingreso_Descripcion",
                table: "cat_tipos_ingreso");

            migrationBuilder.DropIndex(
                name: "IX_cat_tipos_egreso_Descripcion",
                table: "cat_tipos_egreso");

            migrationBuilder.DropIndex(
                name: "IX_cat_renglones_egreso_Descripcion",
                table: "cat_renglones_egreso");

            migrationBuilder.DropIndex(
                name: "IX_cat_ingresos_Descripcion",
                table: "cat_ingresos");

            migrationBuilder.DropIndex(
                name: "IX_cat_egresos_Descripcion",
                table: "cat_egresos");

            migrationBuilder.AddColumn<Guid>(
                name: "CreadoPorCuentaId",
                table: "cat_tipos_pago",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PropietarioCuentaId",
                table: "cat_tipos_pago",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CreadoPorCuentaId",
                table: "cat_tipos_ingreso",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PropietarioCuentaId",
                table: "cat_tipos_ingreso",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CreadoPorCuentaId",
                table: "cat_tipos_egreso",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PropietarioCuentaId",
                table: "cat_tipos_egreso",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CreadoPorCuentaId",
                table: "cat_renglones_egreso",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PropietarioCuentaId",
                table: "cat_renglones_egreso",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CreadoPorCuentaId",
                table: "cat_ingresos",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PropietarioCuentaId",
                table: "cat_ingresos",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "CreadoPorCuentaId",
                table: "cat_egresos",
                type: "char(36)",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "PropietarioCuentaId",
                table: "cat_egresos",
                type: "char(36)",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "cat_egresos",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_egresos",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_egresos",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_ingresos",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_ingresos",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_ingresos",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_renglones_egreso",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_renglones_egreso",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_renglones_egreso",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_renglones_egreso",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_renglones_egreso",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_renglones_egreso",
                keyColumn: "Id",
                keyValue: 6,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_renglones_egreso",
                keyColumn: "Id",
                keyValue: 7,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_renglones_egreso",
                keyColumn: "Id",
                keyValue: 8,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_tipos_egreso",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_tipos_egreso",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_tipos_egreso",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_tipos_egreso",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_tipos_ingreso",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_tipos_ingreso",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_tipos_ingreso",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_tipos_ingreso",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_tipos_pago",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_tipos_pago",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_tipos_pago",
                keyColumn: "Id",
                keyValue: 3,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_tipos_pago",
                keyColumn: "Id",
                keyValue: 4,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.UpdateData(
                table: "cat_tipos_pago",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "CreadoPorCuentaId", "PropietarioCuentaId" },
                values: new object[] { null, null });

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_pago_CreadoPorCuentaId",
                table: "cat_tipos_pago",
                column: "CreadoPorCuentaId");

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_pago_PropietarioCuentaId_Descripcion",
                table: "cat_tipos_pago",
                columns: new[] { "PropietarioCuentaId", "Descripcion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_ingreso_CreadoPorCuentaId",
                table: "cat_tipos_ingreso",
                column: "CreadoPorCuentaId");

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_ingreso_PropietarioCuentaId_Descripcion",
                table: "cat_tipos_ingreso",
                columns: new[] { "PropietarioCuentaId", "Descripcion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_egreso_CreadoPorCuentaId",
                table: "cat_tipos_egreso",
                column: "CreadoPorCuentaId");

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_egreso_PropietarioCuentaId_Descripcion",
                table: "cat_tipos_egreso",
                columns: new[] { "PropietarioCuentaId", "Descripcion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_renglones_egreso_CreadoPorCuentaId",
                table: "cat_renglones_egreso",
                column: "CreadoPorCuentaId");

            migrationBuilder.CreateIndex(
                name: "IX_cat_renglones_egreso_PropietarioCuentaId_Descripcion",
                table: "cat_renglones_egreso",
                columns: new[] { "PropietarioCuentaId", "Descripcion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_ingresos_CreadoPorCuentaId",
                table: "cat_ingresos",
                column: "CreadoPorCuentaId");

            migrationBuilder.CreateIndex(
                name: "IX_cat_ingresos_PropietarioCuentaId_Descripcion",
                table: "cat_ingresos",
                columns: new[] { "PropietarioCuentaId", "Descripcion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_egresos_CreadoPorCuentaId",
                table: "cat_egresos",
                column: "CreadoPorCuentaId");

            migrationBuilder.CreateIndex(
                name: "IX_cat_egresos_PropietarioCuentaId_Descripcion",
                table: "cat_egresos",
                columns: new[] { "PropietarioCuentaId", "Descripcion" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_cat_tipos_pago_CreadoPorCuentaId",
                table: "cat_tipos_pago");

            migrationBuilder.DropIndex(
                name: "IX_cat_tipos_pago_PropietarioCuentaId_Descripcion",
                table: "cat_tipos_pago");

            migrationBuilder.DropIndex(
                name: "IX_cat_tipos_ingreso_CreadoPorCuentaId",
                table: "cat_tipos_ingreso");

            migrationBuilder.DropIndex(
                name: "IX_cat_tipos_ingreso_PropietarioCuentaId_Descripcion",
                table: "cat_tipos_ingreso");

            migrationBuilder.DropIndex(
                name: "IX_cat_tipos_egreso_CreadoPorCuentaId",
                table: "cat_tipos_egreso");

            migrationBuilder.DropIndex(
                name: "IX_cat_tipos_egreso_PropietarioCuentaId_Descripcion",
                table: "cat_tipos_egreso");

            migrationBuilder.DropIndex(
                name: "IX_cat_renglones_egreso_CreadoPorCuentaId",
                table: "cat_renglones_egreso");

            migrationBuilder.DropIndex(
                name: "IX_cat_renglones_egreso_PropietarioCuentaId_Descripcion",
                table: "cat_renglones_egreso");

            migrationBuilder.DropIndex(
                name: "IX_cat_ingresos_CreadoPorCuentaId",
                table: "cat_ingresos");

            migrationBuilder.DropIndex(
                name: "IX_cat_ingresos_PropietarioCuentaId_Descripcion",
                table: "cat_ingresos");

            migrationBuilder.DropIndex(
                name: "IX_cat_egresos_CreadoPorCuentaId",
                table: "cat_egresos");

            migrationBuilder.DropIndex(
                name: "IX_cat_egresos_PropietarioCuentaId_Descripcion",
                table: "cat_egresos");

            migrationBuilder.DropColumn(
                name: "CreadoPorCuentaId",
                table: "cat_tipos_pago");

            migrationBuilder.DropColumn(
                name: "PropietarioCuentaId",
                table: "cat_tipos_pago");

            migrationBuilder.DropColumn(
                name: "CreadoPorCuentaId",
                table: "cat_tipos_ingreso");

            migrationBuilder.DropColumn(
                name: "PropietarioCuentaId",
                table: "cat_tipos_ingreso");

            migrationBuilder.DropColumn(
                name: "CreadoPorCuentaId",
                table: "cat_tipos_egreso");

            migrationBuilder.DropColumn(
                name: "PropietarioCuentaId",
                table: "cat_tipos_egreso");

            migrationBuilder.DropColumn(
                name: "CreadoPorCuentaId",
                table: "cat_renglones_egreso");

            migrationBuilder.DropColumn(
                name: "PropietarioCuentaId",
                table: "cat_renglones_egreso");

            migrationBuilder.DropColumn(
                name: "CreadoPorCuentaId",
                table: "cat_ingresos");

            migrationBuilder.DropColumn(
                name: "PropietarioCuentaId",
                table: "cat_ingresos");

            migrationBuilder.DropColumn(
                name: "CreadoPorCuentaId",
                table: "cat_egresos");

            migrationBuilder.DropColumn(
                name: "PropietarioCuentaId",
                table: "cat_egresos");

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_pago_Descripcion",
                table: "cat_tipos_pago",
                column: "Descripcion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_ingreso_Descripcion",
                table: "cat_tipos_ingreso",
                column: "Descripcion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_egreso_Descripcion",
                table: "cat_tipos_egreso",
                column: "Descripcion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_renglones_egreso_Descripcion",
                table: "cat_renglones_egreso",
                column: "Descripcion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_ingresos_Descripcion",
                table: "cat_ingresos",
                column: "Descripcion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_egresos_Descripcion",
                table: "cat_egresos",
                column: "Descripcion",
                unique: true);
        }
    }
}
