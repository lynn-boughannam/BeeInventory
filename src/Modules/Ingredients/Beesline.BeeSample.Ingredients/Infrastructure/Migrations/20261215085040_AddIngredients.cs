using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Beesline.BeeSample.Ingredients.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddIngredients : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "ingredients");

            migrationBuilder.CreateSequence<int>(
                name: "IngredientCodeNumbers",
                schema: "ingredients");

            migrationBuilder.CreateTable(
                name: "Ingredients",
                schema: "ingredients",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Code = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, computedColumnSql: "CASE WHEN [CodeNumber] < 10000 THEN 'INCI' + RIGHT('000' + CAST([CodeNumber] AS varchar(10)), 4) ELSE 'INCI' + CAST([CodeNumber] AS varchar(10)) END", stored: true),
                    InciName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    NameKey = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    IsIncomplete = table.Column<bool>(type: "bit", nullable: false),
                    ChemicalFamilyId = table.Column<int>(type: "int", nullable: true),
                    RegulatoryFunctionId = table.Column<int>(type: "int", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false),
                    CodeNumber = table.Column<int>(type: "int", nullable: false, defaultValueSql: "NEXT VALUE FOR [ingredients].[IngredientCodeNumbers]"),
                    PeriodEnd = table.Column<DateTime>(type: "datetime2", nullable: false)
                        .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                    PeriodStart = table.Column<DateTime>(type: "datetime2", nullable: false)
                        .Annotation("SqlServer:TemporalIsPeriodStartColumn", true),
                    AquaticToxicity = table.Column<int>(type: "int", nullable: true),
                    BeeslineRating = table.Column<int>(type: "int", nullable: true),
                    Biodegradability = table.Column<int>(type: "int", nullable: true),
                    ChinaListed = table.Column<int>(type: "int", nullable: true),
                    Cmr = table.Column<int>(type: "int", nullable: true),
                    Comments = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                    DermalAbsorption = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    EndocrineDisruptor = table.Column<int>(type: "int", nullable: true),
                    EuAnnex = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    EuOpinion = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    EuRegulation = table.Column<int>(type: "int", nullable: true),
                    HazardStatements = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    InciBeautyRating = table.Column<int>(type: "int", nullable: true),
                    MolecularFormula = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    MolecularWeight = table.Column<decimal>(type: "decimal(12,4)", precision: 12, scale: 4, nullable: true),
                    Noael = table.Column<decimal>(type: "decimal(12,4)", precision: 12, scale: 4, nullable: true),
                    Pbt = table.Column<int>(type: "int", nullable: true),
                    Restriction = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    YukaRating = table.Column<int>(type: "int", nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    CreatedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    ModifiedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ModifiedBy = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ingredients", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Ingredients_ChemicalFamilies_ChemicalFamilyId",
                        column: x => x.ChemicalFamilyId,
                        principalSchema: "masterdata",
                        principalTable: "ChemicalFamilies",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Ingredients_RegulatoryFunctions_RegulatoryFunctionId",
                        column: x => x.RegulatoryFunctionId,
                        principalSchema: "masterdata",
                        principalTable: "RegulatoryFunctions",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                })
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "IngredientsHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "ingredients")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "PeriodEnd")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "PeriodStart");

            migrationBuilder.CreateTable(
                name: "IngredientCasNumbers",
                schema: "ingredients",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Number = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                    IngredientId = table.Column<int>(type: "int", nullable: false),
                    PeriodEnd = table.Column<DateTime>(type: "datetime2", nullable: false)
                        .Annotation("SqlServer:TemporalIsPeriodEndColumn", true),
                    PeriodStart = table.Column<DateTime>(type: "datetime2", nullable: false)
                        .Annotation("SqlServer:TemporalIsPeriodStartColumn", true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IngredientCasNumbers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IngredientCasNumbers_Ingredients_IngredientId",
                        column: x => x.IngredientId,
                        principalSchema: "ingredients",
                        principalTable: "Ingredients",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "IngredientCasNumbersHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "ingredients")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "PeriodEnd")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "PeriodStart");

            migrationBuilder.CreateIndex(
                name: "IX_IngredientCasNumbers_IngredientId_Number",
                schema: "ingredients",
                table: "IngredientCasNumbers",
                columns: new[] { "IngredientId", "Number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ingredients_ChemicalFamilyId",
                schema: "ingredients",
                table: "Ingredients",
                column: "ChemicalFamilyId");

            migrationBuilder.CreateIndex(
                name: "IX_Ingredients_CodeNumber",
                schema: "ingredients",
                table: "Ingredients",
                column: "CodeNumber",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ingredients_NameKey",
                schema: "ingredients",
                table: "Ingredients",
                column: "NameKey",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Ingredients_RegulatoryFunctionId",
                schema: "ingredients",
                table: "Ingredients",
                column: "RegulatoryFunctionId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "IngredientCasNumbers",
                schema: "ingredients")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "IngredientCasNumbersHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "ingredients")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "PeriodEnd")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "PeriodStart");

            migrationBuilder.DropTable(
                name: "Ingredients",
                schema: "ingredients")
                .Annotation("SqlServer:IsTemporal", true)
                .Annotation("SqlServer:TemporalHistoryTableName", "IngredientsHistory")
                .Annotation("SqlServer:TemporalHistoryTableSchema", "ingredients")
                .Annotation("SqlServer:TemporalPeriodEndColumnName", "PeriodEnd")
                .Annotation("SqlServer:TemporalPeriodStartColumnName", "PeriodStart");

            migrationBuilder.DropSequence(
                name: "IngredientCodeNumbers",
                schema: "ingredients");
        }
    }
}
