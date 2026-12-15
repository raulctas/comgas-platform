using Comgas.BuildingBlocks.Infrastructure.Persistence.Enumerations;
using Comgas.Domain.Emails;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Comgas.Infrastructure.Persistence.Configurations.Emails;

internal sealed class OutboxEmailConfiguration : IEntityTypeConfiguration<OutboxEmail>
{
    public void Configure(EntityTypeBuilder<OutboxEmail> builder)
    {
        builder.Property(email => email.RecipientEmail).HasMaxLength(OutboxEmail.RecipientEmailMaxLength);
        builder.Property(email => email.TemplateCode).HasMaxLength(OutboxEmail.TemplateCodeMaxLength);
        builder.Property(email => email.LanguageCode).HasMaxLength(2).IsFixedLength();
        builder.Property(email => email.TemplateData).HasColumnType("json");
        builder.Property(email => email.AttachmentKind).HasMaxLength(OutboxEmail.AttachmentKindMaxLength);
        builder.Property(email => email.CorrelationId).HasMaxLength(OutboxEmail.CorrelationIdLength).IsFixedLength();
        builder.Property(email => email.LastError).HasMaxLength(OutboxEmail.LastErrorMaxLength);
        builder.HasEnumeration(email => email.Status);
        builder.HasIndex(email => new { email.Status, email.CreatedAt });
        builder.HasIndex(email => email.CorrelationId);
    }
}
