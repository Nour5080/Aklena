using System.ComponentModel.DataAnnotations;
using Aklena.Domain.Content;

namespace Aklena.Application.Content.Dtos;

/// <summary>On the dish page: published methods, plus the caller's own in any status.</summary>
/// <param name="AuthorName">The author's display name only, never the email (D-52).</param>
/// <param name="IsMine">The caller wrote it: they see its status and can delete it.</param>
public record PreparationMethodDto(
    Guid Id,
    string Title,
    string Instructions,
    string AuthorName,
    string Status,
    bool IsMine,
    DateTime CreatedAtUtc);

/// <summary>Lengths are checked again after trimming, by the entity.</summary>
public record SubmitMethodRequest(
    [Required, StringLength(PreparationMethod.MaxTitleLength, MinimumLength = PreparationMethod.MinTitleLength)]
    string Title,
    [Required, StringLength(PreparationMethod.MaxInstructionsLength, MinimumLength = PreparationMethod.MinInstructionsLength)]
    string Instructions);

public record AdminMethodDto(
    Guid Id,
    Guid DishId,
    string DishNameAr,
    string Title,
    string Instructions,
    Guid AuthorId,
    string AuthorName,
    string Status,
    DateTime CreatedAtUtc,
    DateTime? ReviewedAtUtc);
