using System.ComponentModel.DataAnnotations;

namespace Aklena.Application.Catalog.Dtos;

/// <param name="Area">The country name, for example "Egypt" (D-34).</param>
public record ImportRequest([Required, MaxLength(100)] string Area);

public record ImportResultDto(int Imported, int Skipped, int Failed, IReadOnlyList<string> Errors);
