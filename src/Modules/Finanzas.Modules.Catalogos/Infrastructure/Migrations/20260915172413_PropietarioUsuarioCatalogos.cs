using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Finanzas.Modules.Catalogos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class PropietarioUsuarioCatalogos : Migration
    {
        private const string Procedimiento = "cat_asignar_usuario_propietario";

        private static readonly string[] TablasConPropietario =
            ["cat_tipos_pago", "cat_tipos_ingreso", "cat_tipos_egreso", "cat_renglones_egreso", "cat_ingresos", "cat_egresos"];

        /// <summary>
        /// Los catálogos personales pasan a pertenecer al usuario financiero, no a la cuenta. Hasta ahora una cuenta tenía a lo
        /// sumo un usuario vinculado, así que cada catálogo personal existente se asigna a ese usuario. En una base nueva el
        /// módulo de usuarios todavía no creó su tabla (no hay nada que migrar); por eso la actualización se ejecuta dentro de
        /// un procedimiento temporal que primero comprueba que exista.
        /// </summary>
        private static void AsignarUsuarioPropietario(MigrationBuilder migrationBuilder)
        {
            var actualizaciones = string.Concat(TablasConPropietario.Select(tabla => $"""
                        UPDATE `{tabla}` c
                        INNER JOIN `usr_usuarios` u ON u.`CuentaId` = c.`PropietarioCuentaId`
                        SET c.`PropietarioUsuarioId` = u.`Id`
                        WHERE c.`PropietarioCuentaId` IS NOT NULL AND c.`PropietarioUsuarioId` IS NULL;

                """));

            migrationBuilder.Sql($"DROP PROCEDURE IF EXISTS `{Procedimiento}`;");
            migrationBuilder.Sql($"""
                CREATE PROCEDURE `{Procedimiento}`()
                BEGIN
                    IF EXISTS (SELECT 1 FROM information_schema.columns
                               WHERE table_schema = DATABASE() AND table_name = 'usr_usuarios' AND column_name = 'CuentaId') THEN
                {actualizaciones}    END IF;
                END
                """);
            migrationBuilder.Sql($"CALL `{Procedimiento}`();");
            migrationBuilder.Sql($"DROP PROCEDURE `{Procedimiento}`;");
        }

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_cat_tipos_pago_PropietarioCuentaId_Descripcion",
                table: "cat_tipos_pago");

            migrationBuilder.DropIndex(
                name: "IX_cat_tipos_ingreso_PropietarioCuentaId_Descripcion",
                table: "cat_tipos_ingreso");

            migrationBuilder.DropIndex(
                name: "IX_cat_tipos_egreso_PropietarioCuentaId_Descripcion",
                table: "cat_tipos_egreso");

            migrationBuilder.DropIndex(
                name: "IX_cat_renglones_egreso_PropietarioCuentaId_Descripcion",
                table: "cat_renglones_egreso");

            migrationBuilder.DropIndex(
                name: "IX_cat_ingresos_PropietarioCuentaId_Descripcion",
                table: "cat_ingresos");

            migrationBuilder.DropIndex(
                name: "IX_cat_egresos_PropietarioCuentaId_Descripcion",
                table: "cat_egresos");

            migrationBuilder.AddColumn<int>(
                name: "PropietarioUsuarioId",
                table: "cat_tipos_pago",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PropietarioUsuarioId",
                table: "cat_tipos_ingreso",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PropietarioUsuarioId",
                table: "cat_tipos_egreso",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PropietarioUsuarioId",
                table: "cat_renglones_egreso",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PropietarioUsuarioId",
                table: "cat_ingresos",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PropietarioUsuarioId",
                table: "cat_egresos",
                type: "int",
                nullable: true);

            migrationBuilder.UpdateData(
                table: "cat_egresos",
                keyColumn: "Id",
                keyValue: 1,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_egresos",
                keyColumn: "Id",
                keyValue: 2,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_egresos",
                keyColumn: "Id",
                keyValue: 3,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_ingresos",
                keyColumn: "Id",
                keyValue: 1,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_ingresos",
                keyColumn: "Id",
                keyValue: 2,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_ingresos",
                keyColumn: "Id",
                keyValue: 3,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_renglones_egreso",
                keyColumn: "Id",
                keyValue: 1,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_renglones_egreso",
                keyColumn: "Id",
                keyValue: 2,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_renglones_egreso",
                keyColumn: "Id",
                keyValue: 3,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_renglones_egreso",
                keyColumn: "Id",
                keyValue: 4,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_renglones_egreso",
                keyColumn: "Id",
                keyValue: 5,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_renglones_egreso",
                keyColumn: "Id",
                keyValue: 6,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_renglones_egreso",
                keyColumn: "Id",
                keyValue: 7,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_renglones_egreso",
                keyColumn: "Id",
                keyValue: 8,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_tipos_egreso",
                keyColumn: "Id",
                keyValue: 1,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_tipos_egreso",
                keyColumn: "Id",
                keyValue: 2,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_tipos_egreso",
                keyColumn: "Id",
                keyValue: 3,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_tipos_egreso",
                keyColumn: "Id",
                keyValue: 4,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_tipos_ingreso",
                keyColumn: "Id",
                keyValue: 1,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_tipos_ingreso",
                keyColumn: "Id",
                keyValue: 2,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_tipos_ingreso",
                keyColumn: "Id",
                keyValue: 3,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_tipos_ingreso",
                keyColumn: "Id",
                keyValue: 4,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_tipos_pago",
                keyColumn: "Id",
                keyValue: 1,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_tipos_pago",
                keyColumn: "Id",
                keyValue: 2,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_tipos_pago",
                keyColumn: "Id",
                keyValue: 3,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_tipos_pago",
                keyColumn: "Id",
                keyValue: 4,
                column: "PropietarioUsuarioId",
                value: null);

            migrationBuilder.UpdateData(
                table: "cat_tipos_pago",
                keyColumn: "Id",
                keyValue: 5,
                column: "PropietarioUsuarioId",
                value: null);

            AsignarUsuarioPropietario(migrationBuilder);

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_pago_PropietarioCuentaId",
                table: "cat_tipos_pago",
                column: "PropietarioCuentaId");

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_pago_PropietarioUsuarioId_Descripcion",
                table: "cat_tipos_pago",
                columns: new[] { "PropietarioUsuarioId", "Descripcion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_ingreso_PropietarioCuentaId",
                table: "cat_tipos_ingreso",
                column: "PropietarioCuentaId");

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_ingreso_PropietarioUsuarioId_Descripcion",
                table: "cat_tipos_ingreso",
                columns: new[] { "PropietarioUsuarioId", "Descripcion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_egreso_PropietarioCuentaId",
                table: "cat_tipos_egreso",
                column: "PropietarioCuentaId");

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_egreso_PropietarioUsuarioId_Descripcion",
                table: "cat_tipos_egreso",
                columns: new[] { "PropietarioUsuarioId", "Descripcion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_renglones_egreso_PropietarioCuentaId",
                table: "cat_renglones_egreso",
                column: "PropietarioCuentaId");

            migrationBuilder.CreateIndex(
                name: "IX_cat_renglones_egreso_PropietarioUsuarioId_Descripcion",
                table: "cat_renglones_egreso",
                columns: new[] { "PropietarioUsuarioId", "Descripcion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_ingresos_PropietarioCuentaId",
                table: "cat_ingresos",
                column: "PropietarioCuentaId");

            migrationBuilder.CreateIndex(
                name: "IX_cat_ingresos_PropietarioUsuarioId_Descripcion",
                table: "cat_ingresos",
                columns: new[] { "PropietarioUsuarioId", "Descripcion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_egresos_PropietarioCuentaId",
                table: "cat_egresos",
                column: "PropietarioCuentaId");

            migrationBuilder.CreateIndex(
                name: "IX_cat_egresos_PropietarioUsuarioId_Descripcion",
                table: "cat_egresos",
                columns: new[] { "PropietarioUsuarioId", "Descripcion" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_cat_tipos_pago_PropietarioCuentaId",
                table: "cat_tipos_pago");

            migrationBuilder.DropIndex(
                name: "IX_cat_tipos_pago_PropietarioUsuarioId_Descripcion",
                table: "cat_tipos_pago");

            migrationBuilder.DropIndex(
                name: "IX_cat_tipos_ingreso_PropietarioCuentaId",
                table: "cat_tipos_ingreso");

            migrationBuilder.DropIndex(
                name: "IX_cat_tipos_ingreso_PropietarioUsuarioId_Descripcion",
                table: "cat_tipos_ingreso");

            migrationBuilder.DropIndex(
                name: "IX_cat_tipos_egreso_PropietarioCuentaId",
                table: "cat_tipos_egreso");

            migrationBuilder.DropIndex(
                name: "IX_cat_tipos_egreso_PropietarioUsuarioId_Descripcion",
                table: "cat_tipos_egreso");

            migrationBuilder.DropIndex(
                name: "IX_cat_renglones_egreso_PropietarioCuentaId",
                table: "cat_renglones_egreso");

            migrationBuilder.DropIndex(
                name: "IX_cat_renglones_egreso_PropietarioUsuarioId_Descripcion",
                table: "cat_renglones_egreso");

            migrationBuilder.DropIndex(
                name: "IX_cat_ingresos_PropietarioCuentaId",
                table: "cat_ingresos");

            migrationBuilder.DropIndex(
                name: "IX_cat_ingresos_PropietarioUsuarioId_Descripcion",
                table: "cat_ingresos");

            migrationBuilder.DropIndex(
                name: "IX_cat_egresos_PropietarioCuentaId",
                table: "cat_egresos");

            migrationBuilder.DropIndex(
                name: "IX_cat_egresos_PropietarioUsuarioId_Descripcion",
                table: "cat_egresos");

            migrationBuilder.DropColumn(
                name: "PropietarioUsuarioId",
                table: "cat_tipos_pago");

            migrationBuilder.DropColumn(
                name: "PropietarioUsuarioId",
                table: "cat_tipos_ingreso");

            migrationBuilder.DropColumn(
                name: "PropietarioUsuarioId",
                table: "cat_tipos_egreso");

            migrationBuilder.DropColumn(
                name: "PropietarioUsuarioId",
                table: "cat_renglones_egreso");

            migrationBuilder.DropColumn(
                name: "PropietarioUsuarioId",
                table: "cat_ingresos");

            migrationBuilder.DropColumn(
                name: "PropietarioUsuarioId",
                table: "cat_egresos");

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_pago_PropietarioCuentaId_Descripcion",
                table: "cat_tipos_pago",
                columns: new[] { "PropietarioCuentaId", "Descripcion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_ingreso_PropietarioCuentaId_Descripcion",
                table: "cat_tipos_ingreso",
                columns: new[] { "PropietarioCuentaId", "Descripcion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_egreso_PropietarioCuentaId_Descripcion",
                table: "cat_tipos_egreso",
                columns: new[] { "PropietarioCuentaId", "Descripcion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_renglones_egreso_PropietarioCuentaId_Descripcion",
                table: "cat_renglones_egreso",
                columns: new[] { "PropietarioCuentaId", "Descripcion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_ingresos_PropietarioCuentaId_Descripcion",
                table: "cat_ingresos",
                columns: new[] { "PropietarioCuentaId", "Descripcion" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_egresos_PropietarioCuentaId_Descripcion",
                table: "cat_egresos",
                columns: new[] { "PropietarioCuentaId", "Descripcion" },
                unique: true);
        }
    }
}
