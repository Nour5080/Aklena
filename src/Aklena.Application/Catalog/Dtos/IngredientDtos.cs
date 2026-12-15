using System.ComponentModel.DataAnnotations;
using Aklena.Domain.Catalog;

namespace Aklena.Application.Catalog.Dtos;

/// <param name="DishCount">How many dishes use it, so the admin translates the common ones first.</param>
public record AdminIngredientDto(
    int Id,
    string? NameAr,
    string? NameEn,
    bool IsStaple,
    int? MainIngredientId,
    string? MainIngredientName,
    int DishCount);

/// <summary>Create or update an ingredient. At least one name is needed (checked by the entity).</summary>
/// <param name="MainIngredientId">The ingredient this one counts as (D-54); null for none.</param>
public record UpsertIngredientRequest(
    [MaxLength(Ingredient.MaxNameLength)] string? NameAr,
    [MaxLength(Ingredient.MaxNameLength)] string? NameEn,
    bool IsStaple,
    int? MainIngredientId);

/// <summary>Result of filling the known ingredients (D-66).</summary>
/// <param name="Filled">How many were filled, including main ingredients created for them.</param>
/// <param name="Untranslated">How many still have no Arabic name.</param>
public record FillKnownResultDto(int Filled, int Untranslated);

/// <summary>One line of a dish's ingredient list as the admin edits it. Order = order in the request.</summary>
public record DishIngredientRequest(
    [Range(1, int.MaxValue)] int IngredientId,
    [MaxLength(DishIngredient.MaxQuantityLength)] string? QuantityEn,
    [MaxLength(DishIngredient.MaxQuantityLength)] string? QuantityAr);

/// <summary>Replaces the whole list.</summary>
public record SetDishIngredientsRequest(
    [Required, MaxLength(SetDishIngredientsRequest.MaxItems)] List<DishIngredientRequest> Items)
{
    public const int MaxItems = 40;
}

public record AdminDishIngredientDto(
    int Position,
    int IngredientId,
    string? NameAr,
    string? NameEn,
    string? QuantityEn,
    string? QuantityAr);

/// <summary>An ingredient line on the public dish page: Arabic when translated, else English.</summary>
/// <param name="MainId">The id the fridge filter uses (D-54), to mark what you have.</param>
public record DishIngredientDto(
    int Id,
    int MainId,
    string Name,
    bool NameIsArabic,
    string? Quantity,
    bool IsStaple);

/// <summary>An ingredient in the fridge picker: a main ingredient (D-54), Arabic name when translated.</summary>
public record IngredientOptionDto(int Id, string Name, bool NameIsArabic);
