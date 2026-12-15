using System.ComponentModel.DataAnnotations;

namespace Aklena.Application.Catalog.Dtos;

/// <param name="Area">The country name, for example "Egypt" (D-34).</param>
public record ImportRequest([Required, MaxLength(100)] string Area);

public record ImportResultDto(int Imported, int Skipped, int Failed, IReadOnlyList<string> Errors);

/// <summary>Result of filling ingredients for dishes imported before ingredients existed (D-47).</summary>
public record FillIngredientsResultDto(int Filled, int Failed, IReadOnlyList<string> Errors);

/// <summary>Result of adding our own Egyptian dishes (D-70). A dish added before is left as it is.</summary>
public record AddHomeDishesResultDto(int Added, int AlreadyThere);
