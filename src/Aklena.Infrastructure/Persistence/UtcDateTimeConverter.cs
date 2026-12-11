using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Aklena.Infrastructure.Persistence;

/// <summary>
/// SQL Server does not remember that a date is UTC. Without this, the API would return dates
/// without "Z" and browsers would read them as local time.
/// </summary>
public class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value,
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
