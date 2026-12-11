using Aklena.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Aklena.Infrastructure.Persistence.Configurations;

public class RoleConfiguration : IEntityTypeConfiguration<IdentityRole<Guid>>
{
    public void Configure(EntityTypeBuilder<IdentityRole<Guid>> builder)
    {
        // Ids and stamps are fixed, or every new migration would see them as changed.
        builder.HasData(
            Role("7b0f3c52-5a0e-4d0c-9a53-3f1a4c1f0a01", Roles.Admin),
            Role("7b0f3c52-5a0e-4d0c-9a53-3f1a4c1f0a02", Roles.User));
    }

    private static IdentityRole<Guid> Role(string id, string name) => new()
    {
        Id = Guid.Parse(id),
        Name = name,
        NormalizedName = name.ToUpperInvariant(),
        ConcurrencyStamp = id
    };
}
