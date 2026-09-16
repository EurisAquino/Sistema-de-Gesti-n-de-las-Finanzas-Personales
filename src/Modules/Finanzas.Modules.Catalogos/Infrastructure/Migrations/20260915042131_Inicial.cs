using Microsoft.EntityFrameworkCore.Migrations;
using MySql.EntityFrameworkCore.Metadata;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Finanzas.Modules.Catalogos.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class Inicial : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterDatabase()
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "cat_renglones_egreso",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Descripcion = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    Activo = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cat_renglones_egreso", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "cat_tipos_egreso",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Descripcion = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    Activo = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cat_tipos_egreso", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "cat_tipos_ingreso",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Descripcion = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    Activo = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cat_tipos_ingreso", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "cat_tipos_pago",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    Descripcion = table.Column<string>(type: "varchar(100)", maxLength: 100, nullable: false),
                    Activo = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cat_tipos_pago", x => x.Id);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "cat_ingresos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    TipoIngresoId = table.Column<int>(type: "int", nullable: false),
                    Descripcion = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false),
                    Institucion = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false),
                    Activo = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cat_ingresos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_cat_ingresos_cat_tipos_ingreso_TipoIngresoId",
                        column: x => x.TipoIngresoId,
                        principalTable: "cat_tipos_ingreso",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "cat_egresos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySQL:ValueGenerationStrategy", MySQLValueGenerationStrategy.IdentityColumn),
                    TipoEgresoId = table.Column<int>(type: "int", nullable: false),
                    RenglonEgresoId = table.Column<int>(type: "int", nullable: false),
                    TipoPagoDefectoId = table.Column<int>(type: "int", nullable: false),
                    Descripcion = table.Column<string>(type: "varchar(150)", maxLength: 150, nullable: false),
                    Activo = table.Column<bool>(type: "tinyint(1)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cat_egresos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_cat_egresos_cat_renglones_egreso_RenglonEgresoId",
                        column: x => x.RenglonEgresoId,
                        principalTable: "cat_renglones_egreso",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cat_egresos_cat_tipos_egreso_TipoEgresoId",
                        column: x => x.TipoEgresoId,
                        principalTable: "cat_tipos_egreso",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_cat_egresos_cat_tipos_pago_TipoPagoDefectoId",
                        column: x => x.TipoPagoDefectoId,
                        principalTable: "cat_tipos_pago",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("MySQL:Charset", "utf8mb4");

            migrationBuilder.InsertData(
                table: "cat_renglones_egreso",
                columns: new[] { "Id", "Activo", "Descripcion" },
                values: new object[,]
                {
                    { 1, true, "Comida" },
                    { 2, true, "Combustible" },
                    { 3, true, "Recreación" },
                    { 4, true, "Vivienda" },
                    { 5, true, "Salud" },
                    { 6, true, "Educación" },
                    { 7, true, "Transporte" },
                    { 8, true, "Servicios" }
                });

            migrationBuilder.InsertData(
                table: "cat_tipos_egreso",
                columns: new[] { "Id", "Activo", "Descripcion" },
                values: new object[,]
                {
                    { 1, true, "Gasto" },
                    { 2, true, "Inversión" },
                    { 3, true, "Costo" },
                    { 4, true, "Ahorro" }
                });

            migrationBuilder.InsertData(
                table: "cat_tipos_ingreso",
                columns: new[] { "Id", "Activo", "Descripcion" },
                values: new object[,]
                {
                    { 1, true, "Salario Base" },
                    { 2, true, "Horas Extras" },
                    { 3, true, "Comisiones" },
                    { 4, true, "Bonificación" }
                });

            migrationBuilder.InsertData(
                table: "cat_tipos_pago",
                columns: new[] { "Id", "Activo", "Descripcion" },
                values: new object[,]
                {
                    { 1, true, "Efectivo" },
                    { 2, true, "Tarjeta de Crédito" },
                    { 3, true, "Tarjeta de Débito" },
                    { 4, true, "Cheque" },
                    { 5, true, "Transferencia" }
                });

            migrationBuilder.InsertData(
                table: "cat_egresos",
                columns: new[] { "Id", "Activo", "Descripcion", "RenglonEgresoId", "TipoEgresoId", "TipoPagoDefectoId" },
                values: new object[,]
                {
                    { 1, true, "Compra supermercado", 1, 1, 2 },
                    { 2, true, "Compra colmado", 1, 1, 1 },
                    { 3, true, "Recarga combustible", 2, 1, 3 }
                });

            migrationBuilder.InsertData(
                table: "cat_ingresos",
                columns: new[] { "Id", "Activo", "Descripcion", "Institucion", "TipoIngresoId" },
                values: new object[,]
                {
                    { 1, true, "Salario Base Unapec", "UNAPEC", 1 },
                    { 2, true, "Salario Base Consultora AXP", "Consultora AXP", 1 },
                    { 3, true, "Bonificación Consultora", "Consultora AXP", 4 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_cat_egresos_Descripcion",
                table: "cat_egresos",
                column: "Descripcion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_egresos_RenglonEgresoId",
                table: "cat_egresos",
                column: "RenglonEgresoId");

            migrationBuilder.CreateIndex(
                name: "IX_cat_egresos_TipoEgresoId",
                table: "cat_egresos",
                column: "TipoEgresoId");

            migrationBuilder.CreateIndex(
                name: "IX_cat_egresos_TipoPagoDefectoId",
                table: "cat_egresos",
                column: "TipoPagoDefectoId");

            migrationBuilder.CreateIndex(
                name: "IX_cat_ingresos_Descripcion",
                table: "cat_ingresos",
                column: "Descripcion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_ingresos_TipoIngresoId",
                table: "cat_ingresos",
                column: "TipoIngresoId");

            migrationBuilder.CreateIndex(
                name: "IX_cat_renglones_egreso_Descripcion",
                table: "cat_renglones_egreso",
                column: "Descripcion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_egreso_Descripcion",
                table: "cat_tipos_egreso",
                column: "Descripcion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_ingreso_Descripcion",
                table: "cat_tipos_ingreso",
                column: "Descripcion",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_cat_tipos_pago_Descripcion",
                table: "cat_tipos_pago",
                column: "Descripcion",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "cat_egresos");

            migrationBuilder.DropTable(
                name: "cat_ingresos");

            migrationBuilder.DropTable(
                name: "cat_renglones_egreso");

            migrationBuilder.DropTable(
                name: "cat_tipos_egreso");

            migrationBuilder.DropTable(
                name: "cat_tipos_pago");

            migrationBuilder.DropTable(
                name: "cat_tipos_ingreso");
        }
    }
}
