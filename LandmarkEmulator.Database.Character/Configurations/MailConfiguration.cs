// The EF Core mapping of the mail table (one configuration class per table: docs/refactor-plan.md, "Database split").

namespace LandmarkEmulator.Database.Character.Configurations
{
    /// <summary>The <c>mail</c> table: <see cref="MailModel"/>.</summary>
    public class MailConfiguration : IEntityTypeConfiguration<MailModel>
    {
        public void Configure(EntityTypeBuilder<MailModel> entity)
        {
            entity.ToTable("mail");

            entity.HasKey(e => e.Id)
                .HasName("PRIMARY");

            entity.HasIndex(e => e.RecipientGuid)
                .HasDatabaseName("recipientGuid");

            entity.Property(e => e.Id)
                .HasColumnName("id")
                .HasColumnType("bigint(20) unsigned")
                .ValueGeneratedOnAdd();

            entity.Property(e => e.RecipientGuid)
                .HasColumnName("recipientGuid")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.SenderGuid)
                .HasColumnName("senderGuid")
                .HasColumnType("bigint(20) unsigned");

            entity.Property(e => e.SenderName)
                .IsRequired()
                .HasColumnName("senderName")
                .HasColumnType("varchar(64)")
                .HasDefaultValue("");

            entity.Property(e => e.Subject)
                .IsRequired()
                .HasColumnName("subject")
                .HasColumnType("varchar(128)")
                .HasDefaultValue("");

            entity.Property(e => e.Body)
                .IsRequired()
                .HasColumnName("body")
                .HasColumnType("varchar(4096)")
                .HasDefaultValue("");

            entity.Property(e => e.SentAt)
                .HasColumnName("sentAt")
                .HasColumnType("datetime");

            entity.Property(e => e.IsRead)
                .HasColumnName("isRead")
                .HasColumnType("tinyint(1)")
                .HasDefaultValue(false);

            entity.Property(e => e.Kind)
                .HasColumnName("kind")
                .HasColumnType("int(10) unsigned");

            entity.Property(e => e.Attachments)
                .IsRequired()
                .HasColumnName("attachments")
                .HasColumnType("varchar(256)")
                .HasDefaultValue("");
        }
    }
}
