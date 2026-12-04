using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TravelAgency.Domain.Entities;

namespace TravelAgency.Infrastructure.Persistence.Configurations;

public sealed class StoredDocumentConfiguration : IEntityTypeConfiguration<StoredDocument>
{
    public void Configure(EntityTypeBuilder<StoredDocument> b)
    {
        b.Property(x => x.FileName).IsRequired().HasMaxLength(255);
        b.Property(x => x.ContentType).IsRequired().HasMaxLength(100);
        b.Property(x => x.StorageKey).IsRequired().HasMaxLength(500);
        b.Property(x => x.Sha256Checksum).IsRequired().HasMaxLength(64);
        b.Property(x => x.Category).HasConversion<string>().HasMaxLength(40);
        b.HasOne(x => x.Booking).WithMany().HasForeignKey(x => x.BookingId).OnDelete(DeleteBehavior.Cascade);
        b.HasIndex(x => x.BookingId);
    }
}
