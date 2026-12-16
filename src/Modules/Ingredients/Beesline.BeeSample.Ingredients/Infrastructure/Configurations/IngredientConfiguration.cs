using Beesline.BeeSample.Ingredients.Domain;
using Beesline.BeeSample.Ingredients.Infrastructure.References;
using Beesline.BeeSample.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Beesline.BeeSample.Ingredients.Infrastructure.Configurations;

/// <summary>
/// <c>ingredients.Ingredients</c>: a temporal table, so every change to regulatory and safety data is kept
/// (ARCHITECTURE §5). Core master data: never deleted, and other modules may point a foreign key at it.
/// </summary>
internal sealed class IngredientConfiguration : IEntityTypeConfiguration<Ingredient>
{
    public const string CodeNumber = "CodeNumber";

    public void Configure(EntityTypeBuilder<Ingredient> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);

        builder.ToTable("Ingredients", t => t.IsTemporal(h => h.UseHistoryTable("IngredientsHistory")));
        builder.HasKey(i => i.Id);

        // The code is worked out by the database from a sequence number: INCI0001 … INCI9999, then INCI10000.
        builder.Property<int>(CodeNumber)
            .HasDefaultValueSql($"NEXT VALUE FOR [{IngredientsDbContext.Schema}].[{IngredientsDbContext.CodeSequence}]");
        builder.HasIndex(CodeNumber).IsUnique();
        builder.Property(i => i.Code)
            .HasMaxLength(20)
            .HasComputedColumnSql(
                $"CASE WHEN [{CodeNumber}] < 10000 THEN 'INCI' + RIGHT('000' + CAST([{CodeNumber}] AS varchar(10)), 4) " +
                $"ELSE 'INCI' + CAST([{CodeNumber}] AS varchar(10)) END",
                stored: true);

        builder.Property(i => i.InciName).HasMaxLength(Ingredient.MaxNameLength).IsRequired();
        builder.Property(i => i.NameKey).HasMaxLength(Ingredient.MaxNameLength).IsRequired();
        builder.HasIndex(i => i.NameKey).IsUnique();

        builder.HasOne<ChemicalFamilyRef>().WithMany().HasForeignKey(i => i.ChemicalFamilyId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<RegulatoryFunctionRef>().WithMany().HasForeignKey(i => i.RegulatoryFunctionId).OnDelete(DeleteBehavior.Restrict);

        builder.ComplexProperty(i => i.Facts, facts =>
        {
            // Plain column names: the table is read by reports, not only by EF.
            facts.Property(f => f.MolecularFormula).HasColumnName("MolecularFormula").HasMaxLength(IngredientFacts.MaxFormulaLength);
            facts.Property(f => f.MolecularWeight).HasColumnName("MolecularWeight").HasPrecision(12, 4);
            facts.Property(f => f.EuRegulation).HasColumnName("EuRegulation");
            facts.Property(f => f.EuAnnex).HasColumnName("EuAnnex").HasMaxLength(IngredientFacts.MaxAnnexLength);
            facts.Property(f => f.Restriction).HasColumnName("Restriction").HasMaxLength(IngredientFacts.MaxRestrictionLength);
            facts.Property(f => f.EuOpinion).HasColumnName("EuOpinion").HasMaxLength(IngredientFacts.MaxOpinionLength);
            facts.Property(f => f.ChinaListed).HasColumnName("ChinaListed");
            facts.Property(f => f.EndocrineDisruptor).HasColumnName("EndocrineDisruptor");
            facts.Property(f => f.Cmr).HasColumnName("Cmr");
            facts.Property(f => f.DermalAbsorption).HasColumnName("DermalAbsorption").HasMaxLength(IngredientFacts.MaxDermalAbsorptionLength);
            facts.Property(f => f.Noael).HasColumnName("Noael").HasPrecision(12, 4);
            facts.Property(f => f.Biodegradability).HasColumnName("Biodegradability");
            facts.Property(f => f.Pbt).HasColumnName("Pbt");
            facts.Property(f => f.AquaticToxicity).HasColumnName("AquaticToxicity");
            facts.Property(f => f.HazardStatements).HasColumnName("HazardStatements").HasMaxLength(IngredientFacts.MaxHazardStatementsLength);
            facts.Property(f => f.YukaRating).HasColumnName("YukaRating");
            facts.Property(f => f.InciBeautyRating).HasColumnName("InciBeautyRating");
            facts.Property(f => f.BeeslineRating).HasColumnName("BeeslineRating");
            facts.Property(f => f.Comments).HasColumnName("Comments").HasMaxLength(IngredientFacts.MaxCommentsLength);
        });

        builder.HasMany(i => i.CasNumbers).WithOne().HasForeignKey("IngredientId").IsRequired().OnDelete(DeleteBehavior.Cascade);

        builder.Property(i => i.RowVersion).IsRowVersion();
        builder.HasAuditColumns();
    }
}
