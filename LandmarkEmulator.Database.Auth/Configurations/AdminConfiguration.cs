// The EF Core mapping of the admin table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Auth.Configurations
{
    /// <summary>The <c>admin</c> table: <see cref="AdminModel"/>.</summary>
    public class AdminConfiguration : IEntityTypeConfiguration<AdminModel>
    {
        public void Configure(EntityTypeBuilder<AdminModel> entity)
        {
            entity.ToTable("admin");

            entity.HasIndex(e => e.Entry)
                .IsUnique()
                .HasDatabaseName("entry");

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .HasColumnType("bigint(20) unsigned")
                .ValueGeneratedOnAdd();

            entity.Property(e => e.Entry)
                .IsRequired()
                .HasColumnName("entry")
                .HasColumnType("varchar(255)")
                .HasDefaultValue("");
        }
    }
}
