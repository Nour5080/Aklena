using Aklena.Domain.Catalog;
using Aklena.Domain.Parties;
using Aklena.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aklena.Infrastructure.Persistence.Configurations;

// Deleting the host deletes their parties, with their participants and cart lines.
public class PartyConfiguration : IEntityTypeConfiguration<Party>
{
    public void Configure(EntityTypeBuilder<Party> builder)
    {
        // Ids are made in the domain, so EF must not treat a new row with an id as an existing one.
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.Code).HasMaxLength(PartyCode.Length).IsUnicode(false);
        builder.HasIndex(p => p.Code).IsUnique();

        // Every change to a party changes one of these two. A save whose party changed since it was read fails
        // instead of overwriting, and PartyService repeats it on the new data (D-65).
        builder.Property(p => p.Status).HasConversion<string>().HasMaxLength(20).IsConcurrencyToken();
        builder.Property(p => p.LastActivityUtc).IsConcurrencyToken();

        builder.HasOne<AppUser>().WithMany().HasForeignKey(p => p.HostUserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Dish>().WithMany().HasForeignKey(p => p.DecidedDishId).OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(p => p.Participants).WithOne()
            .HasForeignKey(pp => pp.PartyId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(p => p.Participants).UsePropertyAccessMode(PropertyAccessMode.Field);

        builder.HasIndex(p => new { p.HostUserId, p.Status }); // the host's parties; also the link to the host

        // One open party per host, also when two requests start one at once (D-57, D-74).
        builder.HasIndex(p => p.HostUserId, "IX_Parties_OneOpenPerHost").IsUnique().HasFilter("[Status] = N'Open'");
    }
}

// A participant's account link is NoAction: the user → party → participant path already cascades, and
// SQL Server refuses two cascade paths to one table. There is no account deletion in the app; if one is
// added, it must remove the user's rows in other people's parties first.
public class PartyParticipantConfiguration : IEntityTypeConfiguration<PartyParticipant>
{
    public void Configure(EntityTypeBuilder<PartyParticipant> builder)
    {
        builder.Property(p => p.Id).ValueGeneratedNever(); // made in the domain (see Party)
        builder.Property(p => p.GuestName).HasMaxLength(PartyParticipant.MaxGuestNameLength);
        builder.HasOne<AppUser>().WithMany().HasForeignKey(p => p.UserId).OnDelete(DeleteBehavior.NoAction);

        // One row per user per party; guest names unique per party (the column ignores case).
        builder.HasIndex(p => new { p.PartyId, p.UserId }).IsUnique().HasFilter("[UserId] IS NOT NULL");
        builder.HasIndex(p => new { p.PartyId, p.GuestName }).IsUnique().HasFilter("[GuestName] IS NOT NULL");
        builder.ToTable(t => t.HasCheckConstraint(
            "CK_PartyParticipants_UserOrGuest",
            "([UserId] IS NOT NULL AND [GuestName] IS NULL) OR ([UserId] IS NULL AND [GuestName] IS NOT NULL)"));
    }
}

// Lines go with their participant. The party link is NoAction for the same two-paths reason; deleting a
// party deletes its participants, which deletes their lines.
public class PartyCartItemConfiguration : IEntityTypeConfiguration<PartyCartItem>
{
    public void Configure(EntityTypeBuilder<PartyCartItem> builder)
    {
        builder.HasKey(c => new { c.PartyId, c.DishId, c.ParticipantId });
        builder.HasOne<Party>().WithMany().HasForeignKey(c => c.PartyId).OnDelete(DeleteBehavior.NoAction);
        builder.HasOne<PartyParticipant>().WithMany().HasForeignKey(c => c.ParticipantId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Dish>().WithMany().HasForeignKey(c => c.DishId).OnDelete(DeleteBehavior.Restrict);
    }
}
